require('dotenv').config({ path: require('node:path').join(__dirname, '..', '.env.qa'), override: true });
const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
const { Pool } = require('pg');
const { Database } = require('../dist/database');
const { DropsService } = require('../dist/drops');
const { HealthService } = require('../dist/health');

const qaHost = 'ep-flat-mouse-awvohp97.c-12.us-east-1.aws.neon.tech';
const charA = '4e2caa22-f993-4c2b-946d-3c2aee0bbee5';
const charB = '3abfb91f-92b3-43d8-8bf9-8dcf31175f16';
const direct = new URL(process.env.DIRECT_URL || '');
const pooled = new URL(process.env.DATABASE_URL || '');
if (direct.hostname !== qaHost || process.env.NEON_EXPECTED_HOST !== qaHost || direct.pathname !== '/neondb' ||
    pooled.pathname !== '/neondb' || !pooled.hostname.startsWith('ep-flat-mouse-awvohp97-pooler.'))
  throw new Error('Refusing live test: database is not the confirmed Neon QA branch.');

const run = randomUUID().replaceAll('-', '').slice(0, 16);
const code = `qa.integration.${run}.common`;
const protectedCode = `qa.integration.${run}.document`;
const world = {
  connected: () => true,
  positionForInteraction: () => ({ x: 0, y: 0, z: 0 }),
  positionForDeath: () => ({ x: 0, y: 0, z: 0 }),
  updateDrops: rows => { world.rows = rows; },
  loadout: () => {},
  health: () => {},
  rows: [],
};
const db = new Database();
const drops = new DropsService(db, world);
const health = new HealthService(db, world, drops);
let itemId, protectedItemId, hpBefore;
let primary, peer, deathRequest;
const result = [];
const record = (name, ok, note) => { result.push({ test: name, ok, note }); console.log(`${ok ? 'PASS' : 'FAIL'} ${name}: ${note}`); assert.ok(ok, `${name}: ${note}`); };

async function main() {
  const probePool = new Pool({ connectionString: process.env.DATABASE_URL, max: 4 });
  let connections = [];
  try {
    connections = await Promise.all([probePool.connect(), probePool.connect()]);
    await Promise.all(connections.map(client => client.query('BEGIN')));
    const pids = await Promise.all(connections.map(client => client.query('SELECT pg_backend_pid() AS pid')));
    record('Neon QA oferece conexões PostgreSQL independentes', pids[0].rows[0].pid !== pids[1].rows[0].pid, `backends distintos ${pids[0].rows[0].pid} e ${pids[1].rows[0].pid}`);
    await Promise.all(connections.map(client => client.query('COMMIT')));
  } finally {
    for (const client of connections) { try { await client.query('ROLLBACK'); } catch {} client.release(); }
    await probePool.end();
  }
  primary = await db.character.findUnique({ where: { id: charA }, include: { user: { select: { id: true, selectedCharacterId: true } } } });
  peer = await db.character.findUnique({ where: { id: charB }, include: { user: { select: { id: true, selectedCharacterId: true } } } });
  if (!primary || primary.user.selectedCharacterId !== charA || !peer || peer.user.selectedCharacterId !== charB || primary.user.id === peer.user.id)
    throw new Error('Existing QA characters are not independently selected by distinct accounts.');
  if (await db.item.findFirst({ where: { code: { in: [code, protectedCode] } } })) throw new Error('Temporary unique QA code collision.');
  hpBefore = { hp: peer.hp, hpVersion: peer.hpVersion };
  const item = await db.item.create({ data: { code, assetKey: code, name: 'Fixture de concorrência QA', description: 'Temporário, removido pelo teste.', category: 'material', stackLimit: 10, droppable: true, discardable: true, metadata: { qaOnly: true, temporaryTest: true } } });
  itemId = item.id;
  const protectedItem = await db.item.create({ data: { code: protectedCode, assetKey: protectedCode, name: 'Documento protegido QA', description: 'Temporário, removido pelo teste.', category: 'document', stackLimit: 1, droppable: true, discardable: true, metadata: { qaOnly: true, temporaryTest: true } } });
  protectedItemId = protectedItem.id;
  await db.inventory.create({ data: { characterId: charA, itemId, quantity: 4 } });
  await db.inventory.create({ data: { characterId: charB, itemId, quantity: 1 } });
  await db.inventory.create({ data: { characterId: charB, itemId: protectedItemId, quantity: 1 } });
  const actorA = { id: charA, account: primary.user.id, session: `qa-live-${run}-a` };
  const actorB = { id: charB, account: peer.user.id, session: `qa-live-${run}-b` };

  const request = randomUUID();
  const created = await drops.voluntary(actorA, { requestId: request, itemCode: code, quantity: 3 });
  const repeated = await drops.voluntary(actorA, { requestId: request, itemCode: code, quantity: 3 });
  record('drop voluntário e repetição idempotente', created.id === repeated.id && (await db.inventory.findUnique({ where: { characterId_itemId: { characterId: charA, itemId } } })).quantity === 1, `um drop ${created.id}; origem ficou com 1`);

  await drops.refresh();
  record('persistência/snapshot após nova leitura do banco', world.rows.some(row => row.id === created.id && row.quantity === 3), `snapshot contém drop de 3; banco Neon QA`);

  const partialRequest = randomUUID();
  await drops.claim(actorB, created.id, { requestId: partialRequest, quantity: 1 });
  await drops.claim(actorB, created.id, { requestId: partialRequest, quantity: 1 });
  const partial = await db.worldDrop.findUnique({ where: { id: created.id } });
  const peerStack = await db.inventory.findUnique({ where: { characterId_itemId: { characterId: charB, itemId } } });
  record('recolhimento por outro personagem, parcial e idempotente', partial?.quantity === 2 && peerStack?.quantity === 2, `drop=${partial?.quantity}; inventário destinatário=${peerStack?.quantity} (1 inicial + 1 recolhido); request repetido`);

  const last = await drops.voluntary(actorA, { requestId: randomUUID(), itemCode: code, quantity: 1 });
  const contenders = await Promise.allSettled([
    drops.claim(actorA, last.id, { requestId: randomUUID(), quantity: 1 }),
    drops.claim(actorB, last.id, { requestId: randomUUID(), quantity: 1 }),
  ]);
  const winners = contenders.filter(x => x.status === 'fulfilled').length;
  record('duas conexões disputando a mesma unidade no PostgreSQL', winners === 1, `${winners} vencedor; ${contenders.length - winners} rejeitado; isolamento transacional`);

  const expired = await db.worldDrop.create({ data: { itemId, sourceCharacterId: charA, originCharacterKey: charA, requestId: randomUUID(), source: 'VOLUNTARY', quantity: 1, x: 0, y: 0, z: 0, createdAt: new Date(Date.now() - 120_000), expiresAt: new Date(Date.now() - 60_000) } });
  await drops.refresh();
  const expiredState = await db.worldDrop.findUnique({ where: { id: expired.id }, select: { state: true } });
  record('expiração persistente e remoção do snapshot', expiredState.state === 'EXPIRED' && !world.rows.some(row => row.id === expired.id), `estado ${expiredState.state}; ausente do mundo compartilhado`);

  deathRequest = randomUUID();
  await health.damage(charB, deathRequest, Math.max(1, peer.hp));
  const deathEvent = await db.healthEvent.findUnique({ where: { characterId_requestId: { characterId: charB, requestId: deathRequest } } });
  const deathDrop = await db.worldDrop.findFirst({ where: { originCharacterKey: charB, requestId: deathRequest, source: 'DEATH', itemId } });
  const protectedStack = await db.inventory.findUnique({ where: { characterId_itemId: { characterId: charB, itemId: protectedItemId } } });
  await health.damage(charB, deathRequest, Math.max(1, peer.hp));
  const deathCount = await db.worldDrop.count({ where: { originCharacterKey: charB, requestId: deathRequest, source: 'DEATH', itemId } });
  record('morte confirmada no serviço, proteção documental e idempotência', deathEvent?.hp === 0 && !!deathDrop && !!protectedStack && deathCount === 1, `queda de saúde criou um drop comum; documento continua no inventário; replay gerou ${deathCount} drop`);

  await drops.refresh();
  record('atualização persistida após recolhimento/morte', world.rows.some(row => row.id === deathDrop.id), 'drop de morte aparece em snapshot originado do banco');
  console.log(JSON.stringify({ environment: 'qa-urban-profile/neondb', reusedCharacters: [charA, charB], tests: result, temporaryFixture: 'cleaned in finally' }));
}

main().catch(error => { console.error(`QA live test failed: ${error.code || error.name}: ${error.message}`); process.exitCode = 1; })
  .finally(async () => {
    try {
      await db.$transaction(async tx => {
        if (itemId || protectedItemId) {
          const ids = [itemId, protectedItemId].filter(Boolean);
          const rows = await tx.worldDrop.findMany({ where: { itemId: { in: ids } }, select: { id: true } });
          if (rows.length) await tx.worldDropClaim.deleteMany({ where: { dropId: { in: rows.map(row => row.id) } } });
          await tx.worldDrop.deleteMany({ where: { itemId: { in: ids } } });
          await tx.inventory.deleteMany({ where: { itemId: { in: ids }, characterId: { in: [charA, charB] } } });
          if (itemId) await tx.item.delete({ where: { id: itemId } });
          if (protectedItemId) await tx.item.delete({ where: { id: protectedItemId } });
        }
        if (hpBefore && peer) await tx.character.update({ where: { id: charB }, data: { hp: hpBefore.hp, hpVersion: hpBefore.hpVersion } });
        if (peer && deathRequest) await tx.healthEvent.deleteMany({ where: { characterId: charB, requestId: deathRequest } });
      });
    } catch (error) { console.error(`QA fixture cleanup requires follow-up: ${error.code || error.name}`); process.exitCode = 1; }
    await db.$disconnect();
  });
