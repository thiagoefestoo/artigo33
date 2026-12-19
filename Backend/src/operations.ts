import {
  BadRequestException, ConflictException, Global, HttpException, Injectable, Logger, Module,
  NotFoundException, OnApplicationBootstrap, OnModuleDestroy, ServiceUnavailableException,
} from '@nestjs/common';
import { Operation, OperationKind, Prisma } from '@prisma/client';
import { isUUID } from 'class-validator';
import { createHash } from 'node:crypto';
import { Database, TransactionRetryExhausted } from './database';
import { databaseDiagnostics, isTransientDatabaseError } from './database-diagnostics';

export type OperationInput = {
  accountId: string;
  characterId: string;
  source: string;
  intentId: string;
  kind: OperationKind;
  payload: Prisma.InputJsonObject;
};

type Handler = {
  validate(payload: Prisma.InputJsonObject): void;
  apply(tx: Prisma.TransactionClient, operation: Operation): Promise<unknown>;
};

type Receipt = { formatVersion: 1; status: number; headers: { 'content-type': string }; body: string };
const maxFailures = 5;

class ExecutionConfigurationError extends Error {
  constructor(readonly reason: 'missing_handler' | 'unsupported_version') {
    super(reason);
  }
}

export class OperationRejection extends HttpException {
  constructor(readonly code: string, status: number, message: string) {
    super(message, status);
    if (!Number.isInteger(status) || status < 400 || status > 499) {
      throw new Error('Rejeição de operação precisa ser um erro de negócio.');
    }
  }
}

function canonical(value: unknown, ancestors = new Set<object>()): string {
  if (value !== null && typeof value === 'object') {
    if (ancestors.has(value)) throw new BadRequestException('Conteúdo da operação inválido.');
    ancestors.add(value);
    try {
      if (Array.isArray(value)) {
        return '[' + Array.from(value, item => canonical(item, ancestors)).join(',') + ']';
      }
      const prototype = Object.getPrototypeOf(value);
      if (prototype !== null && prototype !== Object.prototype) {
        throw new BadRequestException('Conteúdo da operação inválido.');
      }
      const record = value as Record<string, unknown>;
      return '{' + Object.keys(record).sort()
        .map(key => JSON.stringify(key) + ':' + canonical(record[key], ancestors)).join(',') + '}';
    } finally {
      ancestors.delete(value);
    }
  }
  if (value === null || typeof value === 'string' || typeof value === 'boolean' ||
      (typeof value === 'number' && Number.isFinite(value))) {
    return JSON.stringify(value);
  }
  throw new BadRequestException('Conteúdo da operação inválido.');
}

function receipt(status: number, body: unknown): Receipt {
  const encoded = JSON.stringify(body);
  if (encoded === undefined) throw new Error('Operação sem resultado serializável.');
  return { formatVersion: 1, status, headers: { 'content-type': 'application/json' }, body: encoded };
}

@Injectable()
export class Operations implements OnApplicationBootstrap, OnModuleDestroy {
  private readonly handlers = new Map<OperationKind, Handler>();
  private readonly logger = new Logger(Operations.name);
  private worker?: NodeJS.Timeout;
  private batch?: Promise<number>;

  constructor(private readonly db: Database) {}

  addHandler(kind: OperationKind, handler: Handler) {
    if (this.handlers.has(kind)) throw new Error('Handler de operação duplicado.');
    this.handlers.set(kind, handler);
  }

  onApplicationBootstrap() {
    if (process.env.NODE_ENV !== 'test') this.startRecovery();
  }

  startRecovery() {
    if (this.worker) return;
    this.worker = setInterval(() => { void this.runPending().catch(error => this.logFailure(error)); }, 1000);
    this.worker.unref();
  }

  async onModuleDestroy() {
    clearInterval(this.worker);
    this.worker = undefined;
    await this.batch?.catch(error => this.logFailure(error));
  }

  async register(input: OperationInput) {
    const { accountId, characterId, intentId, source, kind, payload } = input;
    if (![accountId, characterId, intentId].every(id => typeof id === 'string' && isUUID(id)) ||
        typeof source !== 'string' || !/^[a-z][a-z0-9_-]{0,63}$/.test(source)) {
      throw new BadRequestException('Identidade da operação inválida.');
    }
    const handler = this.handlers.get(kind);
    if (!handler) throw new BadRequestException('Tipo de operação desconhecido.');
    // This string is the immutable snapshot used both in the hash and in PostgreSQL.
    const payloadJson = canonical(payload);
    const normalized = {
      accountId: accountId.toLowerCase(), characterId: characterId.toLowerCase(),
      intentId: intentId.toLowerCase(), source, kind, payload: JSON.parse(payloadJson), version: 1,
    };
    const fingerprint = createHash('sha256').update(canonical(normalized)).digest('hex');
    const identity = { accountId: normalized.accountId, source, intentId: normalized.intentId };
    const where = { accountId_source_intentId: identity };

    // Compare an existing intent before validating changed payload as a new action.
    const previous = await this.db.operation.findUnique({ where });
    if (previous) return this.match(previous, fingerprint);
    handler.validate(normalized.payload);

    // Use the database clock and truncate instead of rounding into the near future.
    await this.db.$executeRaw`
      INSERT INTO public.operations (account_id, character_id, source, intent_id, kind, fingerprint, payload, next_attempt_at)
      VALUES (${normalized.accountId}::uuid, ${normalized.characterId}::uuid, ${source},
              ${normalized.intentId}::uuid, ${kind}::public."OperationKind", ${fingerprint},
              ${payloadJson}::jsonb, date_trunc('milliseconds', CURRENT_TIMESTAMP))
      ON CONFLICT (account_id, source, intent_id) DO NOTHING
    `;
    return this.match(await this.db.operation.findUniqueOrThrow({ where }), fingerprint);
  }

  private match(operation: Operation, fingerprint: string) {
    if (operation.fingerprint !== fingerprint) {
      throw new ConflictException('Identificador já associado a outra operação.');
    }
    return operation;
  }

  async get(accountId: string, id: string) {
    const operation = await this.db.operation.findUnique({ where: { id, accountId } });
    if (!operation) throw new NotFoundException('Operação não encontrada.');
    return operation;
  }

  async submit<T>(input: OperationInput, decode: (value: unknown) => T): Promise<T> {
    const registered = await this.register(input);
    const operation = registered.status === 'PENDING' ? await this.execute(registered.accountId, registered.id) : registered;
    if (operation.status === 'PENDING') throw new ServiceUnavailableException('Operação pendente. Reutilize a mesma intenção.');
    const stored = operation.result as Receipt;
    if (stored.formatVersion !== 1) throw new Error('Versão de resultado desconhecida.');
    const body: unknown = JSON.parse(stored.body);
    if (operation.status === 'REJECTED') {
      const response = body as { statusCode: number; message: string };
      throw new OperationRejection(operation.rejectionCode!, response.statusCode, response.message);
    }
    return decode(body);
  }

  async execute(accountId: string, id: string) {
    try {
      return await this.db.atomic(async tx => {
        await tx.$executeRawUnsafe("SET LOCAL lock_timeout = '500ms'");
        const rows = await tx.$queryRaw<{ ready: boolean | null }[]>`
          SELECT failure_count < ${maxFailures} AND next_attempt_at <= CURRENT_TIMESTAMP AS ready
          FROM public.operations WHERE id = ${id}::uuid AND account_id = ${accountId}::uuid FOR UPDATE
        `;
        if (!rows.length) throw new NotFoundException('Operação não encontrada.');
        const operation = await tx.operation.findUniqueOrThrow({ where: { id } });
        return rows[0].ready ? this.process(tx, operation) : operation;
      });
    } catch (error) {
      if (error instanceof NotFoundException) throw error;
      const current = await this.get(accountId, id).catch(readError => {
        this.logFailure(error, id, 'unconfirmed');
        throw readError;
      });
      if (current.status !== 'PENDING' || databaseDiagnostics(error).codes.includes('55P03')) return current;
      await this.defer(id, error);
      return this.get(accountId, id);
    }
  }

  // Called only by an authorized internal operator after correcting the cause.
  async resume(accountId: string, id: string) {
    await this.db.$executeRaw`
      UPDATE public.operations SET failure_count = 0,
        next_attempt_at = date_trunc('milliseconds', CURRENT_TIMESTAMP), updated_at = CURRENT_TIMESTAMP
      WHERE id = ${id}::uuid AND account_id = ${accountId}::uuid AND status = 'PENDING'
        AND failure_count >= ${maxFailures}
    `;
    return this.get(accountId, id);
  }

  private async process(tx: Prisma.TransactionClient, operation: Operation) {
    if (operation.status !== 'PENDING') return operation;
    const handler = this.handlers.get(operation.kind);
    if (!handler) throw new ExecutionConfigurationError('missing_handler');
    if (operation.version !== 1) throw new ExecutionConfigurationError('unsupported_version');

    let result: Receipt;
    let rejectionCode: string | null = null;
    // A composed business rejection can occur after an earlier effect was written.
    await tx.$executeRawUnsafe('SAVEPOINT operation_effects');
    try {
      const account = await tx.$queryRaw<{ id: string }[]>`
        SELECT id FROM public.users WHERE id = ${operation.accountId}::uuid FOR KEY SHARE
      `;
      const character = await tx.$queryRaw<{ id: string }[]>`
        SELECT id FROM public.characters
        WHERE id = ${operation.characterId}::uuid AND user_id = ${operation.accountId}::uuid FOR UPDATE
      `;
      if (!account.length || !character.length) {
        throw new OperationRejection('TARGET_NOT_FOUND', 404, 'Personagem não encontrado.');
      }
      result = receipt(200, await handler.apply(tx, operation));
    } catch (error) {
      if (!(error instanceof OperationRejection)) throw error;
      await tx.$executeRawUnsafe('ROLLBACK TO SAVEPOINT operation_effects');
      rejectionCode = error.code;
      result = receipt(error.getStatus(), { statusCode: error.getStatus(), message: error.message });
    }
    await tx.$executeRawUnsafe('RELEASE SAVEPOINT operation_effects');

    return tx.operation.update({
      where: { id: operation.id },
      data: {
        status: rejectionCode ? 'REJECTED' : 'COMPLETED',
        result, rejectionCode, nextAttemptAt: null, finishedAt: new Date(),
      },
    });
  }

  runPending() {
    if (this.batch) return this.batch;
    this.batch = this.processBatch().finally(() => { this.batch = undefined; });
    return this.batch;
  }

  private async processBatch() {
    let processed = 0;
    for (; processed < 20; processed++) {
      let id: string | undefined;
      try {
        const found = await this.db.atomic(async tx => {
          id = undefined;
          await tx.$executeRawUnsafe("SET LOCAL lock_timeout = '500ms'");
          const rows = await tx.$queryRaw<{ id: string }[]>`
            SELECT id FROM public.operations
            WHERE status = 'PENDING' AND failure_count < ${maxFailures} AND next_attempt_at <= CURRENT_TIMESTAMP
            ORDER BY next_attempt_at, id LIMIT 1 FOR UPDATE SKIP LOCKED
          `;
          id = rows[0]?.id;
          if (!id) return false;
          const operation = await tx.operation.findUniqueOrThrow({ where: { id } });
          await this.process(tx, operation);
          return true;
        });
        if (!found) break;
      } catch (error) {
        if (!id) throw error;
        await this.defer(id, error);
      }
    }
    return processed;
  }

  private async defer(id: string, error: unknown) {
    const original = error instanceof TransactionRetryExhausted ? error.databaseError : error;
    const transient = isTransientDatabaseError(original);
    const changed = await this.db.$queryRaw<{ failure_count: number; kind: string; version: number }[]>`
      UPDATE public.operations
      SET failure_count = CASE WHEN ${transient} THEN failure_count + 1 ELSE ${maxFailures} END,
          next_attempt_at = CURRENT_TIMESTAMP + power(2, failure_count) * interval '1 second',
          updated_at = CURRENT_TIMESTAMP
      WHERE id = ${id}::uuid AND status = 'PENDING' AND failure_count < ${maxFailures}
        AND next_attempt_at <= CURRENT_TIMESTAMP
      RETURNING failure_count, kind::text, version
    `.catch(storageError => {
      this.logFailure(original, id, 'retry_schedule_unconfirmed');
      throw storageError;
    });
    const state = changed[0];
    const disposition = transient
      ? (state?.failure_count === maxFailures ? 'retry_budget_exhausted' : 'transient')
      : 'manual_review';
    this.logFailure(original, id, disposition, state);
  }

  private logFailure(
    error: unknown, operationId?: string, disposition?: string,
    state?: { failure_count: number; kind: string; version: number },
  ) {
    const errorType = error instanceof Error ? error.constructor.name : 'UnknownError';
    // Driver messages may contain credentials, SQL parameters or player data.
    const frames = error instanceof Error
      ? error.stack?.split('\n').slice(1).map(line => line.match(/[\\/]([\w.-]+:\d+:\d+)\)?$/)?.[1]).filter(Boolean).slice(0, 8)
      : undefined;
    this.logger.warn({
      event: 'operation_retry', operationId, disposition, failures: state?.failure_count,
      operationKind: state?.kind, version: state?.version, errorType,
      reason: error instanceof ExecutionConfigurationError ? error.reason : undefined,
      frames, ...databaseDiagnostics(error),
    });
  }
}

@Global()
@Module({ providers: [Operations], exports: [Operations] })
export class OperationsModule {}
