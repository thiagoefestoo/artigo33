import {
  ArgumentsHost, Catch, ConsoleLogger, Controller, ExceptionFilter, Get, HttpException, HttpStatus, Logger,
  Module, Query, ServiceUnavailableException, ValidationPipe,
} from '@nestjs/common';
import { APP_GUARD, NestFactory } from '@nestjs/core';
import { NestExpressApplication } from '@nestjs/platform-express';
import { SkipThrottle, ThrottlerGuard, ThrottlerModule } from '@nestjs/throttler';
import helmet from 'helmet';
import { AuthModule } from './auth';
import { BankModule } from './bank';
import { CharactersModule } from './characters';
import { Database, DatabaseModule, SchemaCompatibilityError } from './database';
import { databaseDiagnostics } from './database-diagnostics';
import { EconomyModule } from './economy';
import { GameOperationsModule } from './game-operations';
import { VehiclesModule } from './vehicles';
import { WorldModule } from './world';
import { InventoryModule } from './inventory';
import { ProfileModule } from './profile';
import { ProgressionModule } from './progression';
import { MissionsModule } from './missions';
import { neonUrls } from './neon-config';
import { OperationsModule } from './operations';
import { AlphaAccess } from './alpha-access';
import { DropsModule } from './drops';
import { StoresModule } from './stores';
import { PlayerTradesModule } from './player-trades';
import { StorageModule } from './storage';

@Controller('health')
@SkipThrottle()
class HealthController {
  private readonly logger = new Logger(HealthController.name);
  private nextDiagnosticAt = 0;

  constructor(private readonly db: Database) {}

  @Get()
  async get(@Query('diagnostics') diagnostics?: string) {
    const now = performance.now();
    const probe = diagnostics === '1' && now >= this.nextDiagnosticAt;
    if (probe) this.nextDiagnosticAt = now + 60_000;

    let step = 'connectivity';
    try {
      if (probe) {
        await this.db.$queryRaw`SELECT 1`;
        this.logger.log({ event: 'database_health_probe', step, result: 'ok' });
      }
      step = 'users_read_access';
      await this.db.$queryRaw`SELECT 1 FROM public.users LIMIT 0`;
      if (probe) this.logger.log({ event: 'database_health_probe', step, result: 'ok' });
      return { status: 'ok' };
    } catch (error) {
      this.logger.error({
        event: probe ? 'database_health_probe' : 'database_health_failed',
        step, result: 'failed', ...databaseDiagnostics(error),
      });
      throw new ServiceUnavailableException('Banco indisponÃ­vel.');
    }
  }
}

@Catch()
class ApiErrors implements ExceptionFilter {
  private readonly logger = new Logger(ApiErrors.name);

  catch(exception: unknown, host: ArgumentsHost) {
    const ctx = host.switchToHttp();
    const request = ctx.getRequest();
    const response = ctx.getResponse();
    const known = exception instanceof HttpException;
    const status = known ? exception.getStatus() : 500;
    const payload = known ? exception.getResponse() : undefined;
    const message = typeof payload === 'string' ? payload :
      (payload as { message?: string | string[] } | undefined)?.message ?? 'Erro interno.';
    if (status >= 500) {
      this.logger.error({ event: 'request_failed', status, method: request.method, route: request.route?.path, errorType: exception instanceof Error ? exception.name : 'Unknown' });
    }
    response.status(status).json({
      statusCode: status,
      code: HttpStatus[status] ?? 'HTTP_ERROR',
      message: Array.isArray(message) ? message[0] ?? 'Dados invÃ¡lidos.' : message,
      ...(Array.isArray(message) ? { details: message } : {}),
    });
  }
}

@Module({
  imports: [
    DatabaseModule, AuthModule, CharactersModule, OperationsModule, GameOperationsModule,
    EconomyModule, BankModule, InventoryModule, ProgressionModule, ProfileModule, MissionsModule, VehiclesModule, WorldModule,
    DropsModule, StoresModule, PlayerTradesModule, StorageModule, ThrottlerModule.forRoot([{ ttl: 60_000, limit: 120 }]),
  ],
  controllers: [HealthController],
  providers: [{ provide: APP_GUARD, useClass: ThrottlerGuard }],
})
class AppModule {}

export async function createApp() {
  // Fail closed if private Alpha mode is enabled without a valid invitation allowlist.
  new AlphaAccess(process.env);
  if (process.env.NODE_ENV === 'production') neonUrls();
  const { DATABASE_URL, DIRECT_URL, JWT_SECRET, JWT_REFRESH_SECRET } = process.env;
  if (!DATABASE_URL || !DIRECT_URL || !JWT_SECRET || !JWT_REFRESH_SECRET ||
      JWT_SECRET.length < 32 || JWT_REFRESH_SECRET.length < 32 || JWT_SECRET === JWT_REFRESH_SECRET) {
    throw new Error('Configure o banco e dois segredos JWT distintos de pelo menos 32 caracteres.');
  }
  const trustProxy = Number(process.env.TRUST_PROXY_HOPS ?? 0);
  if (!Number.isSafeInteger(trustProxy) || trustProxy < 0) throw new Error('TRUST_PROXY_HOPS invÃ¡lido.');
  const app = await NestFactory.create<NestExpressApplication>(AppModule, {
    logger: new ConsoleLogger({ json: true }),
    bodyParser: false,
  });
  // Run this before app.listen()/onModuleInit so DropsService and other services cannot issue
  // Prisma queries against a schema that the deployed database has not received yet.
  try {
    await app.get(Database).assertSchemaCompatibility();
  } catch (error) {
    await app.close();
    if (error instanceof SchemaCompatibilityError) throw error;
    throw new SchemaCompatibilityError('Falha segura na validação prévia do schema.');
  }
  app.set('trust proxy', trustProxy);
  app.use(helmet());
  app.useBodyParser('json', { limit: '32kb' });
  app.useGlobalPipes(new ValidationPipe({
    whitelist: true, forbidNonWhitelisted: true, transform: true, validationError: { target: false, value: false },
  }));
  app.useGlobalFilters(new ApiErrors());
  app.enableShutdownHooks();
  return app;
}
