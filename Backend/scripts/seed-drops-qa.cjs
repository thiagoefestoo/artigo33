require('dotenv').config({ path: require('node:path').join(__dirname, '..', '.env.qa'), override: true });
const { randomUUID } = require('node:crypto');
const { PrismaClient } = require('@prisma/client');
const { PrismaPg } = require('@prisma/adapter-pg');

const qaHost = 'ep-flat-mouse-awvohp97.c-12.us-east-1.aws.neon.tech';
const characterId = process.argv[2];
if (!/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(characterId || ''))
  throw new Error('Informe explicitamente o ID do personagem QA alvo.');
const direct = new URL(process.env.DIRECT_URL || '');
const pooled = new URL(process.env.DATABASE_URL || '');
if (direct.hostname !== qaHost || process.env.NEON_EXPECTED_HOST !== qaHost || direct.pathname !== '/neondb' ||
    pooled.pathname !== '/neondb' || !pooled.hostname.startsWith('ep-flat-mouse-awvohp97-pooler.'))
  throw new Error('Seed recusado: destino não corresponde à branch QA confirmada.');

const items = [
  { code:'qa.drops.water_bottle', name:'Garrafa de água — QA (placeholder)', description:'Item provisório de QA. Ícone e modelo 3D pendentes.', category:'drink', stackLimit:10, quantity:8, iconKey:'qa_water_bottle' },
  { code:'qa.drops.food', name:'Alimento — QA (placeholder)', description:'Item provisório de QA. Ícone e modelo 3D pendentes.', category:'food', stackLimit:10, quantity:6, iconKey:'qa_food' },
  { code:'qa.drops.backpack', name:'Mochila — QA (placeholder)', description:'Item provisório de QA. Ícone e modelo 3D pendentes.', category:'backpack', stackLimit:1, quantity:1, iconKey:'qa_backpack' },
  { code:'qa.drops.tshirt', name:'Camiseta — QA (placeholder)', description:'Item provisório de QA. Ícone e modelo 3D pendentes.', category:'clothing', stackLimit:5, quantity:3, iconKey:'qa_tshirt' },
  { code:'qa.drops.common_material', name:'Material comum — QA (placeholder)', description:'Item provisório de QA. Ícone e modelo 3D pendentes.', category:'material', stackLimit:50, quantity:12, iconKey:'qa_common_material' },
];

const db = new PrismaClient({ adapter:new PrismaPg({ connectionString:process.env.DATABASE_URL, enableChannelBinding:true }) });
async function main() {
  const result = await db.$transaction(async tx => {
    const character = await tx.character.findFirst({ where:{ id:characterId }, include:{ user:{ select:{username:true,email:true,selectedCharacterId:true} } } });
    if (!character || character.user.selectedCharacterId !== characterId) throw new Error('Personagem QA não encontrado ou não selecionado.');
    const grants=[];
    for (const fixture of items) {
      const previous=await tx.item.findUnique({where:{code:fixture.code}});
      if (previous && previous.metadata?.qaOnly !== true) throw new Error('Código já usado por definição não QA.');
      const definition=await tx.item.upsert({
        where:{code:fixture.code},
        create:{code:fixture.code,assetKey:fixture.code,name:fixture.name,description:fixture.description,category:fixture.category,
          iconKey:fixture.iconKey,stackLimit:fixture.stackLimit,droppable:true,discardable:true,storable:true,active:true,
          metadata:{qaOnly:true,visualPlaceholder:true,assetStatus:'pending'},definitionVersion:1},
        update:{name:fixture.name,description:fixture.description,category:fixture.category,iconKey:fixture.iconKey,
          stackLimit:fixture.stackLimit,droppable:true,discardable:true,storable:true,active:true,
          metadata:{qaOnly:true,visualPlaceholder:true,assetStatus:'pending'},definitionVersion:1},
      });
      const row=await tx.inventory.upsert({
        where:{characterId_itemId:{characterId,itemId:definition.id}},
        create:{characterId,itemId:definition.id,quantity:fixture.quantity},update:{},
        select:{quantity:true},
      });
      grants.push({code:fixture.code,quantity:row.quantity,created:!previous});
    }
    return {username:character.user.username,characterName:character.name,characterId:character.id,grants};
  },{isolationLevel:'Serializable'});
  console.log(JSON.stringify(result));
}
main().catch(error=>{console.error('QA item seed failed: '+(error.code||error.name));process.exitCode=1}).finally(()=>db.$disconnect());
