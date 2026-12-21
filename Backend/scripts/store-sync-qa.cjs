const fs=require('node:fs');
const path=require('node:path');
const {config}=require('dotenv');
const {PrismaClient}=require('@prisma/client');
const {PrismaPg}=require('@prisma/adapter-pg');
const root=path.resolve(__dirname,'..');
config({path:path.join(root,'.env.qa'),override:true});
const expected='ep-flat-mouse-awvohp97.c-12.us-east-1.aws.neon.tech';
const direct=new URL(process.env.DIRECT_URL||''),pooled=new URL(process.env.DATABASE_URL||'');
if(direct.hostname!==expected||process.env.NEON_EXPECTED_HOST!==expected||direct.pathname!=='/neondb'||pooled.pathname!=='/neondb'||!pooled.hostname.startsWith('ep-flat-mouse-awvohp97-pooler.'))
  throw new Error('Store sync blocked: destination is not the fixed QA/neondb branch.');
const file=JSON.parse(fs.readFileSync(path.join(root,'store-catalog-qa','catalog.json'),'utf8'));
if(file.schemaVersion!==1||file.environment!=='qa-urban-profile'||!Array.isArray(file.stores)||file.stores.length>100)
  throw new Error('QA store catalog schema/environment invalid.');
const codes=new Set();
for(const store of file.stores){
  if(!store||!/^qa\.[a-z0-9._-]{2,60}$/.test(store.code)||codes.has(store.code)||store.metadata?.qaOnly!==true||!Array.isArray(store.products))throw new Error('Store must use a unique explicitly QA-only code/metadata.');
  codes.add(store.code);
  const p=store.position;
  if(!p||![p.x,p.y,p.z].every(Number.isFinite)||Math.abs(p.x)>60||Math.abs(p.z)>60||p.y < -20||p.y>200||!Number.isFinite(store.interactionRadius)||store.interactionRadius<1||store.interactionRadius>12)throw new Error('Store position/radius invalid.');
  const items=new Set();
  for(const product of store.products){
    if(!/^qa\.drops\.[a-z0-9_]+$/.test(product.itemCode)||items.has(product.itemCode)||!Number.isInteger(product.buyPriceReais)||product.buyPriceReais<1||!Number.isInteger(product.sellPriceReais)||product.sellPriceReais<1||product.sellPriceReais>product.buyPriceReais||!Number.isInteger(product.stock)||product.stock<0||!Number.isInteger(product.maxBuyQuantity)||product.maxBuyQuantity<1||product.maxBuyQuantity>10000||!Number.isInteger(product.maxSellQuantity)||product.maxSellQuantity<1||product.maxSellQuantity>10000)throw new Error('Invalid QA product pricing, stock, limits or item code.');
    items.add(product.itemCode);
  }
}
const db=new PrismaClient({adapter:new PrismaPg({connectionString:process.env.DATABASE_URL,enableChannelBinding:true})});
async function main(){
  const result=await db.$transaction(async tx=>{
    const output=[];
    for(const store of file.stores){
      for(const product of store.products){
        const item=await tx.item.findUnique({where:{code:product.itemCode}});
        if(!item||item.metadata?.qaOnly!==true)throw new Error(`QA-only ItemDefinition unavailable: ${product.itemCode}`);
        await tx.item.update({where:{id:item.id},data:{tradable:true}});
      }
      const saved=await tx.store.upsert({where:{code:store.code},create:{code:store.code,name:store.name,description:store.description,category:store.category,
        x:store.position.x,y:store.position.y,z:store.position.z,interactionRadius:store.interactionRadius,active:store.active,metadata:store.metadata},
        update:{name:store.name,description:store.description,category:store.category,x:store.position.x,y:store.position.y,z:store.position.z,
          interactionRadius:store.interactionRadius,active:store.active,configurationVersion:{increment:1},metadata:store.metadata}});
      for(const p of store.products){
        const item=await tx.item.findUniqueOrThrow({where:{code:p.itemCode},select:{id:true}});
        await tx.storeProduct.upsert({where:{storeId_itemId:{storeId:saved.id,itemId:item.id}},
          create:{storeId:saved.id,itemId:item.id,buyPriceReais:p.buyPriceReais,sellPriceReais:p.sellPriceReais,stock:p.stock,maxBuyQuantity:p.maxBuyQuantity,maxSellQuantity:p.maxSellQuantity,metadata:{qaOnly:true}},
          update:{buyPriceReais:p.buyPriceReais,sellPriceReais:p.sellPriceReais,stock:p.stock,maxBuyQuantity:p.maxBuyQuantity,maxSellQuantity:p.maxSellQuantity,enabled:true,metadata:{qaOnly:true}}});
      }
      output.push({code:store.code,products:store.products.length});
    }
    return output;
  },{isolationLevel:'Serializable',timeout:30000});
  console.log(JSON.stringify({environment:'qa-urban-profile/neondb',stores:result,deleted:0,accountsChanged:0,charactersChanged:0,inventoryQuantitiesChanged:0}));
}
main().catch(error=>{console.error('QA store sync failed:',error.code||error.name);process.exitCode=1}).finally(()=>db.$disconnect());
