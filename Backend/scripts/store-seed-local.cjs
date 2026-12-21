const fs=require('node:fs');
const path=require('node:path');
const {PrismaClient}=require('@prisma/client');
const {PrismaPg}=require('@prisma/adapter-pg');
const root=path.resolve(__dirname,'..'),local=path.join(root,'.local');
const secrets=JSON.parse(fs.readFileSync(path.join(local,'dev.json'),'utf8'));
if(!/^[a-f0-9]{64}$/.test(secrets.password||''))throw new Error('Local development secret file unavailable.');
const url=`postgresql://postgres:${secrets.password}@127.0.0.1:55433/artigo33_dev?sslmode=disable`;
const data=JSON.parse(fs.readFileSync(path.join(root,'store-catalog-qa','catalog.json'),'utf8'));
if(data.environment!=='qa-urban-profile'||data.stores.some(s=>s.metadata?.qaOnly!==true||!s.code.startsWith('qa.')))
  throw new Error('QA-only store data required.');
const db=new PrismaClient({adapter:new PrismaPg({connectionString:url})});
async function main(){
  const target=await db.$queryRaw`SELECT current_database() AS db,inet_server_addr()::text AS addr,inet_server_port() AS port`;
  const localAddress=String(target[0]?.addr||'').replace(/\/\d+$/,'');
  if(target[0]?.db!=='artigo33_dev'||localAddress!=='127.0.0.1'||target[0]?.port!==55433)throw new Error('Local seed stopped: PostgreSQL destination mismatch.');
  const result=await db.$transaction(async tx=>{
    const output=[];
    for(const definition of data.stores){
      for(const product of definition.products){
        const prior=await tx.item.findUnique({where:{code:product.itemCode}});
        if(prior&&prior.metadata?.qaOnly!==true)throw new Error('Existing non-QA item cannot be overwritten.');
        const fixture={
          'qa.drops.water_bottle':['Garrafa de água — QA (placeholder)','drink',10,'qa_water_bottle'],
          'qa.drops.food':['Alimento — QA (placeholder)','food',10,'qa_food'],
          'qa.drops.backpack':['Mochila — QA (placeholder)','backpack',1,'qa_backpack'],
          'qa.drops.tshirt':['Camiseta — QA (placeholder)','clothing',5,'qa_tshirt'],
          'qa.drops.common_material':['Material comum — QA (placeholder)','material',50,'qa_common_material'],
        }[product.itemCode];
        if(!fixture)throw new Error('Unrecognized QA item code.');
        const item=await tx.item.upsert({where:{code:product.itemCode},create:{code:product.itemCode,assetKey:product.itemCode,
          name:fixture[0],description:'Item provisório QA; visual definitivo pendente.',category:fixture[1],iconKey:fixture[3],
          stackLimit:fixture[2],tradable:true,droppable:true,discardable:true,storable:true,active:true,
          metadata:{qaOnly:true,visualPlaceholder:true,assetStatus:'pending'}},
          update:{tradable:true,active:true,metadata:{qaOnly:true,visualPlaceholder:true,assetStatus:'pending'}}});
        const savedStore=await tx.store.upsert({where:{code:definition.code},create:{code:definition.code,name:definition.name,description:definition.description,
          category:definition.category,x:definition.position.x,y:definition.position.y,z:definition.position.z,interactionRadius:definition.interactionRadius,
          active:definition.active,metadata:definition.metadata},update:{name:definition.name,description:definition.description,category:definition.category,
          x:definition.position.x,y:definition.position.y,z:definition.position.z,interactionRadius:definition.interactionRadius,active:definition.active,metadata:definition.metadata}});
        await tx.storeProduct.upsert({where:{storeId_itemId:{storeId:savedStore.id,itemId:item.id}},
          create:{storeId:savedStore.id,itemId:item.id,buyPriceReais:product.buyPriceReais,sellPriceReais:product.sellPriceReais,
            stock:product.stock,maxBuyQuantity:product.maxBuyQuantity,maxSellQuantity:product.maxSellQuantity,metadata:{qaOnly:true}},
          update:{buyPriceReais:product.buyPriceReais,sellPriceReais:product.sellPriceReais,stock:product.stock,
            maxBuyQuantity:product.maxBuyQuantity,maxSellQuantity:product.maxSellQuantity,enabled:true,metadata:{qaOnly:true}}});
      }
      output.push({code:definition.code,products:definition.products.length});
    }
    return output;
  },{isolationLevel:'Serializable',timeout:30000});
  console.log(JSON.stringify({environment:'local PostgreSQL/artigo33_dev',stores:result,itemQuantitiesGranted:0,accountsChanged:0,charactersChanged:0}));
}
main().catch(error=>{console.error('Local store seed failed:',error.code||error.name);process.exitCode=1}).finally(()=>db.$disconnect());
