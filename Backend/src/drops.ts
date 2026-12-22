import { Body, ConflictException, Controller, Get, Headers, Injectable, Logger, Module, Param, ParseUUIDPipe, Post, UnauthorizedException } from '@nestjs/common';
import { IsInt, IsString, IsUUID, Max, MaxLength, Min } from 'class-validator';
import { Prisma } from '@prisma/client';
import { Auth, AuthModule } from './auth';
import { Database } from './database';
import { World, WorldModule } from './world';

class DropInput { @IsUUID('4') requestId!:string; @IsString() @MaxLength(96) itemCode!:string; @IsInt() @Min(1) @Max(10000) quantity!:number; }
class ClaimInput { @IsUUID('4') requestId!:string; @IsInt() @Min(1) @Max(10000) quantity!:number; }
type Actor = Awaited<ReturnType<Auth['worldIdentity']>>;

const protectedItem = (item:{code:string;category:string;metadata:Prisma.JsonValue}) => {
  const metadata = item.metadata && typeof item.metadata === 'object' && !Array.isArray(item.metadata) ? item.metadata as Record<string,unknown> : {};
  return item.category.toLowerCase() === 'document' || item.category.toLowerCase() === 'key' ||
    ['smartphone.default','phone.standard','personal_document'].includes(item.code.toLowerCase()) ||
    metadata.bound === true || metadata.essential === true || metadata.protectedOnDeath === true;
};
const ttlSeconds = () => {
  const n = Number(process.env.WORLD_DROP_TTL_SECONDS ?? 1800);
  return Number.isInteger(n) && n >= 60 && n <= 604800 ? n : 1800;
};

@Injectable()
export class DropsService {
  private readonly logger = new Logger(DropsService.name);
  private timer?:NodeJS.Timeout;
  constructor(private readonly db:Database, private readonly world:World) {}
  async onModuleInit() {
    await this.refresh();
    this.timer=setInterval(()=>void this.refresh().catch(error => {
      this.logger.warn({ event: 'world_drop_refresh_failed', errorType: error instanceof Error ? error.name : 'Unknown' });
    }),15000);
    this.timer.unref();
  }
  onModuleDestroy() { if (this.timer) clearInterval(this.timer); }

  async refresh() {
    const now = new Date();
    await this.db.worldDrop.updateMany({ where:{state:'ACTIVE',expiresAt:{lte:now}}, data:{state:'EXPIRED'} });
    const rows = await this.db.worldDrop.findMany({ where:{state:'ACTIVE',expiresAt:{gt:now}}, include:{item:{select:{code:true,name:true,category:true,iconKey:true,prefabKey:true}}} });
    this.world.updateDrops(rows.map(row=>({id:row.id,itemCode:row.item.code,itemName:row.item.name,category:row.item.category,iconKey:row.item.iconKey,prefabKey:row.item.prefabKey,quantity:row.quantity,x:row.x,y:row.y,z:row.z,expiresAt:row.expiresAt.toISOString()})));
  }

  async syncWorldLoadout(characterId:string) {
    const row=await this.db.character.findUnique({where:{id:characterId},select:{loadoutRevision:true,inventory:{where:{equipped:true,stored:false,quantity:{gt:0},item:{assetKey:'test.44c.pistol_compact_east'}},select:{id:true},take:1}}});
    if(row) this.world.loadout(characterId,row.loadoutRevision,row.inventory.length>0);
  }

  private position(actor:Actor) {
    const pos=this.world.positionForInteraction(actor.id,actor.session);
    if (!pos) throw new ConflictException('Personagem indisponível para interação.');
    return pos;
  }

  async nearby(actor:Actor) {
    const pos=this.position(actor);
    const rows=await this.db.worldDrop.findMany({where:{state:'ACTIVE',expiresAt:{gt:new Date()},x:{gte:pos.x-8,lte:pos.x+8},z:{gte:pos.z-8,lte:pos.z+8}},include:{item:{select:{code:true,name:true,description:true,category:true,iconKey:true,prefabKey:true,stackLimit:true}}},orderBy:{createdAt:'asc'},take:100});
    return rows.filter(r=>Math.hypot(r.x-pos.x,r.z-pos.z)<=8).map(r=>({id:r.id,itemCode:r.item.code,name:r.item.name,description:r.item.description,category:r.item.category,iconKey:r.item.iconKey,prefabKey:r.item.prefabKey,quantity:r.quantity,distance:Math.hypot(r.x-pos.x,r.z-pos.z)}));
  }

  async voluntary(actor:Actor,input:DropInput) {
    const pos=this.position(actor);
    const result=await this.db.atomic(async tx=>{
      const owner=await tx.$queryRaw<{id:string}[]>`SELECT c.id FROM characters c JOIN users u ON u.id=c.user_id WHERE c.id=${actor.id}::uuid AND c.user_id=${actor.account}::uuid AND u.selected_character_id=c.id AND c.hp>0 FOR UPDATE OF c`;
      if(!owner.length || !this.world.connected(actor.id,actor.session)) throw new ConflictException('Sessão ou personagem inválido.');
      const item=await tx.item.findUnique({where:{code:input.itemCode},select:{id:true,code:true,category:true,metadata:true,droppable:true,active:true}});
      if(!item || !item.active || !item.droppable || protectedItem(item)) throw new ConflictException('Este item não pode ser solto.');
      const prior=await tx.worldDrop.findFirst({where:{originCharacterKey:actor.id,requestId:input.requestId,source:'VOLUNTARY'}});
      if(prior) { if(prior.itemId!==item.id || prior.quantity!==input.quantity) throw new ConflictException(); return prior; }
      const inventory=await tx.$queryRaw<{id:string;quantity:number}[]>`SELECT id,quantity FROM inventory WHERE character_id=${actor.id}::uuid AND item_id=${item.id}::uuid AND NOT stored FOR UPDATE`;
      if(!inventory.length || inventory[0].quantity<input.quantity) throw new ConflictException('Quantidade indisponível.');
      const expiresAt=new Date(Date.now()+ttlSeconds()*1000);
      const drop=await tx.worldDrop.create({data:{itemId:item.id,sourceCharacterId:actor.id,originCharacterKey:actor.id,requestId:input.requestId,source:'VOLUNTARY',quantity:input.quantity,x:pos.x,y:pos.y,z:pos.z,expiresAt}});
      if(inventory[0].quantity===input.quantity) await tx.inventory.delete({where:{id:inventory[0].id}});
      else await tx.inventory.update({where:{id:inventory[0].id},data:{quantity:{decrement:input.quantity}}});
      await tx.character.update({where:{id:actor.id},data:{loadoutRevision:{increment:1}}});
      return drop;
    });
    await this.syncWorldLoadout(actor.id);
    await this.refresh(); return {accepted:true,id:result.id};
  }

  async claim(actor:Actor,dropId:string,input:ClaimInput) {
    const pos=this.position(actor);
    const result=await this.db.atomic(async tx=>{
      const owner=await tx.$queryRaw<{id:string}[]>`SELECT c.id FROM characters c JOIN users u ON u.id=c.user_id WHERE c.id=${actor.id}::uuid AND c.user_id=${actor.account}::uuid AND u.selected_character_id=c.id AND c.hp>0 FOR UPDATE OF c`;
      if(!owner.length || !this.world.connected(actor.id,actor.session)) throw new ConflictException('Sessão ou personagem inválido.');
      const old=await tx.worldDropClaim.findUnique({where:{actorCharacterKey_requestId:{actorCharacterKey:actor.id,requestId:input.requestId}}});
      if(old) { if(old.dropId!==dropId || old.quantity!==input.quantity) throw new ConflictException(); return {accepted:true,quantity:old.quantity}; }
      const rows=await tx.$queryRaw<{id:string;quantity:number;x:number;y:number;z:number;item_id:string;stack_limit:number;expires_at:Date}[]>`
        SELECT d.id,d.quantity,d.x,d.y,d.z,d.item_id,i.stack_limit,d.expires_at FROM world_drops d JOIN items i ON i.id=d.item_id
        WHERE d.id=${dropId}::uuid AND d.state='ACTIVE' AND d.expires_at>now() AND i.active FOR UPDATE OF d`;
      const drop=rows[0];
      if(!drop || Math.hypot(drop.x-pos.x,drop.z-pos.z)>4 || input.quantity>drop.quantity) throw new ConflictException('Drop indisponível ou fora de alcance.');
      const slot=await tx.$queryRaw<{quantity:number}[]>`SELECT quantity FROM inventory WHERE character_id=${actor.id}::uuid AND item_id=${drop.item_id}::uuid FOR UPDATE`;
      if((slot[0]?.quantity??0)+input.quantity>drop.stack_limit) throw new ConflictException('Capacidade do empilhamento excedida.');
      await tx.inventory.upsert({where:{characterId_itemId:{characterId:actor.id,itemId:drop.item_id}},create:{characterId:actor.id,itemId:drop.item_id,quantity:input.quantity},update:{quantity:{increment:input.quantity}}});
      await tx.worldDrop.update({where:{id:dropId},data:input.quantity===drop.quantity?{state:'CLAIMED',collectedAt:new Date(),collectedByCharacterId:actor.id}:{quantity:{decrement:input.quantity}}});
      await tx.worldDropClaim.create({data:{dropId,actorCharacterKey:actor.id,characterId:actor.id,requestId:input.requestId,quantity:input.quantity}});
      await tx.character.update({where:{id:actor.id},data:{loadoutRevision:{increment:1}}});
      return {accepted:true,quantity:input.quantity};
    });
    await this.syncWorldLoadout(actor.id);
    await this.refresh(); return result;
  }

  async dropOnDeath(tx:Prisma.TransactionClient,characterId:string,requestId:string,pos:{x:number;y:number;z:number}) {
    const rows=await tx.$queryRaw<{id:string;item_id:string;quantity:number;code:string;category:string;metadata:Prisma.JsonValue;droppable:boolean}[]>`
      SELECT inv.id,inv.item_id,inv.quantity,i.code,i.category,i.metadata,i.droppable FROM inventory inv JOIN items i ON i.id=inv.item_id
      WHERE inv.character_id=${characterId}::uuid AND inv.quantity>0 AND NOT inv.stored AND i.active FOR UPDATE OF inv`;
    let count=0; const expiresAt=new Date(Date.now()+ttlSeconds()*1000);
    for(const row of rows) {
      if(!row.droppable || protectedItem(row)) continue;
      await tx.worldDrop.create({data:{itemId:row.item_id,sourceCharacterId:characterId,originCharacterKey:characterId,requestId,source:'DEATH',quantity:row.quantity,x:pos.x,y:pos.y,z:pos.z,expiresAt}});
      await tx.inventory.delete({where:{id:row.id}}); count++;
    }
    if(count) await tx.character.update({where:{id:characterId},data:{loadoutRevision:{increment:1}}});
    return count;
  }
}

@Controller('characters/:id/drops')
class DropsController {
  constructor(private readonly auth:Auth,private readonly drops:DropsService) {}
  private async identity(header:string|undefined,id:string) { const token=header?.match(/^Bearer ([^ ]{1,2048})$/i)?.[1]; if(!token) throw new UnauthorizedException(); return this.auth.worldIdentity(token,id); }
  @Get() async nearby(@Headers('authorization') header:string|undefined,@Param('id',ParseUUIDPipe) id:string) { return this.drops.nearby(await this.identity(header,id)); }
  @Post() async voluntary(@Headers('authorization') header:string|undefined,@Param('id',ParseUUIDPipe) id:string,@Body() input:DropInput) { return this.drops.voluntary(await this.identity(header,id),input); }
  @Post(':dropId/claim') async claim(@Headers('authorization') header:string|undefined,@Param('id',ParseUUIDPipe) id:string,@Param('dropId',ParseUUIDPipe) dropId:string,@Body() input:ClaimInput) { return this.drops.claim(await this.identity(header,id),dropId,input); }
}

@Module({imports:[AuthModule,WorldModule],providers:[DropsService],controllers:[DropsController],exports:[DropsService]})
export class DropsModule {}
