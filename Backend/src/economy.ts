import { ConflictException, Controller, Get, Injectable, Module, Param, ParseUUIDPipe, UseGuards } from '@nestjs/common';
import { TransactionType } from '@prisma/client';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';

@Injectable()
export class Economy {
  constructor(private readonly db: Database, private readonly characters: Characters) {}

  async balance(user: string, id: string) {
    const { money } = await this.characters.owned(user, id);
    return { money };
  }

  transactions(user: string, id: string) {
    return this.db.$transaction(async tx => {
      await this.characters.owned(user, id, tx);
      return tx.transaction.findMany({ where: { characterId: id }, orderBy: [{ createdAt: 'desc' }, { id: 'desc' }], take: 100 });
    });
  }

  post(user: string, id: string, transactionType: TransactionType, amount: number, description: string) {
    if (!Object.hasOwn(TransactionType, transactionType) || !Number.isInteger(amount) ||
        amount <= 0 || amount > 2147483647 || !description.trim() || description.length > 160) {
      throw new RangeError('Dados de transação inválidos.');
    }
    return this.db.atomic(async tx => {
      const { money } = await this.characters.owned(user, id, tx);
      const balance = money + (transactionType === 'CREDIT' ? amount : -amount);
      if (balance < 0 || balance > 2147483647) throw new ConflictException('Saldo fora do limite permitido.');
      await tx.character.update({ where: { id, userId: user }, data: { money: balance } });
      const transaction = await tx.transaction.create({ data: { characterId: id, amount, transactionType, description } });
      return { money: balance, transaction };
    });
  }
}

@Controller('economy') @UseGuards(AccessGuard)
class EconomyController {
  constructor(private readonly economy: Economy) {}

  @Get(':characterId')
  get(@UserId() user: string, @Param('characterId', ParseUUIDPipe) id: string) { return this.economy.balance(user, id); }

  @Get(':characterId/transactions')
  transactions(@UserId() user: string, @Param('characterId', ParseUUIDPipe) id: string) { return this.economy.transactions(user, id); }
}

@Module({ imports: [AuthModule, CharactersModule], providers: [Economy], controllers: [EconomyController], exports: [Economy] })
export class EconomyModule {}
