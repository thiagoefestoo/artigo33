import { Controller, Get, Injectable, Module, Param, ParseUUIDPipe, UseGuards } from '@nestjs/common';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';

const xpToNextLevel = (level: number) => level * 100;
const rewards = { mission_completed: 100, milestone_reached: 250 } as const;

@Injectable()
export class Progression {
  constructor(private readonly db: Database, private readonly characters: Characters) {}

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

  award(user: string, id: string, reason: keyof typeof rewards) {
    if (!Object.hasOwn(rewards, reason)) throw new RangeError('Recompensa desconhecida.');
    const amount = rewards[reason];
    return this.db.atomic(async tx => {
      const character = await this.characters.owned(user, id, tx);
      const totalXp = character.totalXp + amount;
      if (totalXp > 2147483647) throw new RangeError('XP excede o limite suportado.');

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
    });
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
