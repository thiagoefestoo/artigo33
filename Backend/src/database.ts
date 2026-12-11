import { ConflictException, Global, Injectable, Module, OnModuleDestroy } from '@nestjs/common';
import { Prisma, PrismaClient } from '@prisma/client';
import { PrismaPg } from '@prisma/adapter-pg';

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
    for (let attempt = 0; attempt < 4; attempt++) {
      try {
        return await this.$transaction(work, { isolationLevel: 'Serializable' });
      } catch (error) {
        if (!(error instanceof Prisma.PrismaClientKnownRequestError) || error.code !== 'P2034') throw error;
      }
    }
    throw new ConflictException('Operação concorrente. Tente novamente.');
  }
}

@Global()
@Module({ providers: [Database], exports: [Database] })
export class DatabaseModule {}
