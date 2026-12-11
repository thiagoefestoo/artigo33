const { test } = require('node:test');
const assert = require('node:assert/strict');
const { neonUrls } = require('../dist/neon-config');

const host = 'ep-fixture.us-east-2.aws.neon.tech';
const pooledHost = 'ep-fixture-pooler.us-east-2.aws.neon.tech';
const fixture = (endpoint, database = 'game', options = 'sslmode=require') =>
  `postgresql://fixture-user:fixture-secret@${endpoint}/${database}?${options}`;
const config = {
  DIRECT_URL: fixture(host),
  DATABASE_URL: fixture(pooledHost),
  NEON_EXPECTED_HOST: host,
};

test('reports missing configuration by name', () => {
  assert.throws(() => neonUrls({}), /DATABASE_URL, DIRECT_URL, NEON_EXPECTED_HOST/);
});

test('accepts matching Neon connections without making a network request', () => {
  assert.deepEqual(neonUrls(config), { direct: config.DIRECT_URL, pooled: config.DATABASE_URL });
});

test('rejects invalid or mismatched targets without exposing connection strings', () => {
  for (const override of [
    { DATABASE_URL: fixture(host), DIRECT_URL: fixture(pooledHost) },
    { DATABASE_URL: fixture(pooledHost, 'another') },
    { DIRECT_URL: fixture('localhost') },
    { DATABASE_URL: fixture(pooledHost, 'game', 'sslmode=disable') },
    { DATABASE_URL: fixture(pooledHost, 'game', 'sslmode=require&host=localhost') },
    { NEON_EXPECTED_HOST: 'ep-another.us-east-2.aws.neon.tech' },
  ]) {
    assert.throws(() => neonUrls({ ...config, ...override }), error => !error.message.includes('fixture-secret'));
  }
});
