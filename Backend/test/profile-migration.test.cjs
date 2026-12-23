const { test } = require('node:test');
const assert = require('node:assert/strict');
const { PGlite } = require('@electric-sql/pglite');
const fs = require('node:fs');
const path = require('node:path');

test('urban profile upgrades a populated stage 7 database without changing old data', async t => {
  const db = await PGlite.create();
  t.after(() => db.close());
  const root = path.join(__dirname, '../prisma/migrations');
  const upgrade = '20261220000900_urban_profile';
  const apply = name => db.exec(fs.readFileSync(path.join(root, name, 'migration.sql'), 'utf8'));
  for (const name of fs.readdirSync(root).filter(n => /^\d/.test(n) && n < upgrade).sort()) await apply(name);
  await db.exec(`
    INSERT INTO users(email,username,password_hash,updated_at)
      VALUES ('old@example.test','old_user','unused',now());
    INSERT INTO characters(user_id,slot,name,level,current_xp,total_xp,money,reputation,hp,updated_at)
      SELECT id,1,'Ana',2,43,143,527,15,68,now() FROM users;
    UPDATE bank_accounts SET balance=12345;`);
  const snapshot = async () => (await db.query(`SELECT to_jsonb(c) AS avatar, to_jsonb(b) AS bank,
    to_jsonb(g) AS grant_record FROM characters c JOIN bank_accounts b ON b.character_id=c.id
    JOIN bank_opening_grants g ON g.character_id=c.id`)).rows[0];
  const before = await snapshot();
  await apply(upgrade);
  const after = await snapshot();
  assert.deepEqual(after.bank, before.bank);
  assert.deepEqual(after.grant_record, before.grant_record);
  for (const key in before.avatar) assert.deepEqual(after.avatar[key], before.avatar[key]);
  assert.equal(after.avatar.career,'UNEMPLOYED');
  assert.equal(after.avatar.cityMs,0);
  assert.equal(after.avatar.assetCents,0);
  assert.equal(after.avatar.energy,100);

  const training = '20261223000100_character_training';
  await apply(training);
  const migrated = await snapshot();
  for (const key in after.avatar) assert.deepEqual(migrated.avatar[key], after.avatar[key]);
  assert.deepEqual(migrated.bank, after.bank);
  assert.deepEqual(migrated.grant_record, after.grant_record);
  assert.equal(migrated.avatar.trainingId, null);
  assert.equal(migrated.avatar.careerRank, 0);
  await assert.rejects(db.exec(`UPDATE characters SET career='POLICE', "careerJoinedAt"=now()`),
    /Invalid career change/);
  await assert.rejects(db.exec('UPDATE characters SET "factionSlot"=3'));
});
