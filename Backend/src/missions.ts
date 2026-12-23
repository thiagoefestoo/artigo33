import { Career, Prisma } from '@prisma/client';
import { Careers } from './careers';
import { Progression, ProgressionModule } from './progression';
import { Module } from '@nestjs/common';
import { ProfileModule } from './profile';

type Path = Exclude<Career, 'UNEMPLOYED'>;
type Tx = Prisma.TransactionClient;
type Definition = {
  key: string;
  objectives: readonly string[];
  minLevel: number;
} & (
  | { kind: 'general'; career?: Career; awardXp?: boolean }
  | { kind: 'training'; path: Path; credit: string }
  | { kind: 'final'; path: Path }
  | { kind: 'career'; path: Path; awardXp?: boolean }
);

function check(value: unknown): asserts value {
  if (!value) throw new RangeError('Missão inválida ou indisponível.');
}

const validKey = (key: string) => typeof key === 'string' && key.trim().length > 0;

// Trusted server events only. Propagate errors to roll back the caller's transaction.
export class Missions {
  private readonly catalog = new Map<string, Definition>();

  constructor(private readonly careers: Careers, private readonly progression: Progression,
    definitions: readonly Definition[] = []) {
    for (const d of definitions) {
      check(validKey(d.key) && !this.catalog.has(d.key));
      check(Number.isSafeInteger(d.minLevel) && d.minLevel >= 1);
      check(Array.isArray(d.objectives) && d.objectives.length && d.objectives.every(validKey)
        && new Set(d.objectives).size === d.objectives.length);
      check(['general', 'training', 'final', 'career'].includes(d.kind));
      if (d.kind === 'general') check(d.career === undefined || Object.hasOwn(Career, d.career));
      else check(['POLICE', 'BUSINESS', 'CRIMINAL'].includes(d.path));
      if (d.kind === 'training') check(validKey(d.credit));
      if ('awardXp' in d) check(typeof d.awardXp === 'boolean' && ['general', 'career'].includes(d.kind));
      this.catalog.set(d.key, structuredClone(d));
    }
  }

  private async context(tx: Tx, user: string, id: string, key: string, attempt?: string) {
    const d = this.catalog.get(key);
    check(d);
    const rows = await tx.$queryRaw<{ id: string }[]>`
      SELECT id FROM characters WHERE id = ${id}::uuid AND user_id = ${user}::uuid FOR UPDATE`;
    check(rows.length === 1);
    const c = await tx.character.findUniqueOrThrow({ where: { id, userId: user } });
    check(c.level >= d.minLevel);
    if (d.kind === 'training' || d.kind === 'final') {
      check(attempt && c.trainingId === attempt && c.trainingCareer === d.path && c.career === 'UNEMPLOYED');
      if (d.kind === 'final') check(c.level >= 10);
    } else {
      check(attempt === undefined);
      check(d.kind === 'career' ? c.career === d.path : !d.career || c.career === d.career);
    }
    const data = { characterId: id, key, scope: attempt ?? 'permanent' };
    const where = { characterId_key_scope: data };
    const run = await tx.missionRun.findUnique({ where });
    return { d, data, where, run };
  }

  async start(tx: Tx, user: string, id: string, key: string, attempt?: string) {
    const { run, data } = await this.context(tx, user, id, key, attempt);
    return run ?? tx.missionRun.create({ data });
  }

  async objective(tx: Tx, user: string, id: string, key: string, objective: string, attempt?: string) {
    const { d, where, run } = await this.context(tx, user, id, key, attempt);
    check(run && d.objectives.includes(objective));
    if (run.objectives.includes(objective)) return run;
    check(run.state === 'ACTIVE');
    const objectives = [...run.objectives, objective];
    const state = d.objectives.every(o => objectives.includes(o)) ? 'READY' : 'ACTIVE';
    return tx.missionRun.update({ where, data: { objectives, state } });
  }

  async complete(tx: Tx, user: string, id: string, key: string, attempt?: string) {
    const { d, where, run } = await this.context(tx, user, id, key, attempt);
    check(run);
    if (run.state === 'COMPLETED') return run;
    check(run.state === 'READY' && d.objectives.every(o => run.objectives.includes(o)));
    if (d.kind === 'training') await this.careers.objective(tx, user, id, attempt!, d.credit);
    if (d.kind === 'final') {
      await this.careers.approveFinal(tx, user, id, attempt!);
      await this.careers.join(tx, user, id, attempt!);
    }
    if (d.kind === 'career') await this.careers.completeMission(tx, user, id, d.path, key);
    if ('awardXp' in d && d.awardXp)
      await this.progression.awardInTransaction(tx, user, id, { reason: 'mission_completed' });
    return tx.missionRun.update({ where, data: { state: 'COMPLETED', completedAt: new Date() } });
  }
}

@Module({
  imports: [ProfileModule, ProgressionModule],
  providers: [{ provide: Missions, inject: [Careers, Progression],
    useFactory: (careers: Careers, progression: Progression) => new Missions(careers, progression) }],
  exports: [Missions],
})
export class MissionsModule {}
