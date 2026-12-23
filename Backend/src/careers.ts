import { randomUUID } from 'node:crypto';
import { Career, Prisma } from '@prisma/client';

type Tx = Prisma.TransactionClient;
type Path = Exclude<Career, 'UNEMPLOYED'>;
type Rules = {
  objectives: readonly string[];
  xpPerLevel: number;
  missionXp: Readonly<Record<string, number>>;
  ranks: readonly { xp: number; missions: number }[];
};

// Server configuration only. Empty requirements disable admission and promotions.
const pending: Rules = { objectives: [], xpPerLevel: 100, missionXp: {}, ranks: [] };
const defaults: Record<Path, Rules> = { POLICE: pending, BUSINESS: pending, CRIMINAL: pending };
const civil = Career.UNEMPLOYED;
const reset = { trainingObjectives: [], trainingFinalPassed: false };

function requireRule(ok: unknown): asserts ok {
  if (!ok) throw new RangeError('Progressão de carreira inválida.');
}

// Only trusted server events inside an existing transaction. No HTTP commands.
export class Careers {
  constructor(private readonly rules: Record<Path, Rules> = defaults) {}

  private async lock(tx: Tx, user: string, id: string) {
    const rows = await tx.$queryRaw<{ id: string }[]>`
      SELECT id FROM characters WHERE id = ${id}::uuid AND user_id = ${user}::uuid FOR UPDATE`;
    requireRule(rows.length === 1);
    return tx.character.findUniqueOrThrow({ where: { id, userId: user } });
  }

  async start(tx: Tx, user: string, id: string, path: Path) {
    const c = await this.lock(tx, user, id);
    requireRule(c.career === civil && c.level >= 1 && Object.hasOwn(defaults, path));
    if (c.trainingCareer === path) return c.trainingId!;
    const trainingId = randomUUID();
    await tx.character.update({ where: { id }, data: { ...reset, trainingCareer: path, trainingId } });
    return trainingId;
  }

  private async training(tx: Tx, user: string, id: string, attempt: string) {
    const c = await this.lock(tx, user, id);
    const path = c.trainingCareer;
    requireRule(c.career === civil && path && path !== civil && attempt && c.trainingId === attempt);
    const required = this.rules[path].objectives;
    const complete = required.length > 0 && required.every(key => c.trainingObjectives.includes(key));
    return { c, path, required, complete };
  }

  async objective(tx: Tx, user: string, id: string, attempt: string, key: string) {
    const { c, required } = await this.training(tx, user, id, attempt);
    requireRule(key && required.includes(key));
    if (!c.trainingObjectives.includes(key))
      await tx.character.update({ where: { id }, data: { trainingObjectives: { push: key } } });
  }

  async approveFinal(tx: Tx, user: string, id: string, attempt: string) {
    requireRule((await this.training(tx, user, id, attempt)).complete);
    await tx.character.update({ where: { id }, data: { trainingFinalPassed: true } });
  }

  async join(tx: Tx, user: string, id: string, attempt: string) {
    const { c, path, complete } = await this.training(tx, user, id, attempt);
    requireRule(c.level >= 10 && complete && c.trainingFinalPassed);
    await tx.character.update({ where: { id }, data: {
      ...reset, trainingCareer: null, trainingId: null, career: path, careerJoinedAt: new Date(),
      careerLevel: 1, careerXp: 0, careerRank: 0,
      careerHistory: { create: { fromCareer: civil, toCareer: path } },
    } });
  }

  async completeMission(tx: Tx, user: string, id: string, path: Path, key: string) {
    const c = await this.lock(tx, user, id);
    requireRule(c.career !== civil && c.career === path);
    const { missionXp, xpPerLevel } = this.rules[path];
    requireRule(Object.hasOwn(missionXp, key) && Number.isSafeInteger(xpPerLevel) && xpPerLevel > 0);
    const amount = missionXp[key];
    const careerXp = c.careerXp + amount;
    requireRule(Number.isSafeInteger(amount) && amount >= 0 && careerXp <= 2147483647);
    const result = await tx.careerMission.createMany({
      data: [{ characterId: id, career: path, missionKey: key }], skipDuplicates: true,
    });
    if (!result.count) return;
    const careerLevel = Math.max(c.careerLevel, 1 + Math.floor(careerXp / xpPerLevel));
    requireRule(careerLevel <= 2147483647);
    await tx.character.update({ where: { id }, data: { careerXp, careerLevel } });
  }

  async promote(tx: Tx, user: string, id: string, expectedRank: number) {
    const c = await this.lock(tx, user, id);
    requireRule(c.career !== civil && c.careerRank === expectedRank && expectedRank < 8);
    const next = this.rules[c.career].ranks[expectedRank];
    requireRule(next && Number.isSafeInteger(next.xp) && next.xp >= 0 && c.careerXp >= next.xp);
    const missions = await tx.careerMission.count({ where: { characterId: id, career: c.career } });
    requireRule(Number.isSafeInteger(next.missions) && next.missions >= 0 && missions >= next.missions);
    await tx.character.update({ where: { id }, data: { careerRank: expectedRank + 1 } });
  }
}
