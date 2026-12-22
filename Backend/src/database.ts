import { ConflictException, Global, Injectable, Module, OnModuleDestroy } from '@nestjs/common';
import { Prisma, PrismaClient } from '@prisma/client';
import { PrismaPg } from '@prisma/adapter-pg';
import { setTimeout as delay } from 'node:timers/promises';
import { databaseDiagnostics } from './database-diagnostics';

const requiredMigrations = [
  '20261220000900_urban_profile',
  '20261221000100_item_catalog',
  '20261221000200_world_item_drops',
  '20261221000300_central_stores',
  '20261221000400_player_trade',
  '20261221000500_personal_storage',
] as const;

const requiredTables = [
  'CareerChange', 'CareerMission', 'CriminalRecord', 'items', 'world_drops', 'world_drop_claims',
  'stores', 'store_products', 'store_operations',
  'player_trades', 'player_trade_offers', 'player_trade_events',
  'storage_points', 'storage_containers', 'storage_operations',
] as const;

export class SchemaCompatibilityError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'SchemaCompatibilityError';
  }
}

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

  /** Read-only startup gate. Checks migration history and the tables consumed by optional services
   * before Nest runs their lifecycle hooks. Never emits connection details or query values. */
  async assertSchemaCompatibility(): Promise<void> {
    try {
      const applied = await this.$queryRaw<Array<{ migration_name: string }>>`
        SELECT migration_name FROM public._prisma_migrations
        WHERE finished_at IS NOT NULL AND rolled_back_at IS NULL
          AND migration_name = ANY(${[...requiredMigrations]}::text[])`;
      const presentTables = await this.$queryRaw<Array<{ table_name: string }>>`
        SELECT table_name FROM information_schema.tables
        WHERE table_schema = 'public' AND table_name = ANY(${[...requiredTables]}::text[])`;
      const appliedNames = new Set(applied.map(row => row.migration_name));
      const tableNames = new Set(presentTables.map(row => row.table_name));
      const pending = requiredMigrations.filter(name => !appliedNames.has(name));
      const missingTables = requiredTables.filter(name => !tableNames.has(name));
      if (pending.length || missingTables.length) {
        const details = [
          pending.length ? `migrations pendentes: ${pending.join(', ')}` : '',
          missingTables.length ? `tabelas ausentes: ${missingTables.join(', ')}` : '',
        ].filter(Boolean).join('; ');
        throw new SchemaCompatibilityError(`Schema incompatível; serviços online não foram inicializados (${details}).`);
      }
    } catch (error) {
      if (error instanceof SchemaCompatibilityError) throw error;
      throw new SchemaCompatibilityError(
        'Não foi possível validar o schema Prisma antes da inicialização. Verifique conectividade, permissões e o histórico de migrations; detalhes da conexão foram omitidos.',
      );
    }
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
