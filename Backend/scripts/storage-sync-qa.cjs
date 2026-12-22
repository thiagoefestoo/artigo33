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
  throw new Error('QA storage sync blocked: .env.qa does not match the fixed QA/neondb destination.');
const file=JSON.parse(fs.readFileSync(path.join(root,'storage-catalog-qa','catalog.json'),'utf8'));
if(file.schemaVersion!==1||file.environment!=='qa-urban-profile'||!Array.isArray(file.storages)) throw new Error('Invalid QA storage catalog.');
const codes=new Set();
for(const storage of file.storages){
  const p=storage.position;
  if(!storage||!/^qa\.[a-z0-9._-]{2,60}$/.test(storage.code)||codes.has(storage.code)||storage.metadata?.qaOnly!==true||storage.type!=='PERSONAL'||typeof storage.active!=='boolean') throw new Error('Storage must use a unique QA-only PERSONAL code.');
  codes.add(storage.code);
  if(!p||![p.x,p.y,p.z].every(Number.isFinite)||Math.abs(p.x)>60||Math.abs(p.z)>60||p.y < -20||p.y>200||!Number.isFinite(storage.interactionRadius)||storage.interactionRadius<1||storage.interactionRadius>12||!Number.isInteger(storage.capacitySlots)||storage.capacitySlots<1||storage.capacitySlots>500||!Number.isInteger(storage.capacityWeightGrams)||storage.capacityWeightGrams<0||storage.capacityWeightGrams>10000000) throw new Error('Invalid storage location/capacity.');
}
const db=new PrismaClient({adapter:new PrismaPg({connectionString:process.env.DATABASE_URL,enableChannelBinding:true})});
async function main(){
  const result=await db.$transaction(async tx=>{
    const output=[];
    for(const storage of file.storages){
      const saved=await tx.storagePoint.upsert({where:{code:storage.code},
        create:{code:storage.code,name:storage.name,type:storage.type,x:storage.position.x,y:storage.position.y,z:storage.position.z,
          interactionRadius:storage.interactionRadius,capacitySlots:storage.capacitySlots,capacityWeightGrams:storage.capacityWeightGrams,
          active:storage.active,configurationVersion:1,metadata:storage.metadata},
        update:{name:storage.name,type:storage.type,x:storage.position.x,y:storage.position.y,z:storage.position.z,
          interactionRadius:storage.interactionRadius,capacitySlots:storage.capacitySlots,capacityWeightGrams:storage.capacityWeightGrams,
          active:storage.active,configurationVersion:{increment:1},metadata:storage.metadata}});
      output.push({code:saved.code,type:saved.type,active:saved.active});
    }
    return output;
  },{isolationLevel:'Serializable',timeout:30000});
  console.log(JSON.stringify({environment:'qa-urban-profile/neondb',storages:result,deleted:0,ownersChanged:0,contentsChanged:0}));
}
main().catch(error=>{console.error('QA storage sync failed:',error.code||error.name);process.exitCode=1}).finally(()=>db.$disconnect());
