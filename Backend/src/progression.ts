import { Controller, Get, Injectable, Module, Param, ParseUUIDPipe, UseGuards } from '@nestjs/common';
import { Prisma } from '@prisma/client';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';
import { OperationRejection, Operations } from './operations';

const generalXpPerLevel = 100;
export const xpToNextLevel = (level: number) => level * generalXpPerLevel;
const rewards = { mission_completed: 100, milestone_reached: 250 } as const;
type AwardResult = { level: number; currentXp: number; totalXp: number; xpToNextLevel: number; levelsGained: number[] };
export type XpInput = { reason: keyof typeof rewards };

export function validateXp({ reason }: XpInput) {
  if (typeof reason !== 'string' || !Object.hasOwn(rewards, reason)) throw new RangeError('Recompensa desconhecida.');
}

@Injectable()
export class Progression {
  constructor(private readonly db: Database, private readonly characters: Characters, private readonly operations: Operations) {}

  async get(user: string, id: string) {
    const { level, currentXp, totalXp } = await this.characters.owned(user, id);
    return { level, currentXp, totalXp, xpToNextLevel: xpToNextLevel(level) };
  }

  history(user: string, id: string) {
    return this.db.$transaction(async tx => {
      await this.characters.owned(user, id, tx);
      return tx.xpHistory.findMany({ where: { characterId: id }, orderBy: [{ createdAt: 'desc' }, { id: 'desc' }], take: 100 });
    });
  }

  award(user: string, id: string, reason: keyof typeof rewards, operationId: string) {
    return this.operations.submit({
      accountId: user, characterId: id, source: 'internal', intentId: operationId, kind: 'XP_AWARD', payload: { reason },
    }, snapshot => snapshot as AwardResult);
  }

  async awardInTransaction(tx: Prisma.TransactionClient, user: string, id: string, { reason }: XpInput) {
    const amount = rewards[reason];
    const character = await this.characters.owned(user, id, tx);
    const totalXp = character.totalXp + amount;
    if (totalXp > 2147483647) throw new OperationRejection('XP_OUT_OF_RANGE', 409, 'XP excede o limite suportado.');

    let level = character.level;
    let currentXp = character.currentXp + amount;
    const levelsGained: number[] = [];
    while (currentXp >= xpToNextLevel(level)) {
      currentXp -= xpToNextLevel(level);
      levelsGained.push(++level);
    }
    await tx.character.update({ where: { id, userId: user }, data: { level, currentXp, totalXp } });
    await tx.xpHistory.create({ data: { characterId: id, amount, reason } });
    return { level, currentXp, totalXp, xpToNextLevel: xpToNextLevel(level), levelsGained };
  }
}

@Controller('progression') @UseGuards(AccessGuard)
class ProgressionController {
  constructor(private readonly progression: Progression) {}

  @Get(':characterId')
  get(@UserId() user: string, @Param('characterId', ParseUUIDPipe) id: string) { return this.progression.get(user, id); }

  @Get(':characterId/history')
  history(@UserId() user: string, @Param('characterId', ParseUUIDPipe) id: string) { return this.progression.history(user, id); }
}

@Module({ imports: [AuthModule, CharactersModule], providers: [Progression], controllers: [ProgressionController], exports: [Progression] })
export class ProgressionModule {}
