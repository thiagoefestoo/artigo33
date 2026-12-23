require('reflect-metadata');
process.env.NODE_ENV = 'test';
const assert = require('node:assert/strict');
const { test, before, after, mock } = require('node:test');
const { createHash, randomBytes, randomUUID } = require('node:crypto');
const { execFile } = require('node:child_process');
const { mkdtemp, rm } = require('node:fs/promises');
const { tmpdir } = require('node:os');
const { join } = require('node:path');
const { promisify } = require('node:util');
const { Logger } = require('@nestjs/common');
const { Client, Pool } = require('pg');
const { PGlite } = require('@electric-sql/pglite');
const { PGLiteSocketServer } = require('@electric-sql/pglite-socket');
const { createApp } = require('../dist/app');
const { AlphaAccess } = require('../dist/alpha-access');
const { Auth } = require('../dist/auth');
const { Database } = require('../dist/database');
const { databaseDiagnostics } = require('../dist/database-diagnostics');
const { Economy } = require('../dist/economy');
const { Progression } = require('../dist/progression');
const { Inventory } = require('../dist/inventory');
const { PasswordRecovery } = require('../dist/passwords');
const { Operations } = require('../dist/operations');
const { StoresService } = require('../dist/stores');
const { PersonalStorage } = require('../dist/storage');
const { World } = require('../dist/world');

let app, storage, dbServer, pg, origin, embeddedPoolConnect;
const password = 'test-only password 123';
const appearance = { body: 1, hair: 2, outfitColor: '#123456' };
const tag = randomUUID().slice(0, 8);
let owner, outsider, profile, character;
const email = name => `${name}_${tag}@example.test`;
const operationId = randomUUID;

before(async () => {
  if (process.env.ARTIGO33_E2E_DIRECT_URL) {
    process.env.DIRECT_URL = process.env.ARTIGO33_E2E_DIRECT_URL;
    process.env.DATABASE_URL = process.env.ARTIGO33_E2E_DATABASE_URL ?? process.env.DIRECT_URL;
    for (const value of [process.env.DIRECT_URL, process.env.DATABASE_URL]) {
      const target = new URL(value);
      assert.equal(target.hostname, '127.0.0.1', 'Use PostgreSQL descartável no loopback.');
      assert.ok([...target.searchParams.keys()].every(key => key === 'sslmode'), 'Parâmetros locais inesperados.');
    }
  } else {
    storage = await mkdtemp(join(tmpdir(), 'artigo33-pg-'));
    pg = await PGlite.create(storage);
    dbServer = new PGLiteSocketServer({ db: pg, port: 0, host: '127.0.0.1' });
    await dbServer.start();
    const target = dbServer.getServerConn();
    const port = Number(target.split(':').at(-1));
    assert.ok(port > 0, `Invalid PGlite socket: ${target}`);
    process.env.DATABASE_URL = process.env.DIRECT_URL = `postgresql://postgres@127.0.0.1:${port}/postgres?sslmode=disable&connection_limit=1`;
  }
  process.env.JWT_SECRET = randomBytes(32).toString('hex');
  process.env.JWT_REFRESH_SECRET = randomBytes(32).toString('hex');
  process.env.TRUST_PROXY_HOPS = '0';
  await promisify(execFile)(process.execPath, [require.resolve('prisma/build/index.js'), 'migrate', 'deploy']);
  if (pg) {
    // This version of the embedded socket accepts only one database connection at a time.
    const connect = Pool.prototype.connect;
    embeddedPoolConnect = mock.method(Pool.prototype, 'connect', function (...args) {
      this.options.max = 1;
      return connect.apply(this, args);
    });
  }
  app = await createApp();
  await app.listen(0, '127.0.0.1');
  origin = await app.getUrl();
});

after(async () => {
  if (app) {
    const fixtures = { email: { in: [email('owner'), email('outsider')] } };
    await app.get(Database).bankAccount.updateMany({
      where: { character: { user: fixtures } }, data: { balance: 0n },
    });
    await app.get(Database).user.deleteMany({ where: fixtures });
    await app.close();
  }
  if (dbServer) await dbServer.stop();
  embeddedPoolConnect?.mock.restore();
  if (pg) await pg.close();
  if (storage) await rm(storage, { recursive: true });
});

async function call(method, route, status, body, token) {
  const headers = {};
  if (body !== undefined) headers['content-type'] = 'application/json';
  if (token) headers.authorization = `Bearer ${token}`;
  const response = await fetch(origin + route, { method, headers, body: JSON.stringify(body) });
  const raw = await response.text();
  assert.equal(response.status, status, `${method} ${route}: ${raw}`);
  return raw ? JSON.parse(raw) : undefined;
}

test('database diagnostics retain SQLSTATE from a real failed Prisma query', async () => {
  const db = app.get(Database);
  await assert.rejects(db.$queryRaw`SELECT 1 FROM public.artigo33_diagnostics_missing_table LIMIT 0`, error => {
    assert.deepEqual(databaseDiagnostics(error), { codes: ['P2010', '42P01'], category: 'missing_table' });
    return true;
  });
});

test('database diagnostics classify failures and omit raw error messages', () => {
  for (const [code, category] of [
    ['P1001', 'connection'], ['28P01', 'authentication'],
    ['P1011', 'tls'], ['42501', 'permissions'],
  ]) {
    assert.deepEqual(databaseDiagnostics({ code, message: 'private connection details' }), { codes: [code], category });
  }
  assert.deepEqual(databaseDiagnostics({ code: 'private connection details' }), { codes: [], category: 'unknown' });
  const aggregate = new AggregateError([
    Object.assign(new Error('postgres://user:secret@host/db'), { code: '28P01' }),
    Object.assign(new Error('TLS private detail'), { cause: Object.assign(new Error(), { code: 'CERT_HAS_EXPIRED' }) }),
  ], 'private aggregate message');
  const result = databaseDiagnostics(aggregate);
  assert.deepEqual(result, { codes: ['CERT_HAS_EXPIRED', '28P01'], category: 'tls' });
  assert.equal(JSON.stringify(result).includes('secret'), false);
});

test('health probe logs only technical results and respects a per-instance cooldown', async t => {
  const events = [];
  t.mock.method(Logger.prototype, 'log', record => events.push(record));
  assert.deepEqual(await call('GET', '/health', 200), { status: 'ok' });
  assert.deepEqual(events, []);
  assert.deepEqual(await call('GET', '/health?diagnostics=1', 200), { status: 'ok' });
  assert.deepEqual(await call('GET', '/health?diagnostics=1', 200), { status: 'ok' });
  assert.deepEqual(events, [
    { event: 'database_health_probe', step: 'connectivity', result: 'ok' },
    { event: 'database_health_probe', step: 'users_read_access', result: 'ok' },
  ]);
});

test('health, registration, validation and Argon2id persistence', async () => {
  assert.deepEqual(await call('GET', '/health', 200), { status: 'ok' });
  await call('POST', '/auth/register', 400, { email: email('owner'), username: 'owner_' + tag, password: 'too short' });
  owner = await call('POST', '/auth/register', 201, { email: email('owner'), username: 'owner_' + tag, password });
  outsider = await call('POST', '/auth/register', 201, { email: email('outsider'), username: 'outsider_' + tag, password });
  await call('POST', '/auth/register', 409, { email: email('owner'), username: 'owner2_' + tag, password });
  profile = await call('GET', '/auth/me', 200, undefined, owner.accessToken);
  assert.equal(profile.email, email('owner'));
  assert.equal(profile.passwordHash, undefined);
  const row = await app.get(Database).user.findUniqueOrThrow({ where: { id: profile.id } });
  assert.match(row.passwordHash, /^\$argon2id\$/);
});

test('private Alpha gates registration, existing login, access tokens and refresh sessions', async () => {
  const auth = app.get(Auth);
  const previous = auth.alpha;
  const uninvitedEmail = email('private-uninvited');
  const uninvited = await auth.register({
    email: uninvitedEmail, username: 'uninvited_' + tag, password,
  });
  auth.alpha = new AlphaAccess({
    ALPHA_PRIVATE_MODE: 'true',
    ALPHA_ALLOWED_EMAILS: email('owner'),
  });
  try {
    await assert.rejects(
      auth.register({ email: email('blocked'), username: 'blocked_' + tag, password }),
      error => error.getStatus?.() === 403,
    );
    await call('POST', '/auth/login', 401, { email: uninvitedEmail, password });
    await call('GET', '/auth/me', 401, undefined, uninvited.accessToken);
    await call('POST', '/auth/refresh', 401, { refreshToken: uninvited.refreshToken });
    const tokens = await call('POST', '/auth/login', 200, { email: email('owner'), password });
    assert.ok(tokens.accessToken);
    const db = app.get(Database);
    const uninvitedRecord = await db.user.findUniqueOrThrow({ where: { email: uninvitedEmail } });
    const uninvitedSessions = await db.refreshToken.findMany({ where: { userId: uninvitedRecord.id } });
    assert.ok(uninvitedSessions.every(session => session.revokedAt));
  } finally {
    auth.alpha = previous;
  }
});

test('login, refresh rotation, replay detection, logout and access revocation', async () => {
  await call('POST', '/auth/login', 401, { email: email('owner'), password: 'wrong' });
  await call('GET', '/auth/me', 401, undefined, owner.refreshToken);
  const login = await call('POST', '/auth/login', 200, { email: email('owner'), password });
  const rotated = await call('POST', '/auth/refresh', 200, { refreshToken: login.refreshToken });
  assert.notEqual(login.refreshToken, rotated.refreshToken);
  await call('POST', '/auth/refresh', 401, { refreshToken: login.refreshToken });
  await call('GET', '/auth/me', 401, undefined, rotated.accessToken);
  const second = await call('POST', '/auth/login', 200, { email: email('owner'), password });
  await call('POST', '/auth/logout', 204, { refreshToken: second.refreshToken });
  await call('GET', '/auth/me', 401, undefined, second.accessToken);
  await call('POST', '/auth/refresh', 401, { refreshToken: second.refreshToken });
});

test('character ownership, appearance, selection, deletion and three slots', async () => {
  const token = owner.accessToken;
  const input = { requestId: randomUUID(), name: 'João', appearance };
  await call('POST', '/characters', 400, { ...input, career: 'POLICE' }, token);
  await call('POST', '/characters', 400, { ...input, money: 999 }, token);
  const create = () => call('POST', '/characters', 201, input, token);
  const [first, retry] = await Promise.all([create(), create()]);
  character = first;
  assert.equal(first.id, retry.id);
  await call('POST', '/characters', 409, { ...input, name: 'Other' }, token);
  await call('POST', '/characters', 201, { ...input, requestId: randomUUID(), name: 'Cris' }, token);
  const third = await call('POST', '/characters', 201, { ...input, requestId: randomUUID(), name: 'Luca' }, token);
  await call('POST', '/characters', 409, { ...input, requestId: randomUUID(), name: 'Bruna' }, token);
  assert.equal((await call('GET', '/characters', 200, undefined, token)).length, 3);
  const route = '/characters/' + character.id;
  await call('GET', route, 404, undefined, outsider.accessToken);
  await call('PATCH', route, 404, { appearanceVersion: 0, appearance }, outsider.accessToken);
  await call('DELETE', route, 404, undefined, outsider.accessToken);
  await call('POST', route + '/select', 404, undefined, outsider.accessToken);
  await call('PATCH', route, 400, { appearanceVersion: 0, appearance, level: 3 }, token);
  const updated = await call('PATCH', route, 200, { appearanceVersion: 0, appearance: { ...appearance, hair: 5 } }, token);
  assert.equal(updated.appearance.hair, 5);
  await call('POST', route + '/select', 200, undefined, token);
  assert.equal((await call('GET', '/auth/me', 200, undefined, token)).selectedCharacterId, character.id);
  await call('DELETE', '/characters/' + third.id, 409, undefined, token);
  const destination = await call('GET', '/bank/' + character.id, 200, undefined, token);
  await call('POST', '/characters/' + third.id + '/select', 200, undefined, token);
  const drain = { requestId: randomUUID(), recipientKey: destination.pixKey, cents: '100000' };
  await call('POST', '/bank/' + third.id + '/pix', 201, drain, token);
  await call('DELETE', '/characters/' + third.id, 204, undefined, token);
  await call('POST', route + '/select', 200, undefined, token);
  const retained = await call('GET', '/bank/' + character.id + '/history', 200, undefined, token);
  assert.equal(retained.items[0].senderName, 'Luca');
  await call('POST', '/characters', 201, { ...input, requestId: randomUUID(), name: 'Bruna' }, token);
});

test('authenticated central item catalog preserves stable codes and enforces stack limits', async () => {
  const db = app.get(Database);
  await call('GET', '/inventory/catalog', 401);
  const existing = await call('GET', '/inventory/catalog', 200, undefined, owner.accessToken);
  const pistol = existing.find(item => item.code === 'test.44c.pistol_compact_east');
  assert.ok(pistol);
  assert.equal(pistol.assetKey, pistol.code);
  assert.equal(pistol.category, 'weapon');
  assert.equal(pistol.stackLimit, 1);
  assert.equal(pistol.equippable, true);
  assert.equal(pistol.equipmentSlot, 'hand_right');

  const code = 'test.catalog.' + tag;
  const item = await db.item.create({ data: {
    code, assetKey: code, name: 'Catálogo QA', category: 'clothing', description: 'Definição temporária do teste',
    stackLimit: 3, storable: true, metadata: { testOnly: true }, definitionVersion: 1,
  } });
  try {
    const catalog = await call('GET', '/inventory/catalog', 200, undefined, owner.accessToken);
    assert.equal(catalog.find(row => row.code === code)?.stackLimit, 3);
    await assert.rejects(db.item.create({ data: { code, assetKey: code, name: 'Duplicate', category: 'clothing', description: '' } }));
    await assert.rejects(db.item.create({ data: { code: code + '.bad', name: 'Invalid', category: 'bad-category', description: '' } }));
    await app.get(Inventory).acquire(profile.id, character.id, item.id, 2, operationId());
    await assert.rejects(app.get(Inventory).acquire(profile.id, character.id, item.id, 2, operationId()), { status: 409 });
    assert.equal((await call('GET', '/inventory/' + character.id, 200, undefined, owner.accessToken))
      .find(row => row.itemId === item.id)?.quantity, 2);
    await call('GET', '/inventory/' + character.id, 404, undefined, outsider.accessToken);
  } finally {
    await db.inventory.deleteMany({ where: { itemId: item.id } });
    await db.item.delete({ where: { id: item.id } });
  }
});

test('voluntary drops are server-owned, protected-item safe, and idempotent', async t => {
  const db=app.get(Database), world=app.get(require('../dist/world').World);
  const drops=app.get(require('../dist/drops').DropsService);
  const actor=await app.get(Auth).worldIdentity(owner.accessToken,character.id);
  t.mock.method(world,'positionForInteraction',()=>({x:1,y:0,z:1}));
  t.mock.method(world,'connected',()=>true);
  const code='test.voluntary.'+tag;
  const item=await db.item.create({data:{code,assetKey:code,name:'Voluntary QA',category:'material',description:'temporary fixture',stackLimit:5,droppable:true,metadata:{testOnly:true}}});
  const protectedCode='test.protected.'+tag;
  const protectedDef=await db.item.create({data:{code:protectedCode,assetKey:protectedCode,name:'Document QA',category:'document',description:'protected fixture',stackLimit:1,droppable:true}});
  await db.inventory.create({data:{characterId:character.id,itemId:item.id,quantity:4}});
  await db.inventory.create({data:{characterId:character.id,itemId:protectedDef.id,quantity:1}});
  t.after(async()=>{await db.worldDropClaim.deleteMany({where:{drop:{itemId:{in:[item.id,protectedDef.id]}}}});await db.worldDrop.deleteMany({where:{itemId:{in:[item.id,protectedDef.id]}}});await db.inventory.deleteMany({where:{itemId:{in:[item.id,protectedDef.id]}}});await db.item.deleteMany({where:{id:{in:[item.id,protectedDef.id]}}});});
  await call('GET','/characters/'+character.id+'/drops',401);
  const requestId=randomUUID();
  const first=await drops.voluntary(actor,{requestId,itemCode:code,quantity:2});
  const retry=await drops.voluntary(actor,{requestId,itemCode:code,quantity:2});
  assert.equal(first.id,retry.id);
  await assert.rejects(drops.voluntary(actor,{requestId,itemCode:protectedCode,quantity:1}),e=>e.getStatus?.()===409);
  await assert.rejects(drops.voluntary(actor,{requestId:randomUUID(),itemCode:code,quantity:3}),e=>e.getStatus?.()===409);
  assert.equal((await db.inventory.findUniqueOrThrow({where:{characterId_itemId:{characterId:character.id,itemId:item.id}}})).quantity,2);
  assert.equal((await db.inventory.findUniqueOrThrow({where:{characterId_itemId:{characterId:character.id,itemId:protectedDef.id}}})).quantity,1);
  assert.equal(await db.worldDrop.count({where:{itemId:item.id}}),1);
});

test('mission catalog rejects ambiguous objectives, duplicate keys and invalid rewards', () => {
  const { Missions } = require('../dist/missions');
  const d = { key: 'one', kind: 'general', minLevel: 1, objectives: ['a'] };
  for (const list of [[d, d], [{ ...d, objectives: [] }], [{ ...d, objectives: ['a', 'a'] }],
    [{ ...d, awardXp: 500 }], [{ ...d, minLevel: 0 }]])
    assert.throws(() => new Missions(null, null, list), RangeError);
});

test('mission ownership, persisted objectives, expired training, admission and single rewards', async () => {
  const { Missions } = require('../dist/missions');
  const { Careers } = require('../dist/careers');
  const { Progression } = require('../dist/progression');
  const db = app.get(Database);
  const rules = { objectives: ['credit'], xpPerLevel: 50, missionXp: { job: 75 }, ranks: [] };
  const careers = new Careers({ POLICE: rules, BUSINESS: rules, CRIMINAL: rules });
  const base = { path: 'POLICE', minLevel: 1, objectives: ['a'] };
  const definitions = [
    { ...base, key: 'prep', kind: 'training', credit: 'credit' },
    { ...base, key: 'exam', kind: 'final' },
    { ...base, key: 'job', kind: 'career', objectives: ['a', 'b'], awardXp: true },
    { ...base, key: 'bad', kind: 'career', awardXp: true },
  ];
  const service = () => new Missions(careers, app.get(Progression), definitions);
  const m = service();
  const id = character.id;
  const rollback = new Error('mission rollback');
  await assert.rejects(db.$transaction(async tx => {
    const args = [tx, profile.id, id];
    const first = await careers.start(...args, 'POLICE');
    await assert.rejects(app.get(Missions).start(...args, 'prep', first), RangeError);
    await assert.rejects(m.start(tx, randomUUID(), id, 'prep', first), RangeError);
    await assert.rejects(m.start(...args, 'job'), RangeError);
    await assert.rejects(m.start(...args, 'exam', first), RangeError);
    await m.start(...args, 'prep', first);
    await careers.start(...args, 'BUSINESS');
    const attempt = await careers.start(...args, 'POLICE');
    await assert.rejects(m.objective(...args, 'prep', 'a', first), RangeError);
    await tx.character.update({ where: { id }, data: { level: 10, totalXp: 4500, currentXp: 0 } });
    await m.start(...args, 'exam', attempt);
    await m.objective(...args, 'exam', 'a', attempt);
    await assert.rejects(m.complete(...args, 'exam', attempt), RangeError);
    await m.start(...args, 'prep', attempt);
    await m.objective(...args, 'prep', 'a', attempt);
    await m.complete(...args, 'prep', attempt);
    await m.complete(...args, 'exam', attempt);
    await assert.rejects(m.complete(...args, 'exam', attempt), RangeError);
    await m.start(...args, 'bad');
    await m.objective(...args, 'bad', 'a');
    await assert.rejects(m.complete(...args, 'bad'), RangeError);
    await m.start(...args, 'job');
    await assert.rejects(m.objective(...args, 'job', 'fake'), RangeError);
    await m.objective(...args, 'job', 'a');
    await m.objective(...args, 'job', 'a');
    assert.deepEqual((await service().start(...args, 'job')).objectives, ['a']);
    await assert.rejects(m.complete(...args, 'job'), RangeError);
    assert.equal((await m.objective(...args, 'job', 'b')).state, 'READY');
    await m.complete(...args, 'job');
    assert.equal((await service().complete(...args, 'job')).state, 'COMPLETED');
    const c = await tx.character.findUniqueOrThrow({ where: { id } });
    assert.deepEqual([c.career, c.careerXp, c.careerLevel, c.totalXp], ['POLICE', 75, 2, 4600]);
    throw rollback;
  }), rollback);
  assert.equal(await db.missionRun.count({ where: { characterId: id } }), 0);
});

test('server-only training, permanent career, independent XP and eight ranks', async () => {
  const db = app.get(Database);
  const { Careers } = require('../dist/careers');
  const rules = { objectives: ['a'], xpPerLevel: 50, missionXp: { a: 100, b: 0, c: 50 },
    ranks: Array.from({ length: 8 }, () => ({ xp: 150, missions: 3 })) };
  const service = new Careers({ POLICE: rules, BUSINESS: rules, CRIMINAL: rules });
  const id = character.id;
  const run = (method, ...args) => db.$transaction(tx => service[method](tx, profile.id, id, ...args));
  const read = () => db.character.findUniqueOrThrow({ where: { id } });
  const before = await read();
  assert.deepEqual([before.level, before.careerRank, before.trainingCareer, before.factionSlot], [1, 0, null, null]);
  await assert.rejects(db.$transaction(tx => service.start(tx, randomUUID(), id, 'POLICE')), RangeError);
  await assert.rejects(run('start', 'UNEMPLOYED'), RangeError);
  const first = await run('start', 'POLICE');
  await assert.rejects(run('approveFinal', first), RangeError);
  await run('objective', first, 'a');
  await run('approveFinal', first);
  await assert.rejects(run('join', first), RangeError);
  await assert.rejects(db.$transaction(tx => app.get(Careers).approveFinal(tx, profile.id, id, first)), RangeError);
  const second = await run('start', 'BUSINESS');
  assert.equal(await run('start', 'BUSINESS'), second);
  const switched = await read();
  assert.deepEqual([switched.career, switched.trainingObjectives, switched.trainingFinalPassed,
    switched.level, switched.totalXp], ['UNEMPLOYED', [], false, before.level, before.totalXp]);
  await assert.rejects(run('objective', first, 'a'), RangeError);
  await assert.rejects(run('completeMission', 'BUSINESS', 'a'), RangeError);
  // Roll back simulated level and official admission to leave the shared fixture intact.
  const rollback = new Error('rollback');
  await assert.rejects(db.$transaction(async tx => {
    const args = [tx, profile.id, id];
    await tx.character.update({ where: { id }, data: { level: 10, totalXp: 4500 } });
    const attempt = await service.start(...args, 'CRIMINAL');
    await service.objective(...args, attempt, 'a');
    await assert.rejects(service.join(...args, attempt), RangeError);
    await service.approveFinal(...args, attempt);
    await service.join(...args, attempt);
    await assert.rejects(service.start(...args, 'POLICE'), RangeError);
    await assert.rejects(service.completeMission(...args, 'POLICE', 'a'), RangeError);
    await assert.rejects(service.completeMission(...args, 'CRIMINAL', 'invalid'), RangeError);
    for (const key of ['a', 'a', 'b']) await service.completeMission(...args, 'CRIMINAL', key);
    await assert.rejects(service.promote(...args, 0), RangeError);
    await service.completeMission(...args, 'CRIMINAL', 'c');
    for (let rank = 0; rank < 8; rank++) await service.promote(...args, rank);
    await assert.rejects(service.promote(...args, 8), RangeError);
    const c = await tx.character.findUniqueOrThrow({ where: { id } });
    assert.deepEqual([c.career, c.trainingId, c.careerXp, c.careerLevel, c.careerRank, c.level, c.totalXp],
      ['CRIMINAL', null, 150, 4, 8, 10, 4500]);
    assert.equal(await tx.careerChange.count({ where: { characterId: id } }), 1);
    throw rollback;
  }), e => e === rollback);
});

test('private urban profile, authorized transitions, persistence and bounds', async () => {
  const db = app.get(Database);
  const service = app.get(require('../dist/profile').UrbanProgress);
  const id = character.id;
  const sibling = await db.character.findFirstOrThrow({ where: { userId: profile.id, name: 'Cris' } });
  const path = '/characters/' + id + '/profile';
  const read = () => call('GET', path, 200, undefined, owner.accessToken);
  await call('GET', path, 404, undefined, outsider.accessToken);
  await call('GET', path, 401);
  await call('PATCH', path, 404, { career: 'POLICE', energy: 10, driving: 90 }, owner.accessToken);
  const original = await read();
  assert.equal(original.career, 'UNEMPLOYED');
  assert.equal(original.profession, 'Desempregado');
  for (const key of ['health','energy','breath','hygiene']) assert.equal(original[key], 100);
  for (const key of ['careerXp','careerLevel','records','respect','citySeconds','hunger','thirst','stress',
    'driving','piloting','fitness','mechanics','technology','medicine','negotiation','cooking','fishing','marksmanship'])
    assert.equal(original[key], 0);
  await db.$transaction(async tx => {
    await service.adjust(tx, sibling.id, 'energy', -100);
    await service.adjust(tx, sibling.id, 'energy', -2);
    await service.advance(tx, sibling.id, 'driving', 99);
    await service.advance(tx, sibling.id, 'driving', 2);
  });
  await assert.rejects(db.character.update({ where: { id }, data: { careerLevel: 1 } }));
  await assert.rejects(db.character.update({ where: { id }, data: { hunger: -1 } }));
  await assert.rejects(db.character.update({ where: { id }, data: { driving: 101 } }));
  const other = await call('GET', '/characters/' + sibling.id + '/profile', 200, undefined, owner.accessToken);
  assert.deepEqual([other.career, other.careerLevel, other.level, other.records, other.energy, other.driving],
    ['UNEMPLOYED', 0, 1, 0, 0, 100]);
  assert.equal(await db.careerChange.count({ where: { characterId: sibling.id } }), 0);
  assert.deepEqual(await read(), original);
  assert.equal(original.bankCents, (await call('GET', '/bank/' + id, 200, undefined, owner.accessToken)).balance);
});

test('world time excludes offline gaps and overlapping reconnects', async t => {
  const db = app.get(Database);
  const elapsed = async () => Number((await db.character.findUniqueOrThrow({ where: { id: character.id } })).cityMs);
  const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
  const before = await elapsed();
  const start = performance.now();
  const a = await joinWorld(t, character.id, owner.accessToken);
  await pause(250);
  const b = await joinWorld(t, character.id, owner.accessToken);
  await pause(250);
  a.socket.terminate();
  b.socket.terminate();
  const limit = performance.now() - start + 120;
  await pause(200);
  const end = await elapsed();
  assert.ok(end - before >= 480 && end - before <= limit);
  await pause(150);
  assert.equal(await elapsed(), end);
  const c = await joinWorld(t, character.id, owner.accessToken);
  const input = { protocol: 2, x: 0, y: 0, z: 0, look: 0, pitch: 0, aim: false, phone: 0, reload: false, recoil: false };
  for (let seq = 1; seq <= 3; seq++) {
    await pause(5200);
    c.socket.send(JSON.stringify({ ...input, seq }));
  }
  const partial = await elapsed() - end;
  assert.ok(partial >= 15000 && partial < 16000);
  c.socket.terminate();
});

test('BB lifetime grants survive Pix, deletion, slot reuse and competing creations', async t => {
  const db = app.get(Database);
  const registration = { email: email('bbcap'), username: 'bbcap_' + tag, password };
  const { accessToken: token } = await call('POST', '/auth/register', 201, registration);
  const userId = (await call('GET', '/auth/me', 200, undefined, token)).id;
  t.after(async () => {
    await db.bankAccount.updateMany({ where: { character: { userId } }, data: { balance: 0n } });
    await db.user.delete({ where: { id: userId } });
  });
  const create = name => call('POST', '/characters', 201, { name, appearance, requestId: randomUUID() }, token);
  async function select(id) {
    await call('POST', '/characters/' + id + '/select', 200, undefined, token);
    return call('GET', '/bank/' + id, 200, undefined, token);
  }
  const first = await create('Principal');
  const target = await select(first.id);
  assert.equal(target.balance, '100000');
  async function drainAndDelete(id) {
    assert.equal((await select(id)).balance, '100000');
    const pix = { requestId: randomUUID(), recipientKey: target.pixKey, cents: '100000' };
    await call('POST', '/bank/' + id + '/pix', 201, pix, token);
    await call('DELETE', '/characters/' + id, 204, undefined, token);
    assert.ok(await db.bankOpeningGrant.findUnique({ where: { characterId: id } }));
  }
  await drainAndDelete((await create('Segundo')).id);
  const pair = await Promise.all([create('Terceiro'), create('Quarto')]);
  const balances = await db.bankAccount.findMany({
    where: { characterId: { in: pair.map(c => c.id) } }, orderBy: { balance: 'asc' },
  });
  assert.deepEqual(balances.map(b => b.balance), [0n, 100000n]);
  await drainAndDelete(balances[1].characterId);
  await call('DELETE', '/characters/' + balances[0].characterId, 204, undefined, token);
  for (const c of await Promise.all([create('Quinto'), create('Sexto')]))
    assert.equal((await select(c.id)).balance, '0');
  assert.equal((await select(first.id)).balance, '300000');
  assert.equal(await db.bankOpeningGrant.count({ where: { userId } }), 3);
  assert.equal((await call('GET', '/bank/' + first.id + '/history', 200, undefined, token)).items.length, 2);
});

test('character retry, concurrent edits and reconnect after restart', async () => {
  const token = owner.accessToken;
  const route = '/characters/' + character.id;
  const before = await call('GET', route, 200, undefined, token);
  assert.equal(before.appearance.hair, 5);
  await call('PATCH', route, 400, { appearance }, token);
  const edits = await Promise.all([6, 7].map(hair => fetch(origin + route, {
    method: 'PATCH', headers: { authorization: 'Bearer ' + token, 'content-type': 'application/json' },
    body: JSON.stringify({ appearanceVersion: before.appearanceVersion, appearance: { ...appearance, hair } }),
  })));
  assert.deepEqual(edits.map(r => r.status).sort(), [200, 409]);
  const saved = await edits.find(r => r.ok).json();
  assert.equal(saved.appearanceVersion, before.appearanceVersion + 1);
  const receipt = await app.get(Database).characterCreation.findFirstOrThrow({ where: { characterId: character.id } });
  async function connect() {
    const WS = require('ws');
    const socket = new WS(origin.replace('http:', 'ws:') + '/world', {
      headers: { authorization: 'Bearer ' + token, 'X-Character-Id': character.id, 'X-World-Protocol': '2' },
    });
    try {
      const frame = await new Promise((resolve, reject) => {
        const timeout = setTimeout(() => reject(new Error('missing world frame')), 5000);
        socket.once('error', reject);
        socket.once('close', () => { clearTimeout(timeout); reject(new Error('disconnected')); });
        socket.once('message', data => { clearTimeout(timeout); resolve(JSON.parse(data)); });
      });
      assert.equal(frame.players.find(p => p.id === character.id)?.name, saved.name);
    } finally { socket.terminate(); }
  }
  await connect();
  await app.close();
  app = await createApp();
  await app.listen(0, '127.0.0.1');
  origin = await app.getUrl();
  assert.equal((await call('GET', '/auth/me', 200, undefined, token)).selectedCharacterId, saved.id);
  assert.deepEqual(await call('GET', route, 200, undefined, token), saved);
  assert.deepEqual(await call('POST', '/characters', 201, {
    requestId: receipt.requestId, name: saved.name, appearance,
  }, token), saved);
  assert.equal((await call('GET', '/characters', 200, undefined, token)).length, 3);
  await connect();
});

test('dice boundaries and random sampling across all allowed faces', () => {
  const { rollDice } = require('../dist/dice');
  assert.throws(() => rollDice({ count: 21, faces: 6, modifier: 0 }), e => e.getStatus() === 400);
  for (const faces of [4, 6, 8, 10, 12, 20, 100]) {
    const seen = new Set();
    for (let i = 0; i < 500; i++) {
      const modifier = i % 2 ? -100 : 100;
      const { values, total } = rollDice({ count: 20, faces, modifier });
      assert.equal(values.length, 20);
      for (const n of values) {
        assert.ok(Number.isInteger(n) && n >= 1 && n <= faces);
        seen.add(n);
      }
      assert.equal(total, values.reduce((sum, n) => sum + n, modifier));
    }
    assert.equal(seen.size, faces);
  }
});

async function joinWorld(t, id, access, protocol = 2) {
  const WS = require('ws');
  const states = new Map();
  const headers = { authorization: 'Bearer ' + access, 'X-Character-Id': id };
  if (protocol != null) headers['X-World-Protocol'] = String(protocol);
  const socket = new WS(origin.replace('http:', 'ws:') + '/world', {
    headers,
  });
  const received = [];
  t.after(() => socket.terminate());
  socket.on('message', data => {
    const frame = JSON.parse(data);
    for (const player of frame.players) states.set(player.id, player);
    if (frame.roll) received.push(frame.roll);
  });
  await require('node:events').once(socket, 'message', { signal: AbortSignal.timeout(5000) });
  return { socket, received, states };
}

test('world protocol v2 synchronizes validated Y and rejects legacy v1 sessions without authoritative Y', async t => {
  const temporary = await call('POST', '/auth/register', 201, {
    email: email('world-protocol'), username: 'world_protocol_' + tag, password,
  });
  const peer = await call('POST', '/characters', 201, {
    name: 'VerticalObserver', requestId: randomUUID(), appearance,
  }, temporary.accessToken);
  await call('POST', '/characters/' + peer.id + '/select', 200, undefined, temporary.accessToken);
  t.after(async () => {
    await app.get(Database).bankAccount.updateMany({ where: { characterId: peer.id }, data: { balance: 0n } });
    await app.get(Database).user.delete({ where: { email: email('world-protocol') } });
  });

  const a = await joinWorld(t, character.id, owner.accessToken, 2);
  const b = await joinWorld(t, peer.id, temporary.accessToken, 2);
  const waitForY = async (observer, id, expected) => {
    const until = Date.now() + 2500;
    while (Date.now() < until) {
      const value = observer.states.get(id);
      if (value?.protocol === 2 && Math.abs(value.y - expected) < .002) return value;
      await new Promise(resolve => setTimeout(resolve, 25));
    }
    assert.fail(`world v2 Y state was not observed for ${id}`);
  };
  a.socket.send(JSON.stringify({ protocol: 2, seq: 1, x: 0, y: 2, z: 0, look: 0, pitch: 0,
    aim: false, phone: 0, reload: false, recoil: false }));
  const remote = await waitForY(b, character.id, 1.5);
  assert.equal(remote.vy, 10);
  assert.equal((await waitForY(a, character.id, 1.5)).protocol, 2);

  a.socket.send(JSON.stringify({ protocol: 2, seq: 2, x: 0, y: null, z: 0, look: 0, pitch: 0,
    aim: false, phone: 0, reload: false, recoil: false }));
  const rejected = await new Promise(resolve => a.socket.once('close', (code) => resolve(code)));
  assert.equal(rejected, 1008);

  const rejectV2 = async raw => {
    const client = await joinWorld(t, peer.id, temporary.accessToken, 2);
    client.socket.send(raw);
    assert.equal(await new Promise(resolve => client.socket.once('close', code => resolve(code))), 1008);
  };
  const invalid = { protocol: 2, seq: 1, x: 0, y: 0, z: 0, look: 0, pitch: 0,
    aim: false, phone: 0, reload: false, recoil: false };
  invalid.protocol = 1;
  await rejectV2(JSON.stringify(invalid));
  invalid.protocol = 2; invalid.y = 5.01;
  await rejectV2(JSON.stringify(invalid));
  invalid.y = 'not-finite';
  await rejectV2(JSON.stringify(invalid));

  for (const legacyProtocol of [undefined, '1']) {
    const headers = { authorization: 'Bearer ' + owner.accessToken, 'X-Character-Id': character.id };
    if (legacyProtocol) headers['X-World-Protocol'] = legacyProtocol;
    const legacy = new (require('ws'))(origin.replace('http:', 'ws:') + '/world', { headers });
    t.after(() => legacy.terminate());
    const [legacyCode, legacyReason] = await new Promise(resolve =>
      legacy.once('close', (code, reason) => resolve([code, reason.toString()])));
    assert.equal(legacyCode, 4005);
    assert.match(legacyReason, /Atualize o ARTIGO33/);
  }
});

test('dice authorization, validation, duplicate suppression, spam and world delivery', async t => {
  const token = owner.accessToken;
  const route = '/characters/' + character.id + '/rolls';
  const input = { requestId: randomUUID(), count: 20, faces: 100, modifier: 100 };
  const roll = (body, status = 201) => call('POST', route, status, body, token);
  await call('POST', route, 401, input);
  await call('POST', route, 401, input, outsider.accessToken);
  await roll(input, 403);
  const peer = await call('POST', '/characters', 201, {
    name: 'Observer', requestId: randomUUID(), appearance,
  }, outsider.accessToken);
  await call('POST', '/characters/' + peer.id + '/select', 200, undefined, outsider.accessToken);
  t.after(async () => {
    await app.get(Database).bankAccount.update({ where: { characterId: peer.id }, data: { balance: 0n } });
    await call('DELETE', '/characters/' + peer.id, 204, undefined, outsider.accessToken);
  });
  const a = await joinWorld(t, character.id, token);
  const b = await joinWorld(t, peer.id, outsider.accessToken);
  for (const invalid of [
    { count: 0 }, { count: 21 }, { count: 1.5 }, { count: '1' }, { faces: 3 }, { faces: 101 },
    { faces: '6' }, { modifier: -101 }, { modifier: 101 }, { modifier: 0.5 }, { modifier: null },
    { requestId: 'bad' }, { requestId: undefined }, { values: [100] }, { total: 999 },
    { characterId: peer.id }, { id: randomUUID() }, { critical: true },
  ]) await roll({ ...input, ...invalid }, 400);
  const [first, retry] = await Promise.all([roll(input), roll(input)]);
  assert.deepEqual(first, retry);
  assert.equal(first.characterId, character.id);
  assert.equal(first.values.length, 20);
  assert.equal(first.total, first.values.reduce((sum, n) => sum + n, 100));
  assert.ok(first.id && !first.userId && !first.requestId);
  await roll({ ...input, modifier: 1 }, 409);
  const next = { requestId: randomUUID(), count: 1, faces: 4, modifier: -100 };
  await roll(next, 429);
  a.socket.terminate();
  const rejoined = await joinWorld(t, character.id, token);
  assert.deepEqual(await roll(input), first);
  await new Promise(resolve => setTimeout(resolve, 1050));
  const second = await roll(next);
  assert.equal(second.values.length, 1);
  assert.ok(second.total >= -99 && second.total <= -96);
  assert.notEqual(first.id, second.id);
  for (let i = 0; i < 100 && (b.received.length < 2 || !rejoined.received.length); i++)
    await new Promise(resolve => setTimeout(resolve, 10));
  assert.deepEqual(a.received, [first]);
  assert.deepEqual(b.received, [first, second]);
  assert.deepEqual(rejoined.received, [second]);
});

test('HP atomic changes, limits, incapacity, respawn, two clients and reconnect', async t => {
  const health = app.get(require('../dist/health').HealthService);
  const db = app.get(Database);
  const token = owner.accessToken;
  const id = character.id;
  const route = '/characters/' + id;
  const get = () => call('GET', route, 200, undefined, token);
  const respawn = (body, status = 201) => call('POST', route + '/respawn', status, body, token);
  const initial = await get();
  assert.deepEqual([initial.hp, initial.maxHp, initial.hpVersion], [100, 100, 0]);
  await call('PATCH', route, 400, { appearance, appearanceVersion: initial.appearanceVersion, hp: 500 }, token);
  for (const action of ['damage', 'heal'])
    await call('POST', route + '/' + action, 404, { amount: 20 }, token);
  for (const n of [-1, 0, 1.5, NaN, 2147483648])
    await assert.rejects(health.damage(id, randomUUID(), n), RangeError);
  const peer = await call('POST', '/characters', 201, {
    name: 'HealthObserver', requestId: randomUUID(), appearance,
  }, outsider.accessToken);
  await call('POST', '/characters/' + peer.id + '/select', 200, undefined, outsider.accessToken);
  t.after(async () => {
    await app.get(Database).bankAccount.update({ where: { characterId: peer.id }, data: { balance: 0n } });
    await call('DELETE', '/characters/' + peer.id, 204, undefined, outsider.accessToken);
  });
  const dropItem = await db.item.create({data:{code:'test.drop.'+tag,assetKey:'test.drop.'+tag,name:'Drop QA',category:'material',description:'temporary fixture',stackLimit:5,droppable:true,discardable:true,active:true,metadata:{testOnly:true}}});
  await db.inventory.create({data:{characterId:id,itemId:dropItem.id,quantity:3}});
  t.after(async()=>{ await db.worldDropClaim.deleteMany({where:{drop:{itemId:dropItem.id}}}); await db.worldDrop.deleteMany({where:{itemId:dropItem.id}}); await db.inventory.deleteMany({where:{itemId:dropItem.id}}); await db.item.delete({where:{id:dropItem.id}}); });
  await db.character.update({ where: { id }, data: { maxHp: 130 } });
  let a = await joinWorld(t, id, token);
  const b = await joinWorld(t, peer.id, outsider.accessToken);
  async function synced(hp) {
    for (let i = 0; i < 150; i++) {
      if ([a, b].every(c => c.states.get(id)?.hp === hp && c.states.get(id).maxHp === 130)) return;
      await new Promise(resolve => setTimeout(resolve, 10));
    }
    assert.fail('HP did not reach both players: ' + hp);
  }
  await respawn({ requestId: randomUUID(), hpVersion: 0 }, 409);
  const hit = randomUUID(), heal = randomUUID();
  await Promise.all([health.damage(id, hit, 30), health.damage(id, hit, 30),
    health.heal(id, heal, 5), health.heal(id, heal, 5), health.damage(id, randomUUID(), 10)]);
  assert.equal((await get()).hp, 65);
  await synced(65);
  await assert.rejects(health.damage(id, hit, 40), e => e.getStatus() === 409);
  await assert.rejects(health.heal(id, hit, 30), e => e.getStatus() === 409);
  assert.equal((await health.heal(id, randomUUID(), 999)).hp, 130);
  const down = await health.damage(id, randomUUID(), 999);
  assert.equal(down.hp, 0);
  assert.equal(await db.inventory.count({where:{characterId:id,itemId:dropItem.id}}),0,'confirmed death transfers eligible carried items');
  const createdDrop=await db.worldDrop.findFirstOrThrow({where:{itemId:dropItem.id,state:'ACTIVE'}});
  assert.equal(createdDrop.quantity,3);
  await health.damage(id,createdDrop.requestId,999);
  assert.equal(await db.worldDrop.count({where:{itemId:dropItem.id}}),1,'repeated death event cannot duplicate drops');
  const authService=app.get(Auth);
  const peerActor=await authService.worldIdentity(outsider.accessToken,peer.id);
  const drops=app.get(require('../dist/drops').DropsService);
  const claimRequest=randomUUID();
  const claims=await Promise.all([drops.claim(peerActor,createdDrop.id,{requestId:claimRequest,quantity:2}),drops.claim(peerActor,createdDrop.id,{requestId:claimRequest,quantity:2})]);
  assert.deepEqual(claims,[{accepted:true,quantity:2},{accepted:true,quantity:2}]);
  assert.equal(await db.inventory.findUniqueOrThrow({where:{characterId_itemId:{characterId:peer.id,itemId:dropItem.id}}}).then(row=>row.quantity),2);
  assert.equal((await db.worldDrop.findUniqueOrThrow({where:{id:createdDrop.id}})).quantity,1);
  const competition=await Promise.allSettled([
    drops.claim(peerActor,createdDrop.id,{requestId:randomUUID(),quantity:1}),
    drops.claim(peerActor,createdDrop.id,{requestId:randomUUID(),quantity:1}),
  ]);
  assert.equal(competition.filter(result=>result.status==='fulfilled').length,1,'only the remaining server quantity can be claimed');
  await synced(0);
  assert.equal((await call('GET', route + '/profile', 200, undefined, token)).health, 0);
  const blocked = randomUUID();
  assert.equal((await health.heal(id, blocked, 50)).hp, 0);
  a.socket.terminate();
  a = await joinWorld(t, id, token);
  await synced(0);
  const world = app.get(require('../dist/world').World);
  world.loadout(id, (await db.character.findUniqueOrThrow({where:{id},select:{loadoutRevision:true}})).loadoutRevision + 1, true);
  a.socket.send(JSON.stringify({ protocol: 2, seq: 1, x: 0, y: 0, z: 0, look: 0, pitch: 0, aim: true, phone: 0,
    reload: false, recoil: true, hp: 130 }));
  for (let i = 0; i < 100 && b.states.get(id)?.ack !== 1; i++) await new Promise(r => setTimeout(r, 10));
  const state = b.states.get(id);
  assert.deepEqual([state.ack, state.armed, state.hp, state.recoil], [1, true, 0, 0]);
  const input = { requestId: randomUUID(), hpVersion: down.hpVersion };
  await call('POST', route + '/respawn', 401, input, outsider.accessToken);
  await respawn({ ...input, hp: 10 }, 400);
  await respawn({ ...input, hpVersion: 0 }, 409);
  const [first, retry] = await Promise.all([respawn(input), respawn(input)]);
  assert.deepEqual(first, retry);
  assert.equal(first.hp, 130);
  await synced(130);
  await health.damage(id, randomUUID(), 130);
  await respawn(input);
  await respawn({ ...input, requestId: randomUUID() }, 409);
  assert.equal((await get()).hp, 0);
  await synced(0);
  await respawn({ requestId: randomUUID(), hpVersion: (await get()).hpVersion });
  await health.damage(id, randomUUID(), 30);
  await health.heal(id, blocked, 50);
  assert.equal((await get()).hp, 100);
  await synced(100);
  await db.character.update({ where: { id }, data: { maxHp: 100 } });
});

test('BB private balances, Pix idempotency, conservation, overdraft, pagination and offline receipts', async t => {
  const db = app.get(Database);
  const token = outsider.accessToken;
  const payer = await call('POST', '/characters', 201, { name: 'Cris', requestId: randomUUID(), appearance }, token);
  t.after(async () => {
    await db.bankAccount.update({ where: { characterId: payer.id }, data: { balance: 0n } });
    await call('DELETE', '/characters/' + payer.id, 204, undefined, token);
  });
  const a = '/bank/' + payer.id, b = '/bank/' + character.id;
  const account = () => call('GET', a, 200, undefined, token);
  const other = () => call('GET', b, 200, undefined, owner.accessToken);
  await call('GET', a, 404, undefined, token);
  await call('POST', '/characters/' + payer.id + '/select', 200, undefined, token);
  const x = await account(), y = await other();
  assert.equal(x.balance, '100000');
  assert.equal(y.balance, '200000');
  assert.notEqual(x.pixKey, y.pixKey);
  const names = await call('GET', b + '/recipients?q=Cris', 200, undefined, owner.accessToken);
  assert.equal(names.items.length, 2);
  assert.notEqual(names.items[0].pixKey, names.items[1].pixKey);
  const found = await call('GET', a + '/recipients?q=' + y.pixKey, 200, undefined, token);
  assert.deepEqual(found.items, [{ pixKey: y.pixKey, name: character.name }]);
  await call('GET', a, 401);
  await call('GET', b, 404, undefined, token);
  await call('GET', b + '/history', 404, undefined, token);
  const input = { requestId: randomUUID(), cents: '1', recipientKey: y.pixKey };
  const send = (body, status = 201) => call('POST', a + '/pix', status, body, token);
  await call('POST', a + '/pix', 401, input);
  await call('POST', b + '/pix', 404, input, token);
  await send({ ...input, requestId: randomUUID(), recipientKey: randomUUID() }, 404);
  for (const cents of ['0', '-5', '1.5', '1e5', '001', '9223372036854775808', '99999999999999999999', 12, null])
    await send({ ...input, cents }, 400);
  await send({ ...input, senderKey: x.pixKey }, 400);
  await send({ ...input, recipientKey: x.pixKey }, 400);
  await send({ ...input, cents: '100001', requestId: randomUUID() }, 409);
  const [first, replay] = await Promise.all([send(input), send(input)]);
  assert.deepEqual(first, replay);
  await send({ ...input, cents: '3' }, 409);
  assert.equal((await account()).balance, '99999');
  const ack = (base, id, access) => call('POST', base + '/notifications/' + id + '/read', 201, undefined, access);
  await ack(b, y.pending.id, owner.accessToken);
  await call('POST', b + '/notifications/' + first.id + '/read', 404, undefined, token);
  assert.equal((await other()).pending.id, first.id);
  await ack(b, first.id, owner.accessToken);
  assert.equal((await other()).pending, null);
  const interrupted = { ...input, requestId: randomUUID(), cents: '2' };
  const balanceBeforeInterrupted = BigInt((await account()).balance);
  const abort = new AbortController();
  const uncertain = fetch(origin + a + '/pix', { method: 'POST', signal: abort.signal,
    headers: { authorization: 'Bearer ' + token, 'content-type': 'application/json' },
    body: JSON.stringify(interrupted) });
  abort.abort();
  await Promise.allSettled([uncertain]);
  const recovered = await send(interrupted);
  assert.deepEqual(await send(interrupted), recovered);
  assert.equal((await account()).balance, String(balanceBeforeInterrupted - 2n));
  assert.equal(await db.bankTransfer.count({ where: { senderKey: x.pixKey, requestId: interrupted.requestId } }), 1);
  await ack(b, recovered.id, owner.accessToken);
  const left = await joinWorld(t, payer.id, token);
  const right = await joinWorld(t, character.id, owner.accessToken);
  for (const socket of [left.socket, right.socket]) socket.on('message', frame =>
    assert.doesNotMatch(frame.toString(), /balance|senderKey|recipientKey|pixKey|bank_transfers/i));
  await Promise.all(Array.from({ length: 4 }, () => send({ ...input, requestId: randomUUID() })));
  const onlineReceipt = await call('GET', b, 200, undefined, owner.accessToken);
  assert.ok(onlineReceipt.pending?.id);
  assert.equal(onlineReceipt.pending.senderKey, x.pixKey);
  const opposite = { ...input, requestId: randomUUID(), recipientKey: x.pixKey };
  await Promise.all([call('POST', b + '/pix', 201, opposite, owner.accessToken),
    send({ ...input, requestId: randomUUID() })]);
  const race = await Promise.all([1, 2].map(() => fetch(origin + a + '/pix', { method: 'POST',
    headers: { authorization: 'Bearer ' + token, 'content-type': 'application/json' },
    body: JSON.stringify({ ...input, requestId: randomUUID(), cents: '90000' }) })));
  assert.deepEqual(race.map(r => r.status).sort(), [201, 409]);
  assert.equal((await account()).balance, '9993');
  assert.equal(BigInt((await account()).balance) + BigInt((await other()).balance), 300000n);
  assert.equal((await db.character.findUnique({ where: { id: payer.id } })).money, 0);
  const recipientBalance = BigInt((await other()).balance);
  const senderBalance = BigInt((await account()).balance);
  const recipientTransfers = await db.bankTransfer.count({ where: { recipientKey: y.pixKey } });
  await db.bankAccount.update({ where: { pixKey: y.pixKey }, data: { balance: 9223372036854775807n } });
  try {
    await send({ ...input, requestId: randomUUID(), cents: '1' }, 409);
    assert.equal((await account()).balance, String(senderBalance));
    assert.equal((await other()).balance, '9223372036854775807');
    assert.equal(await db.bankTransfer.count({ where: { recipientKey: y.pixKey } }), recipientTransfers);
  } finally {
    await db.bankAccount.update({ where: { pixKey: y.pixKey }, data: { balance: recipientBalance } });
  }
  const failFunction = `test_pix_fail_${tag}`;
  const failTrigger = `test_pix_fail_trigger_${tag}`;
  const senderBeforeFailure = BigInt((await account()).balance);
  const recipientBeforeFailure = BigInt((await other()).balance);
  const countBeforeFailure = await db.bankTransfer.count({ where: { senderKey: x.pixKey } });
  await db.$executeRawUnsafe(`CREATE FUNCTION public.${failFunction}() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'injected isolated PIX failure'; END $$`);
  await db.$executeRawUnsafe(`CREATE TRIGGER ${failTrigger} BEFORE INSERT ON public.bank_transfers FOR EACH ROW EXECUTE FUNCTION public.${failFunction}()`);
  try {
    await call('POST', a + '/pix', 500, { ...input, requestId: randomUUID(), cents: '1' }, token);
  } finally {
    await db.$executeRawUnsafe(`DROP TRIGGER IF EXISTS ${failTrigger} ON public.bank_transfers`);
    await db.$executeRawUnsafe(`DROP FUNCTION IF EXISTS public.${failFunction}()`);
  }
  assert.equal(BigInt((await account()).balance), senderBeforeFailure);
  assert.equal(BigInt((await other()).balance), recipientBeforeFailure);
  assert.equal(await db.bankTransfer.count({ where: { senderKey: x.pixKey } }), countBeforeFailure);
  const page = await call('GET', a + '/history', 200, undefined, token);
  const tail = await call('GET', a + '/history?before=' + page.next, 200, undefined, token);
  const last = await call('GET', a + '/history?before=' + tail.next, 200, undefined, token);
  assert.equal(new Set([...page.items, ...tail.items, ...last.items].map(i => i.id)).size, 9);
  assert.ok(tail.next);
  assert.equal(last.next, null);
  assert.equal(last.items[0].id, first.id);
  await assert.rejects(db.bankAccount.update({ where: { pixKey: x.pixKey }, data: { balance: -1n } }));
});

test('server-authoritative XP, wallet ledger, and inventory with persisted PostgreSQL data', async () => {
  const id = character.id;
  const token = owner.accessToken;
  const progress = '/progression/' + id;
  const wallet = '/economy/' + id;
  const inventory = '/inventory/' + id;
  for (const route of [progress, progress + '/history', wallet, wallet + '/transactions', inventory]) {
    await call('GET', route, 404, undefined, outsider.accessToken);
  }
  assert.deepEqual(await call('GET', progress, 200, undefined, token), {
    level: 1, currentXp: 0, totalXp: 0, xpToNextLevel: 100,
  });
  await app.get(Progression).award(profile.id, id, 'milestone_reached', operationId());
  assert.deepEqual(await call('GET', progress, 200, undefined, token), {
    level: 2, currentXp: 150, totalXp: 250, xpToNextLevel: 200,
  });
  assert.equal((await call('GET', progress + '/history', 200, undefined, token))[0].reason, 'milestone_reached');
  const economy = app.get(Economy);
  assert.deepEqual(await call('GET', wallet, 200, undefined, token), { money: 0 });
  await economy.post(profile.id, id, 'CREDIT', 500, 'Test credit', operationId());
  await economy.post(profile.id, id, 'DEBIT', 100, 'Test debit', operationId());
  const rejectedDebit = operationId();
  await assert.rejects(economy.post(profile.id, id, 'DEBIT', 401, 'Insufficient funds', rejectedDebit), { status: 409 });
  assert.equal((await app.get(Database).operation.findFirstOrThrow({ where: { intentId: rejectedDebit } })).status, 'REJECTED');
  assert.deepEqual(await call('GET', wallet, 200, undefined, token), { money: 400 });
  assert.deepEqual((await call('GET', wallet + '/transactions', 200, undefined, token)).map(row => row.transactionType).sort(), ['CREDIT', 'DEBIT']);
  const database = app.get(Database);
  const item = await database.item.create({ data: { code: 'test.jacket.' + tag, assetKey: 'test.jacket.' + tag,
    name: 'Jaqueta ' + tag, category: 'clothing', description: 'Test item', stackLimit: 10 } });
  try {
    await app.get(Inventory).acquire(profile.id, id, item.id, 1, operationId());
    await app.get(Inventory).acquire(profile.id, id, item.id, 2, operationId());
    assert.equal((await call('GET', inventory, 200, undefined, token))[0].quantity, 3);
    await database.$disconnect();
    const row = await database.character.findUniqueOrThrow({ where: { id } });
    assert.equal(row.money, 400);
    assert.equal(row.totalXp, 250);
  } finally {
    await database.inventory.deleteMany({ where: { itemId: item.id } });
    await database.item.delete({ where: { id: item.id } });
  }
});

test('wallet retries reuse the original credit and debit without adding ledger entries', async () => {
  const economy = app.get(Economy);
  const args = [profile.id, character.id];
  const before = (await economy.balance(...args)).money;
  const creditId = operationId();
  const debitId = operationId();
  const credit = () => economy.post(...args, 'CREDIT', 20, 'Repeated credit', creditId);
  const debit = () => economy.post(...args, 'DEBIT', 7, 'Repeated debit', debitId);
  const [credited, creditReplay] = await Promise.all([credit(), credit()]);
  assert.deepEqual(creditReplay, credited);
  assert.ok(creditReplay.transaction.createdAt instanceof Date);
  await assert.rejects(economy.post(...args, 'CREDIT', 21, 'Repeated credit', creditId), { status: 409 });
  const [debited, debitReplay] = await Promise.all([debit(), debit()]);
  assert.deepEqual(debitReplay, debited);
  assert.deepEqual(await credit(), credited);
  assert.equal((await economy.balance(...args)).money, before + 13);
  const transactions = await economy.transactions(...args);
  assert.equal(transactions.filter(row => row.description === 'Repeated credit').length, 1);
  assert.equal(transactions.filter(row => row.description === 'Repeated debit').length, 1);
});

test('personal storage atomically deposits and withdraws item quantities, enforces access/capacity, and is idempotent', async t => {
  const db=app.get(Database),storageService=app.get(PersonalStorage),world=app.get(World);
  const originalPosition=world.positionForStorage;
  world.positionForStorage=()=>({x:0,y:0,z:0});
  const outsiderUser=await db.user.findUniqueOrThrow({where:{email:email('outsider')}});
  const suffix=randomUUID().slice(0,8),user=await db.user.create({data:{email:email('storage_'+suffix),username:'storage_'+suffix,passwordHash:'test'}});
  const characterRow=await db.character.create({data:{userId:user.id,name:'Storage QA',slot:1}});
  await db.user.update({where:{id:user.id},data:{selectedCharacterId:characterRow.id}});
  const point=await db.storagePoint.create({data:{code:'test.storage.'+suffix,name:'Storage test',type:'PERSONAL',x:0,z:0,interactionRadius:4,capacitySlots:1,capacityWeightGrams:1000}});
  const item=await db.item.create({data:{code:'test.storage.item.'+suffix,name:'Storage item',category:'material',description:'QA',stackLimit:10,unitWeightGrams:250,storable:true}});
  const protectedItem=await db.item.create({data:{code:'test.storage.protected.'+suffix,name:'Protected QA item',category:'document',description:'Not storable',stackLimit:1,storable:false}});
  await db.inventory.create({data:{characterId:characterRow.id,itemId:item.id,quantity:5}});
  await db.inventory.create({data:{characterId:characterRow.id,itemId:protectedItem.id,quantity:1}});
  await call('GET','/characters/'+characterRow.id+'/storage/nearby',401);
  t.after(async()=>{
    await db.storageOperation.deleteMany({where:{container:{pointId:point.id}}});
    await db.storagePermission.deleteMany({where:{container:{pointId:point.id}}});
    await db.storageItem.deleteMany({where:{container:{pointId:point.id}}});
    await db.storageContainer.deleteMany({where:{pointId:point.id}});
    await db.storagePoint.delete({where:{id:point.id}});
    await db.inventory.deleteMany({where:{characterId:characterRow.id}});
    await db.bankAccount.updateMany({where:{characterId:characterRow.id},data:{balance:0n}});
    await db.character.delete({where:{id:characterRow.id}});await db.user.delete({where:{id:user.id}});await db.item.deleteMany({where:{id:{in:[item.id,protectedItem.id]}}});
    world.positionForStorage=originalPosition;
  });
  const id=()=>randomUUID();
  const first=await storageService.move(user.id,characterRow.id,point.code,'DEPOSIT',{operationId:id(),itemCode:item.code,quantity:2});
  const depositId=first.operationId;
  assert.equal(first.inventoryQuantity,3);assert.equal(first.storageQuantity,2);assert.equal(first.usedWeightGrams,500);
  const replay=await storageService.move(user.id,characterRow.id,point.code,'DEPOSIT',{operationId:depositId,itemCode:item.code,quantity:2});
  assert.deepEqual(replay,first);
  await assert.rejects(storageService.move(user.id,characterRow.id,point.code,'DEPOSIT',{operationId:depositId,itemCode:item.code,quantity:1}),{status:409});
  await assert.rejects(storageService.move(outsiderUser.id,characterRow.id,point.code,'DEPOSIT',{operationId:id(),itemCode:item.code,quantity:1}),{status:404});
  await assert.rejects(storageService.move(user.id,characterRow.id,point.code,'DEPOSIT',{operationId:id(),itemCode:protectedItem.code,quantity:1}),{status:409});
  const taken=await storageService.move(user.id,characterRow.id,point.code,'WITHDRAW',{operationId:id(),itemCode:item.code,quantity:1});
  assert.equal(taken.inventoryQuantity,4);assert.equal(taken.storageQuantity,1);
  await storageService.move(user.id,characterRow.id,point.code,'DEPOSIT',{operationId:id(),itemCode:item.code,quantity:3});
  await assert.rejects(storageService.move(user.id,characterRow.id,point.code,'DEPOSIT',{operationId:id(),itemCode:item.code,quantity:1}),{status:409});
  world.positionForStorage=()=>({x:100,y:0,z:0});
  await assert.rejects(storageService.open(user.id,characterRow.id,point.code),{status:409});
  world.positionForStorage=()=>({x:0,y:0,z:0});
  const attempts=await Promise.allSettled([
    storageService.move(user.id,characterRow.id,point.code,'WITHDRAW',{operationId:id(),itemCode:item.code,quantity:3}),
    storageService.move(user.id,characterRow.id,point.code,'WITHDRAW',{operationId:id(),itemCode:item.code,quantity:3}),
  ]);
  assert.equal(attempts.filter(row=>row.status==='fulfilled').length,1);
  const final=await storageService.open(user.id,characterRow.id,point.code);
  assert.equal(final.inventory.find(row=>row.code===item.code).quantity+final.items.find(row=>row.code===item.code).quantity,5);
  const history=await storageService.history(user.id,characterRow.id,point.code);
  assert.equal(history.items.length,4);
});

test('player trade requires bilateral versioned confirmation and atomically transfers wallet and inventory', async t => {
  const db=app.get(Database), world=app.get(World);
  const remote=await call('POST','/characters',201,{requestId:randomUUID(),name:'TradePeer',appearance},outsider.accessToken);
  await call('POST','/characters/'+character.id+'/select',200,undefined,owner.accessToken);
  await call('POST','/characters/'+remote.id+'/select',200,undefined,outsider.accessToken);
  const item=await db.item.create({data:{code:'test.trade.'+tag,assetKey:'test.trade.'+tag,name:'Trade test '+tag,
    category:'material',description:'Isolated trade fixture',stackLimit:10,tradable:true,transferable:true}});
  const ownerBefore=await db.character.findUniqueOrThrow({where:{id:character.id},select:{money:true}});
  const peerBefore=await db.character.findUniqueOrThrow({where:{id:remote.id},select:{money:true}});
  t.mock.method(world,'tradeNear',()=>true);
  try{
    await app.get(Inventory).acquire(profile.id,character.id,item.id,2,operationId());
    await db.character.update({where:{id:character.id},data:{money:100}});
    await db.character.update({where:{id:remote.id},data:{money:100}});
    const created=await call('POST','/characters/'+character.id+'/trades',201,{requestId:randomUUID(),targetCharacterId:remote.id},owner.accessToken);
    assert.equal(created.state,'REQUESTED');
    const opened=await call('POST','/trades/'+created.id+'/respond',201,{characterId:remote.id,accept:true,version:created.version},outsider.accessToken);
    assert.equal(opened.state,'OPEN');
    const offered=await call('POST','/characters/'+character.id+'/trades/'+created.id+'/offer',201,
      {version:opened.version,money:10,items:[{itemCode:item.code,quantity:2}]},owner.accessToken);
    const version=offered.version;
    const preliminary=await call('POST','/characters/'+character.id+'/trades/'+created.id+'/confirm',201,
      {version},owner.accessToken);
    assert.equal(preliminary.initiator.confirmed,true);
    const counter=await call('POST','/characters/'+remote.id+'/trades/'+created.id+'/offer',201,
      {version,money:15,items:[]},outsider.accessToken);
    assert.equal(counter.initiator.confirmed,false);
    assert.equal(counter.target.confirmed,false);
    await call('POST','/characters/'+character.id+'/trades/'+created.id+'/confirm',201,{version:counter.version},owner.accessToken);
    const complete=await call('POST','/characters/'+remote.id+'/trades/'+created.id+'/confirm',201,{version:counter.version},outsider.accessToken);
    assert.equal(complete.state,'COMPLETED');
    assert.equal((await db.character.findUniqueOrThrow({where:{id:character.id}})).money,105);
    assert.equal((await db.character.findUniqueOrThrow({where:{id:remote.id}})).money,95);
    assert.equal(await db.inventory.findUnique({where:{characterId_itemId:{characterId:character.id,itemId:item.id}}}),null);
    assert.equal((await db.inventory.findUniqueOrThrow({where:{characterId_itemId:{characterId:remote.id,itemId:item.id}}})).quantity,2);
    assert.equal(await db.playerTradeEvent.count({where:{tradeId:created.id,event:'COMPLETED'}}),1);
  }finally{
    await db.playerTrade.deleteMany({where:{OR:[{initiatorCharacterId:character.id},{targetCharacterId:character.id},{initiatorCharacterId:remote.id},{targetCharacterId:remote.id}]}});
    await db.inventory.deleteMany({where:{itemId:item.id}});
    await db.item.delete({where:{id:item.id}});
    await db.character.update({where:{id:character.id},data:{money:ownerBefore.money}});
    await db.character.update({where:{id:remote.id},data:{money:peerBefore.money}});
    await db.character.delete({where:{id:remote.id}});
    await call('POST','/characters/'+character.id+'/select',200,undefined,owner.accessToken);
  }
});

test('item grants ignore repeated operation IDs but apply a new grant', async () => {
  const db = app.get(Database);
  const inventory = app.get(Inventory);
  const item = await db.item.create({ data: { code: 'test.retry.' + tag, assetKey: 'test.retry.' + tag,
    name: 'Retry item ' + tag, category: 'clothing', description: 'Test item', stackLimit: 10 } });
  const args = [profile.id, character.id, item.id];
  const key = operationId();
  try {
    const grant = () => inventory.acquire(...args, 2, key);
    const [created, replay] = await Promise.all([grant(), grant()]);
    assert.deepEqual(replay, created);
    assert.ok(replay.updatedAt instanceof Date);
    await assert.rejects(inventory.acquire(...args, 3, key), { status: 409 });
    assert.equal((await inventory.acquire(...args, 2, operationId())).quantity, 4);
    assert.deepEqual(await grant(), created);
    const records = (await inventory.list(profile.id, character.id)).filter(row => row.itemId === item.id);
    assert.deepEqual(records.map(row => row.quantity), [4]);
  } finally {
    await db.inventory.deleteMany({ where: { itemId: item.id } });
    await db.item.delete({ where: { id: item.id } });
  }
});

test('XP grants suppress repeated events and reject reuse in another feature', async () => {
  const progression = app.get(Progression);
  const args = [profile.id, character.id];
  const before = (await progression.get(...args)).totalXp;
  const key = operationId();
  const grant = () => progression.award(...args, 'mission_completed', key);
  const [granted, replay] = await Promise.all([grant(), grant()]);
  assert.deepEqual(replay, granted);
  await assert.rejects(progression.award(...args, 'milestone_reached', key), { status: 409 });
  await assert.rejects(app.get(Economy).post(...args, 'CREDIT', 20, 'Cross-feature key', key), { status: 409 });
  await progression.award(...args, 'mission_completed', operationId());
  assert.deepEqual(await grant(), granted);
  assert.equal((await progression.get(...args)).totalXp, before + 200);
  const entries = await progression.history(...args);
  assert.equal(entries.filter(row => row.reason === 'mission_completed').length, 2);
});

test('conflicting simultaneous credits commit exactly one payload', async () => {
  const economy = app.get(Economy);
  const args = [profile.id, character.id];
  const before = (await economy.balance(...args)).money;
  const key = operationId();
  const results = await Promise.allSettled([
    economy.post(...args, 'CREDIT', 3, 'Competing credit', key),
    economy.post(...args, 'CREDIT', 8, 'Competing credit', key),
  ]);
  const fulfilled = results.filter(result => result.status === 'fulfilled');
  const rejected = results.filter(result => result.status === 'rejected');
  assert.equal(fulfilled.length, 1);
  assert.equal(rejected.length, 1);
  assert.equal(rejected[0].reason.getStatus(), 409);
  assert.equal((await economy.balance(...args)).money, before + fulfilled[0].value.transaction.amount);
  assert.equal((await economy.transactions(...args)).filter(row => row.description === 'Competing credit').length, 1);
});

const command = (kind, payload, target = character.id, account = profile.id) => ({
  kind, payload, accountId: account, characterId: target, source: 'test', intentId: operationId(),
});
const storedBody = operation => JSON.parse(operation.result.body);

test('purchase rejection rolls back the debit and preserves its original rejection', async () => {
  const operations = app.get(Operations);
  const economy = app.get(Economy);
  const before = await economy.balance(profile.id, character.id);
  const history = await economy.transactions(profile.id, character.id);
  const input = command('PURCHASE', { itemId: randomUUID(), quantity: 1, amount: 10, description: 'Rolled back purchase' });
  const operation = await operations.register(input);
  const rejected = await operations.execute(profile.id, operation.id);
  assert.equal(rejected.status, 'REJECTED');
  assert.equal(rejected.rejectionCode, 'ITEM_NOT_FOUND');
  assert.deepEqual(await economy.balance(profile.id, character.id), before);
  assert.deepEqual(await economy.transactions(profile.id, character.id), history);
  assert.deepEqual(await operations.execute(profile.id, operation.id), rejected);
});

test('transient failure during composed reward rolls back XP, then retries after the backend restarts', async t => {
  const db = app.get(Database);
  const item = await db.item.create({ data: { code: 'test.restart.' + tag, assetKey: 'test.restart.' + tag,
    name: 'Restart reward', category: 'clothing', description: 'Test', stackLimit: 10 } });
  const input = command('REWARD', { itemId: item.id, quantity: 1, reason: 'mission_completed' });
  const operation = await app.get(Operations).register(input);
  const before = await app.get(Progression).get(profile.id, character.id);
  const history = await app.get(Progression).history(profile.id, character.id);
  const inventory = app.get(Inventory);
  const grant = inventory.acquireInTransaction;
  const failure = t.mock.method(inventory, 'acquireInTransaction', async function (...args) {
    await grant.apply(this, args);
    await args[0].$executeRawUnsafe("DO $$ BEGIN RAISE EXCEPTION USING ERRCODE = '08006', MESSAGE = 'Test connection failure'; END $$");
  });
  const pending = await app.get(Operations).execute(profile.id, operation.id);
  failure.mock.restore();
  assert.equal(pending.status, 'PENDING');
  assert.equal(pending.result, null);
  assert.equal(pending.failureCount, 1);
  assert.deepEqual(await app.get(Progression).get(profile.id, character.id), before);
  assert.deepEqual(await app.get(Progression).history(profile.id, character.id), history);
  assert.equal(await db.inventory.count({ where: { characterId: character.id, itemId: item.id } }), 0);
  await app.close();
  app = await createApp();
  await app.listen(0, '127.0.0.1');
  origin = await app.getUrl();
  const recovered = app.get(Operations);
  recovered.startRecovery();
  try {
    let result;
    for (let attempt = 0; attempt < 70; attempt++) {
      result = await recovered.get(profile.id, operation.id);
      if (result.status === 'COMPLETED') break;
      await new Promise(resolve => setTimeout(resolve, 50));
    }
    assert.equal(result.status, 'COMPLETED');
    assert.equal(storedBody(result).progression.totalXp, before.totalXp + 100);
    assert.equal(storedBody(result).inventory.quantity, 1);
    assert.equal((await recovered.register(input)).id, operation.id);
    assert.deepEqual(await recovered.execute(profile.id, operation.id), result);
  } finally {
    await recovered.onModuleDestroy();
    await app.get(Database).inventory.deleteMany({ where: { itemId: item.id } });
    await app.get(Database).item.delete({ where: { id: item.id } });
  }
});

test('same intention survives a lost reply after commit and concurrent workers skip only locked rows', async t => {
  if (pg) return t.skip('O servidor PostgreSQL nativo é necessário para múltiplas conexões reais.');
  const operations = app.get(Operations);
  const original = command('ECONOMY_CREDIT', { amount: 5, description: 'Lost reply' });
  const unrelated = command('ECONOMY_CREDIT', { amount: 7, description: 'Worker batch' });
  const [first, duplicate] = await Promise.all([operations.register(original), operations.register(original)]);
  assert.equal(first.id, duplicate.id);
  await operations.register(unrelated);
  const lock = new Client({ connectionString: process.env.DATABASE_URL });
  const other = await createApp();
  await other.init();
  try {
    await lock.connect();
    await lock.query('BEGIN');
    await lock.query('SELECT id FROM public.operations WHERE id = $1 FOR UPDATE', [first.id]);
    const worker = other.get(Operations);
    await Promise.all([operations.runPending(), worker.runPending()]);
    assert.equal((await worker.register(unrelated)).status, 'COMPLETED');
    assert.equal((await worker.execute(profile.id, first.id)).status, 'PENDING');
    await lock.query('ROLLBACK');
    const [committed, replay] = await Promise.all([
      operations.execute(profile.id, first.id), worker.execute(profile.id, first.id),
    ]);
    assert.equal(committed.status, 'COMPLETED');
    assert.equal(replay.result.body, committed.result.body);
    assert.equal((await worker.register(original)).result.body, committed.result.body);
    assert.equal((await app.get(Economy).transactions(profile.id, character.id))
      .filter(row => row.description === 'Lost reply').length, 1);
  } finally {
    await lock.end();
    await other.close();
  }
});

test('register hashes and stores the same immutable snapshot before yielding', async () => {
  const operations = app.get(Operations);
  const payload = { description: 'Snapshot credit', amount: 4, details: { count: 1 } };
  const input = command('ECONOMY_CREDIT', payload);
  const original = { amount: 4, description: 'Snapshot credit', details: { count: 1 } };
  const registering = operations.register(input);
  payload.amount = 99;
  payload.details.count = 2;
  const record = await registering;
  const read = await operations.get(profile.id, record.id);
  assert.deepEqual(read.payload, original);
  const expected = JSON.stringify({
    accountId: input.accountId, characterId: input.characterId, intentId: input.intentId,
    kind: input.kind, payload: original, source: input.source, version: 1,
  });
  assert.equal(read.fingerprint, createHash('sha256').update(expected).digest('hex'));
  assert.equal((await operations.register({ ...input, payload: original })).id, record.id);
  await assert.rejects(operations.register(input), { status: 409 });
  assert.equal((await operations.execute(profile.id, record.id)).status, 'COMPLETED');
});

test('a lost commit acknowledgement reads the committed result instead of repeating writes', async t => {
  const operations = app.get(Operations);
  const economy = app.get(Economy);
  const input = command('ECONOMY_CREDIT', { amount: 6, description: 'Lost commit acknowledgment' });
  const registered = await operations.register(input);
  const atomic = Database.prototype.atomic;
  const failure = t.mock.method(Database.prototype, 'atomic', async function (...args) {
    await atomic.apply(this, args);
    throw new Error('Test: receipt was lost after commit');
  });
  const recovered = await operations.execute(profile.id, registered.id);
  failure.mock.restore();
  assert.equal(recovered.status, 'COMPLETED');
  assert.equal(recovered.failureCount, 0);
  assert.deepEqual(await operations.submit(input, value => value), storedBody(recovered));
  assert.equal((await economy.transactions(profile.id, character.id))
    .filter(row => row.description === input.payload.description).length, 1);
});

for (const state of ['40001', '40P01']) {
  test(`PostgreSQL SQLSTATE ${state} retries the whole transaction before the commit`, async t => {
    const operations = app.get(Operations);
    const economy = app.get(Economy);
    const before = (await economy.balance(profile.id, character.id)).money;
    const apply = economy.postInTransaction;
    const description = 'Retry SQLSTATE ' + state;
    let executions = 0;
    const fault = t.mock.method(economy, 'postInTransaction', async function (...args) {
      const result = await apply.apply(this, args);
      if (++executions === 1) {
        // These are fixed, allowlisted SQLSTATE literals from the loop above.
        await args[0].$executeRawUnsafe("DO $$ BEGIN RAISE EXCEPTION USING ERRCODE = '" + state + "', MESSAGE = 'Test transaction contention'; END $$");
      }
      return result;
    });
    const result = await economy.post(profile.id, character.id, 'CREDIT', 2, description, operationId());
    fault.mock.restore();
    assert.equal(executions, 2);
    assert.equal(result.money, before + 2);
    assert.equal((await economy.transactions(profile.id, character.id)).filter(row => row.description === description).length, 1);
  });
}

test('unexpected failures pause without rejecting, suppress reexecution and support controlled recovery', async t => {
  const db = app.get(Database);
  const operations = app.get(Operations);
  const economy = app.get(Economy);
  const before = await economy.balance(profile.id, character.id);
  const input = command('ECONOMY_CREDIT', { amount: 9, description: 'Paused for review' });
  const registered = await operations.register(input);
  const apply = economy.postInTransaction;
  const logs = [];
  const logger = t.mock.method(Logger.prototype, 'warn', entry => logs.push(entry));
  const failure = t.mock.method(economy, 'postInTransaction', async function (...args) {
    await apply.apply(this, args);
    throw new Error('Unexpected dependency error with sensitive details');
  });
  const paused = await operations.execute(profile.id, registered.id);
  assert.equal(paused.status, 'PENDING');
  assert.equal(paused.failureCount, 5);
  assert.equal(paused.result, null);
  assert.ok(logs.some(entry => entry.operationId === registered.id && entry.disposition === 'manual_review' &&
    entry.operationKind === 'ECONOMY_CREDIT' && entry.errorType === 'Error'));
  assert.doesNotMatch(JSON.stringify(logs), /sensitive details/);
  assert.deepEqual(await economy.balance(profile.id, character.id), before);
  await db.operation.update({ where: { id: registered.id }, data: { nextAttemptAt: new Date(0) } });
  await operations.runPending();
  await assert.rejects(operations.submit(input, value => value), { status: 503 });
  assert.equal(failure.mock.callCount(), 1);
  await assert.rejects(operations.resume(randomUUID(), registered.id), { status: 404 });
  failure.mock.restore();
  assert.equal((await operations.resume(profile.id, registered.id)).failureCount, 0);
  await operations.runPending();
  assert.equal((await operations.get(profile.id, registered.id)).status, 'COMPLETED');
  assert.equal((await economy.balance(profile.id, character.id)).money, before.money + 9);
  logger.mock.restore();
});

test('transient failures use progressive backoff and pause after a bounded budget', async t => {
  const db = app.get(Database);
  const operations = app.get(Operations);
  const economy = app.get(Economy);
  const input = command('ECONOMY_CREDIT', { amount: 1, description: 'Retry budget' });
  const registered = await operations.register(input);
  const fault = t.mock.method(economy, 'postInTransaction', async tx => {
    await tx.$executeRawUnsafe("DO $$ BEGIN RAISE EXCEPTION USING ERRCODE = '08006', MESSAGE = 'Test connection failure'; END $$");
  });
  for (let attempt = 1; attempt <= 5; attempt++) {
    const pending = await operations.execute(profile.id, registered.id);
    assert.equal(pending.failureCount, attempt);
    assert.equal(pending.status, 'PENDING');
    assert.equal(pending.nextAttemptAt - pending.updatedAt, 1000 * 2 ** (attempt - 1));
    await operations.execute(profile.id, registered.id);
    assert.equal(fault.mock.callCount(), attempt);
    await db.operation.update({ where: { id: registered.id }, data: { nextAttemptAt: new Date(0) } });
  }
  await operations.runPending();
  assert.equal(fault.mock.callCount(), 5);
  fault.mock.restore();
  await operations.resume(profile.id, registered.id);
  await operations.runPending();
  assert.equal((await operations.get(profile.id, registered.id)).status, 'COMPLETED');
});

test('service rejection contracts preserve HTTP status and do not reopen rejected intents', async () => {
  const db = app.get(Database);
  const operations = app.get(Operations);
  const economy = app.get(Economy);
  const inventory = app.get(Inventory);
  const args = [profile.id, character.id];
  const balance = (await economy.balance(...args)).money;
  const intentId = operationId();
  const debit = () => economy.post(...args, 'DEBIT', balance + 1, 'Rejected debit', intentId);
  await assert.rejects(debit(), error => error.getStatus() === 409 && error.code === 'BALANCE_OUT_OF_RANGE');
  await economy.post(...args, 'CREDIT', 2, 'Funds added after rejection', operationId());
  await assert.rejects(debit(), error => error.getStatus() === 409 && error.code === 'BALANCE_OUT_OF_RANGE');
  await assert.rejects(inventory.acquire(...args, randomUUID(), 1, operationId()),
    error => error.getStatus() === 404 && error.code === 'ITEM_NOT_FOUND');
  await assert.rejects(app.get(Progression).award(...args, 'invalid_reason', operationId()), RangeError);
  const secondAccount = await db.user.findUniqueOrThrow({ where: { email: email('outsider') } });
  const level = 6554;
  const totalXp = 2147483647;
  const maxed = await db.character.create({
    data: { userId: secondAccount.id, name: 'Maximum XP', slot: 1, level, totalXp,
      currentXp: totalXp - (level - 1) * level * 50 },
  });
  await assert.rejects(app.get(Progression).award(secondAccount.id, maxed.id, 'mission_completed', operationId()),
    error => error.getStatus() === 409 && error.code === 'XP_OUT_OF_RANGE');
  assert.equal((await economy.balance(...args)).money, balance + 2);
  await call('GET', '/economy/' + character.id, 200, undefined, owner.accessToken);
  await call('GET', '/inventory/' + character.id, 200, undefined, owner.accessToken);
  await call('GET', '/progression/' + character.id, 200, undefined, owner.accessToken);
});

test('successful purchase applies debit and item exactly once', async () => {
  const db = app.get(Database);
  const operations = app.get(Operations);
  const economy = app.get(Economy);
  const before = await economy.balance(profile.id, character.id);
  const item = await db.item.create({ data: { code: 'test.purchase.' + tag, assetKey: 'test.purchase.' + tag,
    name: 'Purchase', category: 'clothing', description: 'Test', stackLimit: 10 } });
  try {
    const input = command('PURCHASE', { itemId: item.id, quantity: 2, amount: 15, description: 'Verified purchase' });
    const original = await operations.submit(input, value => value);
    assert.deepEqual(await operations.submit(input, value => value), original);
    assert.equal(original.inventory.quantity, 2);
    assert.equal((await economy.balance(profile.id, character.id)).money, before.money - 15);
    assert.equal((await economy.transactions(profile.id, character.id)).filter(row => row.description === 'Verified purchase').length, 1);
  } finally {
    await db.inventory.deleteMany({ where: { itemId: item.id } });
    await db.item.delete({ where: { id: item.id } });
  }
});

test('store purchase and sale are authoritative, idempotent and serialized with stock, wallet and inventory', async () => {
  const db=app.get(Database), stores=app.get(StoresService), world=app.get(World);
  const originalPosition=world.positionForStore;
  world.positionForStore=()=>({x:0,y:0,z:0});
  const code='test.store.'+tag;
  const storeUser=await db.user.create({data:{email:email('store'),username:'store_'+tag,passwordHash:'test'}});
  const storeCharacter=await db.character.create({data:{userId:storeUser.id,name:'Store QA',slot:1}});
  await db.user.update({where:{id:storeUser.id},data:{selectedCharacterId:storeCharacter.id}});
  const item=await db.item.create({data:{code:'test.store.item.'+tag,assetKey:'test.store.item.'+tag,name:'QA store item',
    category:'material',description:'Test',stackLimit:10,tradable:true}});
  const store=await db.store.create({data:{code,name:'Test store',category:'convenience',x:0,z:0,interactionRadius:3,
    products:{create:{itemId:item.id,buyPriceReais:10,sellPriceReais:5,stock:1,maxBuyQuantity:10,maxSellQuantity:10}}},include:{products:true}});
  const product=store.products[0];
  try {
    await app.get(Economy).post(storeUser.id,storeCharacter.id,'CREDIT',100,'QA store test funds',operationId());
    const before=(await app.get(Economy).balance(storeUser.id,storeCharacter.id)).money;
    const nearby=await stores.nearby(storeUser.id,storeCharacter.id);
    assert.equal(nearby.some(row=>row.code===code),true);
    assert.equal((await stores.catalog(storeUser.id,storeCharacter.id,code)).balance,before);
    const purchase=(requestId)=>stores.trade(storeUser.id,storeCharacter.id,'BUY',{requestId,itemCode:item.code,quantity:1,storeCode:code});
    const ids=[operationId(),operationId()];
    const outcomes=await Promise.allSettled(ids.map(purchase));
    assert.equal(outcomes.filter(x=>x.status==='fulfilled').length,1);
    assert.equal(outcomes.filter(x=>x.status==='rejected').length,1);
    const completed=outcomes.find(x=>x.status==='fulfilled').value;
    assert.equal(completed.direction,'BUY'); assert.equal(completed.totalReais,10);
    assert.equal(await db.storeProduct.findUniqueOrThrow({where:{id:product.id}}).then(x=>x.stock),0);
    assert.equal((await db.inventory.findUniqueOrThrow({where:{characterId_itemId:{characterId:storeCharacter.id,itemId:item.id}}})).quantity,1);
    assert.equal((await app.get(Economy).balance(storeUser.id,storeCharacter.id)).money,before-10);
    assert.deepEqual(await purchase(completed.requestId??ids[outcomes.findIndex(x=>x.status==='fulfilled')]),completed);
    const sellIds=[operationId(),operationId()];
    const sell=id=>stores.trade(storeUser.id,storeCharacter.id,'SELL',{requestId:id,itemCode:item.code,quantity:1,storeCode:code});
    const sales=await Promise.allSettled(sellIds.map(sell));
    assert.equal(sales.filter(x=>x.status==='fulfilled').length,1);
    assert.equal(sales.filter(x=>x.status==='rejected').length,1);
    assert.equal((await app.get(Economy).balance(storeUser.id,storeCharacter.id)).money,before-5);
    assert.equal(await db.inventory.count({where:{characterId:storeCharacter.id,itemId:item.id}}),0);
    assert.equal(await db.storeProduct.findUniqueOrThrow({where:{id:product.id}}).then(x=>x.stock),1);
    assert.equal(await db.storeOperation.count({where:{characterId:storeCharacter.id,storeId:store.id}}),2);
    await assert.rejects(stores.catalog(storeUser.id,randomUUID(),code),{status:404});
  } finally {
    world.positionForStore=originalPosition;
    await db.storeOperation.deleteMany({where:{storeId:store.id}});
    await db.store.delete({where:{id:store.id}});
    await db.bankAccount.updateMany({where:{characterId:storeCharacter.id},data:{balance:0n}});
    await db.user.delete({where:{id:storeUser.id}});
    await db.item.delete({where:{id:item.id}});
  }
});

test('deleting a character or account preserves operation history and rejects pending targets', async () => {
  const db = app.get(Database);
  const operations = app.get(Operations);
  const account = await db.user.create({ data: { email: email('removal'), username: 'remove_' + tag, passwordHash: 'test' } });
  const first = await db.character.create({ data: { userId: account.id, name: 'First Target', slot: 1 } });
  const second = await db.character.create({ data: { userId: account.id, name: 'Second Target', slot: 2 } });
  try {
    const params = { amount: 1, description: 'Deletion test' };
    const completed = await operations.register(command('ECONOMY_CREDIT', params, first.id, account.id));
    await operations.execute(account.id, completed.id);
    const characterPending = await operations.register(command('ECONOMY_CREDIT', params, first.id, account.id));
    await db.bankAccount.updateMany({ where: { characterId: { in: [first.id, second.id] } }, data: { balance: 0n } });
    await db.character.delete({ where: { id: first.id } });
    assert.equal((await operations.execute(account.id, characterPending.id)).rejectionCode, 'TARGET_NOT_FOUND');
    const accountPending = await operations.register(command('ECONOMY_CREDIT', params, second.id, account.id));
    await db.user.delete({ where: { id: account.id } });
    assert.equal((await operations.execute(account.id, accountPending.id)).rejectionCode, 'TARGET_NOT_FOUND');
    assert.equal((await operations.get(account.id, completed.id)).status, 'COMPLETED');
    await assert.rejects(db.operation.update({ where: { id: completed.id }, data: { status: 'PENDING' } }));
    await assert.rejects(db.operation.delete({ where: { id: completed.id } }));
    await assert.rejects(operations.get(profile.id, completed.id), { status: 404 });
  } finally {
    await db.user.deleteMany({ where: { id: account.id } });
  }
});

test('database rejects missing results, identity updates, terminal inserts and history truncation', async () => {
  const db = app.get(Database);
  const operations = app.get(Operations);
  const input = command('ECONOMY_CREDIT', { amount: 1, description: 'Constraint checks' });
  const pending = await operations.register(input);
  await assert.rejects(db.operation.update({
    where: { id: pending.id }, data: { status: 'COMPLETED', nextAttemptAt: null, finishedAt: new Date() },
  }));
  await assert.rejects(db.operation.update({ where: { id: pending.id }, data: { fingerprint: '0'.repeat(64) } }));
  await assert.rejects(db.operation.create({
    data: { ...input, fingerprint: '0'.repeat(64), intentId: randomUUID(), status: 'REJECTED',
      nextAttemptAt: null, finishedAt: new Date(), rejectionCode: 'TEST',
      result: { formatVersion: 1, status: 409, headers: {}, body: '{}' } },
  }));
  const unexpectedTruncate = new Error('TRUNCATE was not blocked by the trigger');
  await assert.rejects(db.$transaction(async tx => {
    await tx.$executeRawUnsafe('TRUNCATE TABLE public.operations');
    throw unexpectedTruncate;
  }), error => error !== unexpectedTruncate);
  assert.equal((await operations.execute(profile.id, pending.id)).status, 'COMPLETED');
});

test('password recovery uses one-time tokens and revokes existing sessions', async () => {
  const service = app.get(PasswordRecovery);
  let resetToken;
  const delivery = { async send(recipient, token) {
    assert.equal(recipient, email('owner'));
    resetToken = token;
  } };
  await service.request('missing@example.test', delivery);
  assert.equal(resetToken, undefined);
  await service.request(email('owner'), delivery);
  assert.ok(resetToken);
  const replacement = 'new test-only password 456';
  await service.complete(resetToken, replacement);
  await assert.rejects(service.complete(resetToken, replacement), { status: 401 });
  await call('GET', '/auth/me', 401, undefined, owner.accessToken);
  await call('POST', '/auth/login', 401, { email: email('owner'), password });
  await call('POST', '/auth/login', 200, { email: email('owner'), password: replacement });
});
