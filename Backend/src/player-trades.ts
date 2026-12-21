import { Body, ConflictException, Controller, Get, Injectable, Module, Param, ParseUUIDPipe, Post, UseGuards } from '@nestjs/common';
import { Throttle } from '@nestjs/throttler';
import { IsArray, IsBoolean, IsInt, IsString, IsUUID, Length, Max, MaxLength, Min, ValidateNested } from 'class-validator';
import { Type } from 'class-transformer';
import { Prisma } from '@prisma/client';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';
import { World, WorldModule } from './world';

class RequestInput { @IsUUID('4') requestId!:string; @IsUUID('4') targetCharacterId!:string; }
class OfferItem { @IsString() @Length(1,96) itemCode!:string; @IsInt() @Min(1) @Max(10000) quantity!:number; }
class OfferInput {
  @IsInt() @Min(1) version!:number;
  @IsInt() @Min(0) @Max(2147483647) money!:number;
  @IsArray() @ValidateNested({each:true}) @Type(()=>OfferItem) items!:OfferItem[];
}
class RespondInput { @IsUUID('4') characterId!:string; @IsBoolean() accept!:boolean; @IsInt() @Min(1) version!:number; }
class VersionInput { @IsInt() @Min(1) version!:number; }
const activeStates=['REQUESTED','OPEN'] as const;
const protectedItem=(item:{code:string;category:string;metadata:Prisma.JsonValue})=>{
  const metadata=item.metadata&&typeof item.metadata==='object'&&!Array.isArray(item.metadata)?item.metadata as Record<string,unknown>:{};
  return ['document','key'].includes(item.category.toLowerCase())||['smartphone.default','phone.standard','personal_document'].includes(item.code.toLowerCase())||
    metadata.bound===true||metadata.essential===true||metadata.protectedOnDeath===true||metadata.qaOnly===true;
};

@Injectable()
export class PlayerTradesService {
  private timer?:NodeJS.Timeout;
  constructor(private readonly db:Database,private readonly world:World,private readonly characters:Characters){}
  onModuleInit(){this.timer=setInterval(()=>void this.expireAndCancel(),2000);this.timer.unref();}
  onModuleDestroy(){if(this.timer)clearInterval(this.timer);}

  nearby(user:string,id:string){
    return this.characters.owned(user,id).then(()=>this.world.nearbyTradePlayers(id));
  }

  async request(user:string,id:string,input:RequestInput){
    await this.characters.owned(user,id);
    const pair=await this.db.character.findUnique({where:{id:input.targetCharacterId},select:{id:true,userId:true,hp:true}});
    if(!pair||pair.userId===user||pair.hp<=0||!this.world.tradeNear(id,pair.id))throw new ConflictException('Jogador indisponível ou distante.');
    return this.db.atomic(async tx=>{
      const found=await tx.playerTrade.findUnique({where:{initiatorCharacterId_requestId:{initiatorCharacterId:id,requestId:input.requestId}}});
      if(found)return this.publicTrade(found.id,tx);
      const locked=await tx.$queryRaw<{id:string}[]>`SELECT id FROM characters WHERE id IN (${id}::uuid,${pair.id}::uuid) ORDER BY id FOR UPDATE`;
      if(locked.length!==2)throw new ConflictException('Participante indisponível.');
      const active=await tx.playerTrade.findFirst({where:{state:{in:[...activeStates]},OR:[{initiatorCharacterId:{in:[id,pair.id]}},{targetCharacterId:{in:[id,pair.id]}}]}});
      if(active)throw new ConflictException('Um dos jogadores já está em outra negociação.');
      const trade=await tx.playerTrade.create({data:{requestId:input.requestId,initiatorCharacterId:id,targetCharacterId:pair.id,
        state:'REQUESTED',expiresAt:new Date(Date.now()+60000)}});
      await tx.playerTradeEvent.create({data:{tradeId:trade.id,event:'REQUESTED',actorId:id,snapshot:{version:1}}});
      return this.publicTrade(trade.id,tx);
    });
  }

  async respond(user:string,tradeId:string,input:RespondInput){
    await this.characters.owned(user,input.characterId);
    return this.db.atomic(async tx=>{
      const [row]=await tx.$queryRaw<{id:string;state:string;version:number;initiator_character_id:string;target_character_id:string;expires_at:Date}[]>`
        SELECT id,state,version,initiator_character_id,target_character_id,expires_at FROM player_trades WHERE id=${tradeId}::uuid FOR UPDATE`;
      if(!row||row.target_character_id!==input.characterId||row.version!==input.version||row.state!=='REQUESTED'||row.expires_at<=new Date())throw new ConflictException('Solicitação expirada ou desatualizada.');
      const state=input.accept?'OPEN':'CANCELLED';
      const next=await tx.playerTrade.update({where:{id:tradeId},data:{state,version:{increment:1},expiresAt:input.accept?new Date(Date.now()+600000):row.expires_at,cancelReason:input.accept?null:'DECLINED'}});
      await tx.playerTradeEvent.create({data:{tradeId,event:input.accept?'ACCEPTED':'DECLINED',actorId:input.characterId,snapshot:{version:next.version}}});
      return this.publicTrade(tradeId,tx);
    });
  }

  async setOffer(user:string,characterId:string,tradeId:string,input:OfferInput){
    await this.characters.owned(user,characterId);
    if(input.items.length>40||new Set(input.items.map(x=>x.itemCode)).size!==input.items.length)throw new ConflictException('Oferta inválida.');
    return this.db.atomic(async tx=>{
      const [row]=await tx.$queryRaw<{id:string;state:string;version:number;initiator_character_id:string;target_character_id:string}[]>`
        SELECT id,state,version,initiator_character_id,target_character_id FROM player_trades WHERE id=${tradeId}::uuid FOR UPDATE`;
      if(!row||row.state!=='OPEN'||row.version!==input.version||![row.initiator_character_id,row.target_character_id].includes(characterId))throw new ConflictException('Negociação desatualizada.');
      if(!this.world.tradeNear(row.initiator_character_id,row.target_character_id,8))throw new ConflictException('Jogadores fora do alcance.');
      const character=await tx.character.findUniqueOrThrow({where:{id:characterId},select:{money:true,hp:true}});
      if(character.hp<=0||input.money>character.money)throw new ConflictException('Saldo ou estado do personagem inválido.');
      const codes=input.items.map(item=>item.itemCode);
      const definitions=codes.length?await tx.item.findMany({where:{code:{in:codes},active:true},select:{id:true,code:true,category:true,metadata:true,tradable:true,transferable:true,stackLimit:true}}):[];
      if(definitions.length!==codes.length)throw new ConflictException('Item inexistente ou inativo.');
      const byCode=new Map(definitions.map(item=>[item.code,item]));
      for(const offer of input.items){const item=byCode.get(offer.itemCode)!;
        if(!item.tradable||!item.transferable||protectedItem(item))throw new ConflictException('Item protegido ou não transferível.');
        const inventory=await tx.inventory.findUnique({where:{characterId_itemId:{characterId,itemId:item.id}},select:{quantity:true,equipped:true,stored:true}});
        if(!inventory||inventory.quantity<offer.quantity||inventory.equipped||inventory.stored)throw new ConflictException('Item não disponível no inventário.');
      }
      const side=row.initiator_character_id===characterId?'INITIATOR':'TARGET';
      await tx.playerTradeOffer.deleteMany({where:{tradeId,ownerCharacterId:characterId}});
      for(const offer of input.items){const definition=byCode.get(offer.itemCode)!;await tx.playerTradeOffer.create({data:{tradeId,ownerCharacterId:characterId,itemId:definition.id,quantity:offer.quantity}});}
      const update=side==='INITIATOR'?{initiatorMoney:input.money}:{targetMoney:input.money};
      const trade=await tx.playerTrade.update({where:{id:tradeId},data:{...update,version:{increment:1},initiatorConfirmed:0,targetConfirmed:0}});
      const snapshot={version:trade.version,money:input.money,items:input.items.map(item=>({itemCode:item.itemCode,quantity:item.quantity}))} as Prisma.InputJsonObject;
      await tx.playerTradeEvent.create({data:{tradeId,event:'OFFER_CHANGED',actorId:characterId,snapshot}});
      return this.publicTrade(tradeId,tx);
    });
  }

  async confirm(user:string,characterId:string,tradeId:string,input:VersionInput){
    await this.characters.owned(user,characterId);
    return this.db.atomic(async tx=>{
      const [row]=await tx.$queryRaw<{id:string;state:string;version:number;initiator_character_id:string;target_character_id:string;expires_at:Date}[]>`
        SELECT id,state,version,initiator_character_id,target_character_id,expires_at FROM player_trades WHERE id=${tradeId}::uuid FOR UPDATE`;
      if(!row||row.state!=='OPEN'||row.version!==input.version||row.expires_at<=new Date()||![row.initiator_character_id,row.target_character_id].includes(characterId))throw new ConflictException('Negociação desatualizada ou expirada.');
      if(!this.world.tradeNear(row.initiator_character_id,row.target_character_id,8))throw new ConflictException('Jogadores fora do alcance.');
      const side=row.initiator_character_id===characterId?'initiatorConfirmed':'targetConfirmed';
      const trade=await tx.playerTrade.update({where:{id:tradeId},data:{[side]:row.version}});
      if(trade.initiatorConfirmed===trade.version&&trade.targetConfirmed===trade.version)return this.settle(tx,tradeId,row.initiator_character_id,row.target_character_id,trade.version);
      await tx.playerTradeEvent.create({data:{tradeId,event:'CONFIRMED',actorId:characterId,snapshot:{version:trade.version}}});
      return this.publicTrade(tradeId,tx);
    });
  }

  async cancel(user:string,characterId:string,tradeId:string){
    await this.characters.owned(user,characterId);
    return this.db.atomic(async tx=>{
      const [row]=await tx.$queryRaw<{id:string;state:string;initiator_character_id:string;target_character_id:string}[]>`SELECT id,state,initiator_character_id,target_character_id FROM player_trades WHERE id=${tradeId}::uuid FOR UPDATE`;
      if(!row||!activeStates.includes(row.state as any)||![row.initiator_character_id,row.target_character_id].includes(characterId))throw new ConflictException('Negociação não está ativa.');
      const updated=await tx.playerTrade.update({where:{id:tradeId},data:{state:'CANCELLED',version:{increment:1},cancelReason:'PARTICIPANT_CANCELLED'}});
      await tx.playerTradeEvent.create({data:{tradeId,event:'CANCELLED',actorId:characterId,reason:'PARTICIPANT_CANCELLED',snapshot:{version:updated.version}}});
      return this.publicTrade(tradeId,tx);
    });
  }

  async active(user:string,characterId:string){
    await this.characters.owned(user,characterId);
    const rows=await this.db.playerTrade.findMany({where:{state:{in:[...activeStates]},OR:[{initiatorCharacterId:characterId},{targetCharacterId:characterId}]},orderBy:{createdAt:'desc'},take:4});
    return Promise.all(rows.map(row=>this.publicTrade(row.id)));
  }

  async get(user:string,characterId:string,tradeId:string){
    await this.characters.owned(user,characterId);
    const row=await this.db.playerTrade.findUnique({where:{id:tradeId},select:{id:true,initiatorCharacterId:true,targetCharacterId:true}});
    if(!row||![row.initiatorCharacterId,row.targetCharacterId].includes(characterId))throw new ConflictException('Negociação não encontrada.');
    return this.publicTrade(tradeId);
  }

  private async publicTrade(id:string,tx:Prisma.TransactionClient|Database=this.db){
    const row=await tx.playerTrade.findUnique({where:{id},include:{initiator:{select:{id:true,name:true}},target:{select:{id:true,name:true}},offers:{include:{item:{select:{code:true,name:true,description:true,category:true,iconKey:true}}}}}});
    if(!row)return null;
    return {id:row.id,requestId:row.requestId,state:row.state,version:row.version,expiresAt:row.expiresAt,completedAt:row.completedAt,cancelReason:row.cancelReason,
      initiator:{id:row.initiator.id,name:row.initiator.name,money:row.initiatorMoney,confirmed:row.initiatorConfirmed===row.version},
      target:{id:row.target.id,name:row.target.name,money:row.targetMoney,confirmed:row.targetConfirmed===row.version},
      offers:row.offers.map(o=>({characterId:o.ownerCharacterId,code:o.item.code,name:o.item.name,description:o.item.description,category:o.item.category,iconKey:o.item.iconKey??'',quantity:o.quantity}))};
  }

  private async settle(tx:Prisma.TransactionClient,id:string,initiatorId:string,targetId:string,version:number){
    const ids=[initiatorId,targetId].sort();
    const locked=new Map<string,{money:number;hp:number}>();
    for(const charId of ids){const [row]=await tx.$queryRaw<{id:string;money:number;hp:number}[]>`SELECT c.id,c.money,c.hp FROM characters c JOIN users u ON u.id=c.user_id WHERE c.id=${charId}::uuid AND u.selected_character_id=c.id FOR UPDATE OF c,u`;if(!row||row.hp<=0)throw new ConflictException('Personagem indisponível.');locked.set(charId,row);}
    const trade=await tx.playerTrade.findUniqueOrThrow({where:{id},include:{offers:{include:{item:true}}}});
    if(trade.version!==version||trade.initiatorConfirmed!==version||trade.targetConfirmed!==version)throw new ConflictException('Confirmações desatualizadas.');
    const money=new Map([[initiatorId,locked.get(initiatorId)!.money],[targetId,locked.get(targetId)!.money]]);
    const outgoing=new Map([[initiatorId,trade.initiatorMoney],[targetId,trade.targetMoney]]);
    for(const charId of [initiatorId,targetId])if(money.get(charId)!<outgoing.get(charId)!)throw new ConflictException('Saldo mudou durante a negociação.');
    const inventory=new Map<string,{quantity:number;equipped:boolean;stored:boolean}>();
    for(const offer of trade.offers){const key=offer.ownerCharacterId+':'+offer.itemId;const [slot]=await tx.$queryRaw<{id:string;quantity:number;equipped:boolean;stored:boolean}[]>`SELECT id,quantity,equipped,stored FROM inventory WHERE character_id=${offer.ownerCharacterId}::uuid AND item_id=${offer.itemId}::uuid FOR UPDATE`;if(!slot||slot.quantity<offer.quantity||slot.equipped||slot.stored||!offer.item.active||!offer.item.transferable||!offer.item.tradable||protectedItem(offer.item))throw new ConflictException('Oferta de item deixou de ser válida.');inventory.set(key,slot);}
    const net=new Map<string,number>();
    for(const offer of trade.offers){const recipient=offer.ownerCharacterId===initiatorId?targetId:initiatorId;net.set(recipient+':'+offer.itemId,(net.get(recipient+':'+offer.itemId)??0)+offer.quantity);net.set(offer.ownerCharacterId+':'+offer.itemId,(net.get(offer.ownerCharacterId+':'+offer.itemId)??0)-offer.quantity);}
    for(const [key,delta] of net){if(!delta)continue;const split=key.split(':');const charId=split[0],itemId=split[1];const definition=trade.offers.find(o=>o.itemId===itemId)!.item;const existing=await tx.inventory.findUnique({where:{characterId_itemId:{characterId:charId,itemId}},select:{quantity:true}});const final=(existing?.quantity??0)+delta;if(final<0||final>definition.stackLimit)throw new ConflictException('Quantidade ou empilhamento mudou.');}
    const initNet=locked.get(initiatorId)!.money-trade.initiatorMoney+trade.targetMoney;
    const targetNet=locked.get(targetId)!.money-trade.targetMoney+trade.initiatorMoney;
    if(initNet<0||targetNet<0||initNet>2147483647||targetNet>2147483647)throw new ConflictException('Saldo final inválido.');
    await tx.character.update({where:{id:initiatorId},data:{money:initNet,loadoutRevision:{increment:1}}});
    await tx.character.update({where:{id:targetId},data:{money:targetNet,loadoutRevision:{increment:1}}});
    for(const [charId,delta] of [[initiatorId,initNet-locked.get(initiatorId)!.money],[targetId,targetNet-locked.get(targetId)!.money]] as const){if(delta!==0)await tx.transaction.create({data:{characterId:charId,amount:Math.abs(delta),transactionType:delta<0?'DEBIT':'CREDIT',description:`Negociação ${id.slice(0,8)}`}});}
    for(const [key,delta] of net){if(!delta)continue;const [charId,itemId]=key.split(':');const existing=await tx.inventory.findUnique({where:{characterId_itemId:{characterId:charId,itemId}},select:{id:true,quantity:true}});const next=(existing?.quantity??0)+delta;if(next===0)await tx.inventory.deleteMany({where:{characterId:charId,itemId,equipped:false,stored:false}});else if(existing)await tx.inventory.update({where:{id:existing.id},data:{quantity:next}});else await tx.inventory.create({data:{characterId:charId,itemId,quantity:next}});}
    const updated=await tx.playerTrade.update({where:{id},data:{state:'COMPLETED',completedAt:new Date(),version:{increment:1}}});
    await tx.playerTradeEvent.create({data:{tradeId:id,event:'COMPLETED',snapshot:{version,initiatorMoney:trade.initiatorMoney,targetMoney:trade.targetMoney,offers:trade.offers.map(o=>({characterId:o.ownerCharacterId,item:o.item.code,quantity:o.quantity}))}}});
    return this.publicTrade(updated.id,tx);
  }

  private async expireAndCancel(){
    try{const rows=await this.db.playerTrade.findMany({where:{state:{in:[...activeStates]}},select:{id:true,initiatorCharacterId:true,targetCharacterId:true,expiresAt:true}});for(const row of rows){const reason=row.expiresAt<=new Date()?'EXPIRED':!this.world.tradeNear(row.initiatorCharacterId,row.targetCharacterId,8)?'PARTICIPANT_UNAVAILABLE':null;if(!reason)continue;await this.db.atomic(async tx=>{const [locked]=await tx.$queryRaw<{state:string}[]>`SELECT state FROM player_trades WHERE id=${row.id}::uuid FOR UPDATE`;if(!locked||!activeStates.includes(locked.state as any))return;const state=reason==='EXPIRED'?'EXPIRED':'CANCELLED';await tx.playerTrade.update({where:{id:row.id},data:{state,version:{increment:1},cancelReason:reason}});await tx.playerTradeEvent.create({data:{tradeId:row.id,event:state,reason,snapshot:{}}});});}}catch(error){console.error('Player trade cleanup failed',error instanceof Error?error.name:'Unknown');}
  }
}

@Controller()
@UseGuards(AccessGuard)
class PlayerTradesController {
  constructor(private readonly trades:PlayerTradesService){}
  @Get('characters/:characterId/trades/nearby') nearby(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string){return this.trades.nearby(user,id);}
  @Get('characters/:characterId/trades/active') active(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string){return this.trades.active(user,id);}
  @Get('characters/:characterId/trades/:tradeId') get(@UserId() user:string,@Param('characterId',ParseUUIDPipe) character:string,@Param('tradeId',ParseUUIDPipe) trade:string){return this.trades.get(user,character,trade);}
  @Post('characters/:characterId/trades') @Throttle({default:{limit:5,ttl:60000}})
  request(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Body() input:RequestInput){return this.trades.request(user,id,input);}
  @Post('trades/:tradeId/respond') respond(@UserId() user:string,@Param('tradeId',ParseUUIDPipe) id:string,@Body() input:RespondInput){return this.trades.respond(user,id,input);}
  @Post('characters/:characterId/trades/:tradeId/offer') offer(@UserId() user:string,@Param('characterId',ParseUUIDPipe) character:string,@Param('tradeId',ParseUUIDPipe) trade:string,@Body() input:OfferInput){return this.trades.setOffer(user,character,trade,input);}
  @Post('characters/:characterId/trades/:tradeId/confirm') confirm(@UserId() user:string,@Param('characterId',ParseUUIDPipe) character:string,@Param('tradeId',ParseUUIDPipe) trade:string,@Body() input:VersionInput){return this.trades.confirm(user,character,trade,input);}
  @Post('characters/:characterId/trades/:tradeId/cancel') cancel(@UserId() user:string,@Param('characterId',ParseUUIDPipe) character:string,@Param('tradeId',ParseUUIDPipe) trade:string){return this.trades.cancel(user,character,trade);}
}

@Module({imports:[AuthModule,CharactersModule,WorldModule],providers:[PlayerTradesService],controllers:[PlayerTradesController],exports:[PlayerTradesService]})
export class PlayerTradesModule{}
