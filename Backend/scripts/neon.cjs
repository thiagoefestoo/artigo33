require('dotenv/config');
const { createHash } = require('node:crypto');
const { execFile } = require('node:child_process');
const { readdir, readFile } = require('node:fs/promises');
const { join } = require('node:path');
const { promisify } = require('node:util');
const { Client } = require('pg');
const { neonUrls, NeonConfigurationError } = require('../dist/neon-config');
const { databaseDiagnostics } = require('../dist/database-diagnostics');

const root = join(__dirname, '..');
const migrations = join(root, 'prisma', 'migrations');
const tables = [
  'users', 'refresh_tokens', 'characters', 'inventory', 'items',
  'xp_history', 'transactions', 'password_reset_tokens', 'operations',
];

class CheckError extends Error {}

async function readNeon(connectionString, work, label = 'Neon') {
  const client = new Client({ connectionString, enableChannelBinding: true, connectionTimeoutMillis: 10000, query_timeout: 10000 });
  try {
    await client.connect();
    await client.query('BEGIN READ ONLY');
    const result = await work(client);
    await client.query('COMMIT');
    return result;
  } catch (error) {
    if (error instanceof CheckError) throw error;
    const { codes } = databaseDiagnostics(error);
    throw new CheckError(`Falha de conexão ou consulta no ${label}. Códigos: ${codes.join(', ') || 'indisponíveis'}.`);
  } finally {
    await client.end().catch(() => {});
  }
}

async function localMigrations() {
  const entries = await readdir(migrations, { withFileTypes: true });
  return Promise.all(entries.filter(entry => entry.isDirectory()).map(async entry => {
    const sql = await readFile(join(migrations, entry.name, 'migration.sql'), 'utf8');
    const normalized = sql.replace(/\r\n/g, '\n');
    const checksums = [normalized, normalized.replace(/\n/g, '\r\n')]
      .map(contents => createHash('sha256').update(contents).digest('hex'));
    return { name: entry.name, checksums };
  }));
}

async function inspect(requireComplete = false) {
  const urls = neonUrls();
  const expected = (await localMigrations()).sort((a, b) => a.name.localeCompare(b.name));
  if (!expected.length) throw new CheckError('O pacote não contém migrations Prisma.');
  const { names, history, directDatabase } = await readNeon(urls.direct, async client => {
    const database = await client.query('SELECT current_database() AS name');
    const result = await client.query("SELECT tablename FROM pg_tables WHERE schemaname = 'public'");
    const names = new Set(result.rows.map(row => row.tablename));
    const history = names.has('_prisma_migrations')
      ? (await client.query('SELECT migration_name, checksum, finished_at, rolled_back_at FROM public._prisma_migrations')).rows
      : [];
    return { names, history, directDatabase: database.rows[0].name };
  }, 'endpoint direto');

  const active = history.filter(row => !row.rolled_back_at);
  if (active.some(row => !row.finished_at)) throw new CheckError('Existe uma migration Prisma com execução incompleta.');
  const applied = new Map(active.map(row => [row.migration_name, row.checksum]));
  if (applied.size !== active.length || active.some(row =>
    !expected.some(migration => migration.name === row.migration_name && migration.checksums.includes(row.checksum)))) {
    throw new CheckError('O histórico do banco diverge das migrations versionadas.');
  }
  if (applied.size === 0 && [...names].some(name => name !== '_prisma_migrations')) {
    throw new CheckError('O schema public contém tabelas e ainda não tem histórico do ARTIGO33.');
  }
  const pending = expected.filter(migration => !applied.has(migration.name));
  if (expected.slice(0, applied.size).some(migration => !applied.has(migration.name))) {
    throw new CheckError('O histórico das migrations contém uma lacuna.');
  }
  if (requireComplete && (pending.length || tables.some(name => !names.has(name)))) {
    throw new CheckError('Ainda existem migrations pendentes ou tabelas do ARTIGO33 ausentes.');
  }

  const pooledDatabase = await readNeon(urls.pooled, async client => {
    if (requireComplete) {
      for (const table of tables) await client.query(`SELECT 1 FROM public."${table}" LIMIT 0`);
    }
    return (await client.query('SELECT current_database() AS name')).rows[0].name;
  }, 'endpoint pooled');
  if (directDatabase !== pooledDatabase) throw new CheckError('As conexões retornaram bancos diferentes.');
  console.log(`Neon direto e pooled acessíveis. Migrations aplicadas: ${applied.size}. Pendentes: ${pending.length}.`);
  if (pending.length) console.log(`Pendentes: ${pending.map(migration => migration.name).join(', ')}.`);
  if (requireComplete) console.log(`${tables.length} tabelas ARTIGO33 verificadas.`);
  return urls;
}

async function run() {
  const mode = process.argv[2];
  if (mode === 'check' || mode === 'verify') return inspect(mode === 'verify');
  if (mode === 'probe') return probe();
  if (mode !== 'deploy') throw new CheckError('Use check, deploy, verify ou probe.');
  const urls = await inspect();
  const migrateUrl = new URL(urls.direct);
  migrateUrl.searchParams.set('sslmode', 'require');
  migrateUrl.searchParams.set('sslaccept', 'strict');
  try {
    await promisify(execFile)(process.execPath, [require.resolve('prisma/build/index.js'), 'migrate', 'deploy'], {
      cwd: root, env: { ...process.env, DIRECT_URL: migrateUrl.href },
    });
  } catch {
    throw new CheckError('Prisma migrate deploy falhou. Confira a configuração e o histórico no Neon.');
  }
  await inspect(true);
}

async function probe() {
  neonUrls();
  require('reflect-metadata');
  const { Database } = require('../dist/database');
  const db = new Database();
  let step = 'SELECT 1';
  try {
    await db.$queryRaw`SELECT 1`;
    console.log('Prisma: conexão pooled confirmada.');
    step = 'acesso a public.users';
    await db.$queryRaw`SELECT 1 FROM public.users LIMIT 0`;
    console.log('Prisma: acesso a public.users confirmado.');
  } catch (error) {
    const { codes } = databaseDiagnostics(error);
    throw new CheckError(`Prisma: falha em ${step}. Códigos: ${codes.join(', ') || 'indisponíveis'}.`);
  } finally {
    await db.$disconnect();
  }
}

function report(error) {
  console.error(error instanceof CheckError || error instanceof NeonConfigurationError ? error.message : 'Falha na verificação da infraestrutura.');
  process.exitCode = 1;
}

if (require.main === module) void run().catch(report);
module.exports = { inspect, readNeon, CheckError, report };
