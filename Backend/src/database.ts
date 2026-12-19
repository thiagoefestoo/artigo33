import { ConflictException, Global, Injectable, Module, OnModuleDestroy } from '@nestjs/common';
import { Prisma, PrismaClient } from '@prisma/client';
import { PrismaPg } from '@prisma/adapter-pg';
import { setTimeout as delay } from 'node:timers/promises';
import { databaseDiagnostics } from './database-diagnostics';

export class TransactionRetryExhausted extends ConflictException {
  constructor(readonly databaseError: unknown) {
    super('Operação concorrente. Tente novamente.');
  }
}

@Injectable()
export class Database extends PrismaClient implements OnModuleDestroy {
  constructor() {
    super({ adapter: new PrismaPg({
      connectionString: process.env.DATABASE_URL,
      enableChannelBinding: true,
      connectionTimeoutMillis: 5000,
      query_timeout: 10000,
    }) });
  }

  async onModuleDestroy() {
    await this.$disconnect();
  }

  async atomic<T>(work: (tx: Prisma.TransactionClient) => Promise<T>): Promise<T> {
    for (let attempt = 0; ; attempt++) {
      try {
        return await this.$transaction(work, { isolationLevel: 'Serializable' });
      } catch (error) {
        if (!databaseDiagnostics(error).codes.some(code => ['P2034', '40001', '40P01'].includes(code))) throw error;
        if (attempt === 3) throw new TransactionRetryExhausted(error);
        await delay(10 * 2 ** attempt);
      }
    }
  }
}

@Global()
@Module({ providers: [Database], exports: [Database] })
export class DatabaseModule {}
