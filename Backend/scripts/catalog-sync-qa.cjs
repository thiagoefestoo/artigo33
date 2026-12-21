const fs = require('node:fs');
const path = require('node:path');
const { config } = require('dotenv');
const { PrismaClient } = require('@prisma/client');
const { PrismaPg } = require('@prisma/adapter-pg');

const root = path.resolve(__dirname, '..');
config({ path: path.join(root, '.env.qa'), override: true });
const expectedHost = 'ep-flat-mouse-awvohp97.c-12.us-east-1.aws.neon.tech';
const direct = new URL(process.env.DIRECT_URL || '');
const pooled = new URL(process.env.DATABASE_URL || '');
if (direct.hostname !== expectedHost || process.env.NEON_EXPECTED_HOST !== expectedHost ||
    direct.pathname.replace(/^\//, '') !== 'neondb' || pooled.pathname.replace(/^\//, '') !== 'neondb' ||
    !pooled.hostname.startsWith('ep-flat-mouse-awvohp97-pooler.')) {
  throw new Error('Sincronização interrompida: .env.qa não aponta para qa-urban-profile/neondb.');
}

const source = path.join(root, 'catalog-sync', 'catalog.json');
const file = JSON.parse(fs.readFileSync(source, 'utf8'));
const categories = new Set(['clothing', 'accessory', 'shoes', 'backpack', 'food', 'drink', 'medicine',
  'tool', 'equipment', 'weapon', 'document', 'key', 'material', 'commercial', 'other', 'special']);
if (file.schemaVersion !== 1 || !Array.isArray(file.items) || file.items.length > 1000)
  throw new Error('Formato do catálogo QA inválido.');
const seen = new Set();
for (const item of file.items) {
  if (!item || typeof item.code !== 'string' || !/^[a-z0-9][a-z0-9._-]{0,95}$/.test(item.code) || seen.has(item.code))
    throw new Error('Código ausente, inválido ou duplicado no catálogo.');
  if (!categories.has(item.category) || !item.name || item.name.length > 80 || typeof item.description !== 'string')
    throw new Error(`Definição inválida para ${item.code}.`);
  if (!Number.isSafeInteger(item.stackLimit) || item.stackLimit < 1 || item.definitionVersion < 1)
    throw new Error(`Limites inválidos para ${item.code}.`);
  if (item.equippable && !item.equipmentSlot) throw new Error(`Slot ausente para ${item.code}.`);
  if (JSON.parse(item.metadataJson || '{}') === null || Array.isArray(JSON.parse(item.metadataJson || '{}')) ||
      typeof JSON.parse(item.metadataJson || '{}') !== 'object') throw new Error(`Metadados inválidos para ${item.code}.`);
  seen.add(item.code);
}

const db = new PrismaClient({ adapter: new PrismaPg({ connectionString: process.env.DATABASE_URL, enableChannelBinding: true }) });
async function main() {
  await db.$transaction(async tx => {
    for (const item of file.items) {
      const metadata = JSON.parse(item.metadataJson || '{}');
      const data = {
        assetKey: item.code, name: item.name, description: item.description, category: item.category,
        subcategory: item.subcategory || null, iconKey: item.iconKey || item.code.split('.').at(-1),
        prefabKey: item.prefabKey || null, unitWeightGrams: item.unitWeightGrams < 0 ? null : item.unitWeightGrams,
        stackLimit: item.stackLimit, rarity: item.rarity || null, equipmentSlot: item.equipmentSlot || null,
        maxDurability: item.maxDurability < 0 ? null : item.maxDurability, usable: !!item.usable,
        equippable: !!item.equippable, storable: !!item.storable, droppable: !!item.droppable,
        discardable: !!item.discardable, transferable: !!item.transferable, tradable: !!item.tradable,
        referencePriceCents: item.referencePriceCents < 0 ? null : item.referencePriceCents,
        active: !!item.active, metadata, definitionVersion: item.definitionVersion,
      };
      await tx.item.upsert({ where: { code: item.code }, create: { code: item.code, ...data }, update: data });
    }
  }, { isolationLevel: 'Serializable', timeout: 30_000 });
  console.log(`Catálogo QA sincronizado: ${file.items.length} definições. Nenhum item de personagem foi concedido ou removido.`);
}
main().catch(error => { console.error('Sincronização QA falhou:', error.code || error.name); process.exitCode = 1; })
  .finally(() => db.$disconnect());
