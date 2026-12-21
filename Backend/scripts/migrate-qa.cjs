const path=require('node:path');
const {config}=require('dotenv');
const {spawnSync}=require('node:child_process');
const root=path.resolve(__dirname,'..');
config({path:path.join(root,'.env.qa'),override:true});
const expected='ep-flat-mouse-awvohp97.c-12.us-east-1.aws.neon.tech';
const direct=new URL(process.env.DIRECT_URL||''),pooled=new URL(process.env.DATABASE_URL||'');
if(direct.hostname!==expected||process.env.NEON_EXPECTED_HOST!==expected||direct.pathname!=='/neondb'||pooled.pathname!=='/neondb'||!pooled.hostname.startsWith('ep-flat-mouse-awvohp97-pooler.'))
  throw new Error('QA migration blocked: .env.qa does not match the fixed QA/neondb destination.');
const npm=process.platform==='win32'?'npm.cmd':'npm';
const result=spawnSync(npm,['exec','--','prisma','migrate','deploy'],{cwd:root,env:process.env,stdio:'inherit',shell:process.platform==='win32'});
if(result.error) throw result.error;
process.exitCode=result.status??1;
