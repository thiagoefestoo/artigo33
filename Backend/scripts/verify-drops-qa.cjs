require('dotenv').config({ path: require('node:path').join(__dirname, '..', '.env.qa'), override: true });
const { PrismaClient } = require('@prisma/client');
const { PrismaPg } = require('@prisma/adapter-pg');
const qaHost = 'ep-flat-mouse-awvohp97.c-12.us-east-1.aws.neon.tech';
const characterId = '4e2caa22-f993-4c2b-946d-3c2aee0bbee5';
const direct = new URL(process.env.DIRECT_URL || '');
if (direct.hostname !== qaHost || process.env.NEON_EXPECTED_HOST !== qaHost || direct.pathname !== '/neondb')
  throw new Error('Refusing verification: destination is not the confirmed Neon QA branch.');
const db = new PrismaClient({ adapter: new PrismaPg({ connectionString: process.env.DATABASE_URL, enableChannelBinding: true }) });
async function main() {
  const definitions = await db.item.findMany({ where: { code: { startsWith: 'qa.drops.' } }, select: { id: true, code: true, name: true } });
  const inventory = await db.inventory.findMany({ where: { characterId, item: { code: { startsWith: 'qa.drops.' } } }, include: { item: { select: { code: true } } }, orderBy: { item: { code: 'asc' } } });
  const leftoverTemporaryDefinitions = await db.item.count({ where: { code: { startsWith: 'qa.integration.' } } });
  const leftoverTemporaryDrops = await db.worldDrop.count({ where: { item: { code: { startsWith: 'qa.integration.' } } } });
  const grants = inventory.map(row => ({ code: row.item.code, quantity: row.quantity }));
  if (definitions.length !== 5 || inventory.length !== 5 || leftoverTemporaryDefinitions !== 0 || leftoverTemporaryDrops !== 0)
    throw new Error('QA final state differs from the expected 5 demo items / zero temporary fixtures.');
  console.log(JSON.stringify({ environment: 'qa-urban-profile/neondb', character: 'Jogadorteste1', definitions: definitions.length, grants, leftoverTemporaryDefinitions, leftoverTemporaryDrops }));
}
main().catch(error => { console.error(`QA verification failed: ${error.code || error.name}: ${error.message}`); process.exitCode = 1; }).finally(() => db.$disconnect());
