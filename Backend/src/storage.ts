import { Body, ConflictException, Controller, Get, Injectable, Module, Param, ParseUUIDPipe, Post, UseGuards } from '@nestjs/common';
import { IsInt, IsString, IsUUID, Max, MaxLength, Min } from 'class-validator';
import { createHash } from 'node:crypto';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';
import { World, WorldModule } from './world';

class StorageMoveInput {
  @IsUUID() operationId!: string;
  @IsString() @MaxLength(96) itemCode!: string;
  @IsInt() @Min(1) @Max(2147483647) quantity!: number;
}

type MoveResult = {
  operationId:string; action:'DEPOSIT'|'WITHDRAW'; itemCode:string; quantity:number;
  inventoryQuantity:number; storageQuantity:number; usedSlots:number; capacitySlots:number;
  usedWeightGrams:number; capacityWeightGrams:number;
};
const hash=(value:unknown)=>createHash('sha256').update(JSON.stringify(value)).digest('hex');

@Injectable()
export class PersonalStorage {
  constructor(private readonly db:Database,private readonly characters:Characters,private readonly world:World) {}

  async nearby(user:string,characterId:string) {
    await this.characters.owned(user,characterId);
    const position=this.world.positionForStorage(characterId);
    if(!position) return {items:[]};
    const points=await this.db.storagePoint.findMany({where:{active:true,type:'PERSONAL'},orderBy:{code:'asc'}});
    const result=[];
    for(const point of points) {
      if(Math.hypot(position.x-point.x,position.z-point.z)>point.interactionRadius) continue;
      const container=await this.db.storageContainer.upsert({
        where:{pointId_ownerCharacterId:{pointId:point.id,ownerCharacterId:characterId}},
        create:{pointId:point.id,ownerCharacterId:characterId},update:{},
      });
      result.push({id:container.id,code:point.code,name:point.name,x:point.x,y:point.y,z:point.z,
        interactionRadius:point.interactionRadius,capacitySlots:point.capacitySlots,capacityWeightGrams:point.capacityWeightGrams});
    }
    return {items:result};
  }

  async open(user:string,characterId:string,code:string) {
    await this.characters.owned(user,characterId);
    const position=this.world.positionForStorage(characterId);
    const point=await this.db.storagePoint.findUnique({where:{code,active:true}});
    if(!point||point.type!=='PERSONAL') throw new ConflictException('Armazenamento indisponível.');
    if(!position||Math.hypot(position.x-point.x,position.z-point.z)>point.interactionRadius)
      throw new ConflictException('Aproxime-se do armazenamento.');
    const container=await this.db.storageContainer.upsert({
      where:{pointId_ownerCharacterId:{pointId:point.id,ownerCharacterId:characterId}},
      create:{pointId:point.id,ownerCharacterId:characterId},update:{},
    });
    const [inventory,stored]=await Promise.all([
      this.db.inventory.findMany({where:{characterId,quantity:{gt:0}},include:{item:true},orderBy:{item:{name:'asc'}}}),
      this.db.storageItem.findMany({where:{containerId:container.id,quantity:{gt:0}},include:{item:true},orderBy:{item:{name:'asc'}}}),
    ]);
    const usedWeightGrams=stored.reduce((total,row)=>total+(row.item.unitWeightGrams??0)*row.quantity,0);
    return {id:container.id,code:point.code,name:point.name,capacitySlots:point.capacitySlots,capacityWeightGrams:point.capacityWeightGrams,
      usedSlots:stored.length,usedWeightGrams,
      inventory:inventory.map(row=>({code:row.item.code,name:row.item.name,description:row.item.description,category:row.item.category,
        iconKey:row.item.iconKey??'',quantity:row.quantity,unitWeightGrams:row.item.unitWeightGrams??0,
        storable:row.item.storable,equipped:row.equipped,stored:row.stored})),
      items:stored.map(row=>({code:row.item.code,name:row.item.name,description:row.item.description,category:row.item.category,
        iconKey:row.item.iconKey??'',quantity:row.quantity,unitWeightGrams:row.item.unitWeightGrams??0,storable:row.item.storable}))};
  }

  async history(user:string,characterId:string,code:string) {
    await this.characters.owned(user,characterId);
    const point=await this.db.storagePoint.findUnique({where:{code},select:{id:true}});
    if(!point) throw new ConflictException('Armazenamento indisponível.');
    const container=await this.db.storageContainer.findUnique({where:{pointId_ownerCharacterId:{pointId:point.id,ownerCharacterId:characterId}},select:{id:true}});
    if(!container) return {items:[]};
    const rows=await this.db.storageOperation.findMany({where:{containerId:container.id,actorCharacterId:characterId},
      include:{item:{select:{code:true,name:true}}},orderBy:{createdAt:'desc'},take:50});
    return {items:rows.map(row=>({operationId:row.operationId,action:row.action,itemCode:row.item.code,itemName:row.item.name,
      quantity:row.quantity,createdAt:row.createdAt.toISOString()}))};
  }

  async move(user:string,characterId:string,code:string,action:'DEPOSIT'|'WITHDRAW',input:StorageMoveInput):Promise<MoveResult> {
    await this.characters.owned(user,characterId);
    const canonical={user:user.toLowerCase(),characterId:characterId.toLowerCase(),code,action,itemCode:input.itemCode,quantity:input.quantity};
    const fingerprint=hash(canonical),position=this.world.positionForStorage(characterId);
    if(!position) throw new ConflictException('Entre novamente no mundo para acessar o armazenamento.');
    const point=this.db.storagePoint.findUnique({where:{code,active:true},select:{id:true,x:true,z:true,interactionRadius:true,type:true}});
    const found=await point;
    if(!found||found.type!=='PERSONAL'||Math.hypot(position.x-found.x,position.z-found.z)>found.interactionRadius)
      throw new ConflictException('Armazenamento fora do alcance ou indisponível.');
    const container=await this.db.storageContainer.upsert({
      where:{pointId_ownerCharacterId:{pointId:found.id,ownerCharacterId:characterId}},
      create:{pointId:found.id,ownerCharacterId:characterId},update:{},
    });
    return this.db.atomic(async tx=>{
      const old=await tx.storageOperation.findUnique({where:{operationId:input.operationId}});
      if(old) {
        if(old.requestHash!==fingerprint) throw new ConflictException('Identificador já utilizado em outra movimentação.');
        return old.result as unknown as MoveResult;
      }
      // Lock the personal container so competing deposits/withdrawals serialize.
      const locked=await tx.$queryRaw<{id:string;active:boolean;owner_character_id:string;point_id:string}[]>`
        SELECT c.id,c.active,c.owner_character_id,c.point_id FROM storage_containers c
        JOIN storage_points p ON p.id=c.point_id AND p.active
        WHERE c.id=${container.id}::uuid AND c.owner_character_id=${characterId}::uuid
          AND p.code=${code} AND p.type='PERSONAL' FOR UPDATE OF c,p`;
      if(!locked.length||!locked[0].active) throw new ConflictException('Acesso ao armazenamento negado.');
      const live=this.world.positionForStorage(characterId);
      if(!live||Math.hypot(live.x-found.x,live.z-found.z)>found.interactionRadius)
        throw new ConflictException('Aproxime-se do armazenamento.');
      const items=await tx.$queryRaw<{id:string;stack_limit:number;unit_weight_grams:number|null;storable:boolean;active:boolean}[]>`
        SELECT id,stack_limit,unit_weight_grams,storable,active FROM items WHERE code=${input.itemCode} FOR SHARE`;
      const item=items[0];
      if(!item||!item.active||!item.storable) throw new ConflictException('Item não pode ser armazenado.');
      const existingStorage=await tx.$queryRaw<{id:string;quantity:number}[]>`
        SELECT id,quantity FROM storage_items WHERE container_id=${container.id}::uuid AND item_id=${item.id}::uuid FOR UPDATE`;
      const storedQuantity=existingStorage[0]?.quantity??0;
      const capacity=await tx.$queryRaw<{capacity_slots:number;capacity_weight_grams:number;used_slots:number;used_weight_grams:number}[]>`
        SELECT p.capacity_slots,p.capacity_weight_grams,
          (SELECT COUNT(*)::int FROM storage_items si WHERE si.container_id=c.id AND si.quantity>0) AS used_slots,
          (SELECT COALESCE(SUM(si.quantity*COALESCE(i.unit_weight_grams,0)),0)::int FROM storage_items si JOIN items i ON i.id=si.item_id WHERE si.container_id=c.id) AS used_weight_grams
        FROM storage_containers c JOIN storage_points p ON p.id=c.point_id WHERE c.id=${container.id}::uuid`;
      if(!capacity.length) throw new ConflictException('Armazenamento indisponível.');
      const cap=capacity[0];
      const inventory=await tx.$queryRaw<{id:string;quantity:number;equipped:boolean}[]>`
        SELECT id,quantity,equipped FROM inventory WHERE character_id=${characterId}::uuid AND item_id=${item.id}::uuid FOR UPDATE`;
      if(action==='DEPOSIT') {
        if(!inventory[0]||inventory[0].equipped||inventory[0].quantity<input.quantity) throw new ConflictException('Quantidade disponível insuficiente ou item equipado.');
        if(storedQuantity+input.quantity>item.stack_limit) throw new ConflictException('Limite de empilhamento do armazenamento excedido.');
        const extraWeight=input.quantity*(item.unit_weight_grams??0);
        if(cap.used_slots+(storedQuantity?0:1)>cap.capacity_slots||cap.used_weight_grams+extraWeight>cap.capacity_weight_grams)
          throw new ConflictException('Capacidade do armazenamento excedida.');
        if(inventory[0].quantity===input.quantity) await tx.inventory.delete({where:{id:inventory[0].id}});
        else await tx.inventory.update({where:{id:inventory[0].id},data:{quantity:{decrement:input.quantity}}});
        if(existingStorage[0]) await tx.storageItem.update({where:{id:existingStorage[0].id},data:{quantity:{increment:input.quantity}}});
        else await tx.storageItem.create({data:{containerId:container.id,itemId:item.id,quantity:input.quantity}});
      } else {
        if(storedQuantity<input.quantity) throw new ConflictException('Quantidade armazenada insuficiente.');
        if(inventory[0]?.equipped) throw new ConflictException('Desequipe o item antes de retirá-lo do armazenamento.');
        if((inventory[0]?.quantity??0)+input.quantity>item.stack_limit) throw new ConflictException('Limite de empilhamento do inventário excedido.');
        if(storedQuantity===input.quantity) await tx.storageItem.delete({where:{id:existingStorage[0].id}});
        else await tx.storageItem.update({where:{id:existingStorage[0].id},data:{quantity:{decrement:input.quantity}}});
        if(inventory[0]) await tx.inventory.update({where:{id:inventory[0].id},data:{quantity:{increment:input.quantity}}});
        else await tx.inventory.create({data:{characterId,itemId:item.id,quantity:input.quantity}});
      }
      const newInventoryQuantity=(inventory[0]?.quantity??0)+(action==='WITHDRAW'?input.quantity:-input.quantity);
      const newStorageQuantity=storedQuantity+(action==='DEPOSIT'?input.quantity:-input.quantity);
      const usedSlots=cap.used_slots+(storedQuantity===0&&action==='DEPOSIT'?1:0)-(storedQuantity===input.quantity&&action==='WITHDRAW'?1:0);
      const usedWeightGrams=cap.used_weight_grams+(action==='DEPOSIT'?1:-1)*input.quantity*(item.unit_weight_grams??0);
      const result:MoveResult={operationId:input.operationId,action,itemCode:input.itemCode,quantity:input.quantity,
        inventoryQuantity:newInventoryQuantity,storageQuantity:newStorageQuantity,usedSlots,capacitySlots:cap.capacity_slots,
        usedWeightGrams,capacityWeightGrams:cap.capacity_weight_grams};
      await tx.storageOperation.create({data:{operationId:input.operationId,requestHash:fingerprint,containerId:container.id,
        actorCharacterId:characterId,itemId:item.id,action,quantity:input.quantity,result:result as any}});
      return result;
    });
  }
}

@Controller('characters/:characterId/storage')
@UseGuards(AccessGuard)
class StorageController {
  constructor(private readonly storage:PersonalStorage) {}
  @Get('nearby') nearby(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string) { return this.storage.nearby(user,id); }
  @Get(':code/history') history(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Param('code') code:string) { return this.storage.history(user,id,code); }
  @Get(':code') open(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Param('code') code:string) { return this.storage.open(user,id,code); }
  @Post(':code/deposit') deposit(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Param('code') code:string,@Body() input:StorageMoveInput) { return this.storage.move(user,id,code,'DEPOSIT',input); }
  @Post(':code/withdraw') withdraw(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Param('code') code:string,@Body() input:StorageMoveInput) { return this.storage.move(user,id,code,'WITHDRAW',input); }
}

@Module({imports:[AuthModule,CharactersModule,WorldModule],providers:[PersonalStorage],controllers:[StorageController]})
export class StorageModule {}
