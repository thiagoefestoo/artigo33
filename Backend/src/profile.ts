import { Controller, Get, Header, Injectable, Module, NotFoundException, Param, ParseUUIDPipe, UseGuards } from '@nestjs/common';
import { Career, Prisma } from '@prisma/client';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Database } from './database';
import { xpToNextLevel } from './progression';

const vitals = ['energy', 'hunger', 'thirst', 'breath', 'stress', 'hygiene'] as const;
const skills = ['driving', 'piloting', 'fitness', 'mechanics', 'technology', 'medicine', 'negotiation', 'cooking', 'fishing', 'marksmanship'] as const;
type Vital = typeof vitals[number];
type Skill = typeof skills[number];

// Server-only operations. Caller validates the activity and owns the transaction.
@Injectable()
export class UrbanProgress {
  async transition(tx: Prisma.TransactionClient, id: string, expected: Career, next: Career) {
    if (expected === next || !Object.values(Career).includes(next)) throw new RangeError('Carreira inválida');
    await tx.character.update({
      where: { id, career: expected },
      data: { career: next, careerLevel: 0, careerXp: 0,
        careerJoinedAt: next === Career.UNEMPLOYED ? null : new Date(),
        careerHistory: { create: { fromCareer: expected, toCareer: next } } },
      select: { id: true },
    });
  }

  adjust(tx: Prisma.TransactionClient, id: string, key: Vital, delta: number) {
    if (!vitals.includes(key)) throw new RangeError('Indicador inválido');
    return this.change(tx, id, key, delta);
  }

  advance(tx: Prisma.TransactionClient, id: string, key: Skill, amount: number) {
    if (!skills.includes(key) || amount <= 0) throw new RangeError('Habilidade inválida');
    return this.change(tx, id, key, amount);
  }

  private async change(tx: Prisma.TransactionClient, id: string, key: Vital | Skill, delta: number) {
    if (!Number.isInteger(delta) || Math.abs(delta) > 100) throw new RangeError('Variação inválida');
    const field = Prisma.raw(key); // Only the two fixed allowlists above.
    const count = await tx.$executeRaw`UPDATE characters
      SET ${field} = LEAST(100, GREATEST(0, ${field} + ${delta}::int))
      WHERE id = ${id}::uuid`;
    if (!count) throw new NotFoundException();
  }
}

@Controller('characters')
@UseGuards(AccessGuard)
class ProfileController {
  constructor(private readonly db: Database) {}

  @Get(':id/profile')
  @Header('Cache-Control', 'private, no-store')
  async read(@UserId() userId: string, @Param('id', ParseUUIDPipe) id: string) {
    const c = await this.db.character.findUnique({
      where: { id, userId },
      include: { bankAccount: { select: { balance: true } }, _count: { select: { criminalRecords: true } } },
    });
    if (!c) throw new NotFoundException();
    return {
      id: c.id, name: c.name, level: c.level, currentXp: c.currentXp, totalXp: c.totalXp,
      xpToNextLevel: xpToNextLevel(c.level), career: c.career, careerLevel: c.careerLevel,
      careerXp: c.careerXp, profession: c.profession, respect: c.respect, reputation: c.reputation,
      records: c._count.criminalRecords, money: c.money, bankCents: c.bankAccount?.balance.toString() ?? null,
      assetCents: String(c.assetCents), citySeconds: Number(c.cityMs / 1000n),
      health: Math.round(100 * c.hp / c.maxHp),
      ...Object.fromEntries([...vitals, ...skills].map(k => [k, c[k]])),
    };
  }
}

@Module({ imports: [AuthModule], controllers: [ProfileController], providers: [UrbanProgress], exports: [UrbanProgress] })
export class ProfileModule {}
