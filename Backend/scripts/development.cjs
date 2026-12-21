// Windows Unity development only. Production uses dist/main.js directly.
const { execFileSync } = require('node:child_process');
const { randomBytes } = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const { Client } = require('pg');

const root = path.resolve(__dirname, '..');
const local = path.join(root, '.local');
const data = path.join(local, 'pg17');
const secrets = path.join(local, 'dev.json');
const tools = path.join(local, 'tools');
const bin = path.join(tools, 'node_modules/@embedded-postgres/windows-x64/native/bin');
const host = '127.0.0.1', port = 55433, database = 'artigo33_dev';
const random = () => randomBytes(32).toString('hex');
const run = (exe, args) => execFileSync(exe, args, { cwd: root, stdio: 'inherit', windowsHide: true });
const pg = (name, ...args) => run(path.join(bin, name + '.exe'), ['-D', data, ...args]);
const npmCli = process.env.npm_execpath || path.join(path.dirname(process.execPath), 'node_modules', 'npm', 'bin', 'npm-cli.js');
const npm = (...args) => run(process.execPath, [npmCli, ...args]);

async function start() {
  if (process.platform !== 'win32' || process.arch !== 'x64') throw Error('Este ambiente local requer Windows x64.');
  fs.mkdirSync(local, { recursive: true });
  if (!fs.existsSync(secrets)) {
    if (fs.existsSync(data)) throw Error('Restaure .local/dev.json para reutilizar o banco existente.');
    fs.writeFileSync(secrets, JSON.stringify({ password: random(), jwt: random(), refresh: random() }),
      { flag: 'wx', mode: 0o600 });
  }
  const { password, jwt, refresh } = JSON.parse(fs.readFileSync(secrets, 'utf8'));
  if (![password, jwt, refresh].every(v => /^[a-f0-9]{64}$/.test(v))) throw Error('Configuração local inválida.');
  const url = `postgresql://postgres:${password}@${host}:${port}/${database}?sslmode=disable`;
  Object.assign(process.env, {
    NODE_ENV: 'development', PORT: '3000', TRUST_PROXY_HOPS: '0',
    DATABASE_URL: url, DIRECT_URL: url, JWT_SECRET: jwt, JWT_REFRESH_SECRET: refresh,
    DOTENV_CONFIG_PATH: path.join(local, 'unused.env'),
  });
  if (!fs.existsSync(path.join(bin, 'pg_ctl.exe'))) {
    npm('install', '--prefix', tools, '--ignore-scripts', '--no-audit', '--no-fund',
      '--save-exact', '@embedded-postgres/windows-x64@17.12.0-beta.19');
  }
  if (!fs.existsSync(path.join(data, 'PG_VERSION'))) {
    const file = path.join(local, 'init.pw');
    fs.writeFileSync(file, password, { mode: 0o600 });
    try {
      pg('initdb', '-U', 'postgres', '-A', 'scram-sha-256', '--pwfile=' + file, '--locale=C', '--encoding=UTF8');
    } finally { fs.unlinkSync(file); }
  }
  if (!fs.existsSync(path.join(data, 'postmaster.pid'))) {
    pg('pg_ctl', '-l', path.join(local, 'postgres.log'), '-o', `-h ${host} -p ${port}`, '-w', 'start');
  }
  const admin = new Client({ host, port, user: 'postgres', password, database: 'postgres',
    ssl: false, connectionTimeoutMillis: 5000 });
  await admin.connect();
  try {
    const { rows } = await admin.query('SHOW data_directory');
    if (fs.realpathSync(rows[0].data_directory) !== fs.realpathSync(data))
      throw Error('Instância PostgreSQL inesperada. Migração bloqueada.');
    if (!(await admin.query('SELECT 1 FROM pg_database WHERE datname=$1', [database])).rowCount)
      await admin.query('CREATE DATABASE artigo33_dev');
  } finally { await admin.end(); }
  console.log(`PostgreSQL local verificado: ${host}:${port}/${database}`);
  npm('run', 'build');
  npm('run', 'migrate:deploy');
  require('reflect-metadata');
  const app = await require('../dist/app').createApp();
  try { await app.listen(3000, host); }
  catch (error) { await app.close(); throw error; }
  console.log('Unity Play Mode: http://127.0.0.1:3000');
}

start().catch(error => {
  console.error('Inicialização local interrompida.', error.code || error.message.replace(/postgresql:\/\/\S+/gi, '[oculto]'));
  process.exitCode = 1;
});
