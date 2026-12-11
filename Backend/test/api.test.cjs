require('reflect-metadata');
const assert = require('node:assert/strict');
const { test, before, after } = require('node:test');
const { randomBytes, randomUUID } = require('node:crypto');
const { execFile } = require('node:child_process');
const { mkdtemp, rm } = require('node:fs/promises');
const { tmpdir } = require('node:os');
const { join } = require('node:path');
const { promisify } = require('node:util');
const { Logger } = require('@nestjs/common');
const { PGlite } = require('@electric-sql/pglite');
const { PGLiteSocketServer } = require('@electric-sql/pglite-socket');
const { createApp } = require('../dist/app');
const { Database } = require('../dist/database');
const { databaseDiagnostics } = require('../dist/database-diagnostics');
const { Economy } = require('../dist/economy');
const { Progression } = require('../dist/progression');
const { Inventory } = require('../dist/inventory');
const { PasswordRecovery } = require('../dist/passwords');

let app, storage, dbServer, pg, origin;
const password = 'test-only password 123';
const appearance = { body: 1, hair: 2, outfitColor: '#123456' };
const tag = randomUUID().slice(0, 8);
let owner, outsider, profile, character;
const email = name => `${name}_${tag}@example.test`;

before(async () => {
  if (process.env.ARTIGO33_E2E_DIRECT_URL) {
    process.env.DIRECT_URL = process.env.ARTIGO33_E2E_DIRECT_URL;
    process.env.DATABASE_URL = process.env.ARTIGO33_E2E_DATABASE_URL ?? process.env.DIRECT_URL;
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
  app = await createApp();
  await app.listen(0, '127.0.0.1');
  origin = await app.getUrl();
});

after(async () => {
  if (app) {
    await app.get(Database).user.deleteMany({ where: { email: { in: [email('owner'), email('outsider')] } } });
    await app.close();
  }
  if (dbServer) await dbServer.stop();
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
  const input = { name: 'João', appearance };
  await call('POST', '/characters', 400, { ...input, money: 999 }, token);
  character = await call('POST', '/characters', 201, input, token);
  await call('POST', '/characters', 201, { ...input, name: 'Cris' }, token);
  const third = await call('POST', '/characters', 201, { ...input, name: 'Luca' }, token);
  await call('POST', '/characters', 409, { ...input, name: 'Bruna' }, token);
  assert.equal((await call('GET', '/characters', 200, undefined, token)).length, 3);
  const route = '/characters/' + character.id;
  await call('GET', route, 404, undefined, outsider.accessToken);
  await call('PATCH', route, 404, { appearance }, outsider.accessToken);
  await call('DELETE', route, 404, undefined, outsider.accessToken);
  await call('POST', route + '/select', 404, undefined, outsider.accessToken);
  await call('PATCH', route, 400, { appearance, level: 3 }, token);
  const updated = await call('PATCH', route, 200, { appearance: { ...appearance, hair: 5 } }, token);
  assert.equal(updated.appearance.hair, 5);
  await call('POST', route + '/select', 200, undefined, token);
  assert.equal((await call('GET', '/auth/me', 200, undefined, token)).selectedCharacterId, character.id);
  await call('DELETE', '/characters/' + third.id, 204, undefined, token);
  await call('POST', '/characters', 201, { ...input, name: 'Bruna' }, token);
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
  await app.get(Progression).award(profile.id, id, 'milestone_reached');
  assert.deepEqual(await call('GET', progress, 200, undefined, token), {
    level: 2, currentXp: 150, totalXp: 250, xpToNextLevel: 200,
  });
  assert.equal((await call('GET', progress + '/history', 200, undefined, token))[0].reason, 'milestone_reached');
  const economy = app.get(Economy);
  assert.deepEqual(await call('GET', wallet, 200, undefined, token), { money: 0 });
  await economy.post(profile.id, id, 'CREDIT', 500, 'Test credit');
  await economy.post(profile.id, id, 'DEBIT', 100, 'Test debit');
  await assert.rejects(economy.post(profile.id, id, 'DEBIT', 401, 'Insufficient funds'), { status: 409 });
  assert.deepEqual(await call('GET', wallet, 200, undefined, token), { money: 400 });
  assert.deepEqual((await call('GET', wallet + '/transactions', 200, undefined, token)).map(row => row.transactionType).sort(), ['CREDIT', 'DEBIT']);
  const database = app.get(Database);
  const item = await database.item.create({ data: { name: 'Jaqueta ' + tag, category: 'clothing', description: 'Test item' } });
  try {
    await app.get(Inventory).acquire(profile.id, id, item.id, 1);
    await app.get(Inventory).acquire(profile.id, id, item.id, 2);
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
