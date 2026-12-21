import { Body, ConflictException, Controller, Get, Injectable, Module, Param, ParseUUIDPipe, Post, UseGuards } from '@nestjs/common';
import { IsInt, IsString, IsUUID, Length, Max, Min } from 'class-validator';
import { Prisma } from '@prisma/client';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';
import { OperationRejection, Operations, OperationsModule } from './operations';
import { World, WorldModule } from './world';

class TradeInput {
  @IsUUID('4') requestId!: string;
  @IsString() @Length(2, 64) storeCode!: string;
  @IsString() @Length(1, 96) itemCode!: string;
  @IsInt() @Min(1) @Max(10000) quantity!: number;
}
type Trade = { storeCode:string; itemCode:string; quantity:number };
type Direction = 'BUY' | 'SELL';
const validTrade = (value:Trade) => {
  if (!value || typeof value.storeCode !== 'string' || !/^[a-z0-9][a-z0-9._-]{1,63}$/.test(value.storeCode) ||
      typeof value.itemCode !== 'string' || !/^[a-z0-9][a-z0-9._-]{0,95}$/.test(value.itemCode) ||
      !Number.isSafeInteger(value.quantity) || value.quantity < 1 || value.quantity > 10000)
    throw new RangeError('Pedido comercial inválido.');
};
const protectedItem = (item:{ code:string; category:string; metadata:Prisma.JsonValue }) => {
  const metadata = item.metadata && typeof item.metadata === 'object' && !Array.isArray(item.metadata)
    ? item.metadata as Record<string,unknown> : {};
  return ['document','key'].includes(item.category.toLowerCase()) ||
    ['smartphone.default','phone.standard','personal_document'].includes(item.code.toLowerCase()) ||
    metadata.bound === true || metadata.essential === true || metadata.protectedOnDeath === true || metadata.qaOnly === true;
};

@Injectable()
export class StoresService {
  constructor(private readonly db:Database, private readonly world:World, private readonly operations:Operations,
              private readonly characters:Characters) {}

  onModuleInit() {
    for (const [kind,direction] of [['STORE_PURCHASE','BUY'],['STORE_SELL','SELL']] as const) {
      this.operations.addHandler(kind, {
        validate: value => validTrade(value as unknown as Trade),
        apply: (tx, operation) => this.applyTrade(tx,operation.id,operation.accountId,operation.characterId,
          direction,operation.payload as unknown as Trade),
      });
    }
  }

  async nearby(user:string, characterId:string) {
    await this.characters.owned(user,characterId);
    const position=this.world.positionForStore(characterId);
    if (!position) throw new ConflictException('Entre novamente no mundo para consultar lojas.');
    const rows=await this.db.store.findMany({where:{active:true},include:{products:{where:{enabled:true,item:{active:true}},include:{item:true}}},orderBy:{code:'asc'}});
    return rows.filter(store=>Math.hypot(position.x-store.x,position.z-store.z)<=store.interactionRadius)
      .map(store=>this.publicStore(store));
  }

  async catalog(user:string, characterId:string, code:string) {
    await this.characters.owned(user,characterId);
    const position=this.world.positionForStore(characterId);
    const store=await this.db.store.findUnique({where:{code,active:true},include:{products:{where:{enabled:true,item:{active:true}},include:{item:true},orderBy:{item:{name:'asc'}}}}});
    if (!store) throw new ConflictException('Estabelecimento indisponível.');
    if (!position || Math.hypot(position.x-store.x,position.z-store.z)>store.interactionRadius)
      throw new ConflictException('Aproxime-se do estabelecimento.');
    const character=await this.characters.owned(user,characterId);
    const inventory=await this.db.inventory.findMany({where:{characterId},include:{item:true}});
    const owned=new Map(inventory.map(slot=>[slot.item.code,slot]));
    const result=this.publicStore(store);
    result.products=result.products.map((product:any)=>{
      const slot=owned.get(product.code);
      return {...product,ownedQuantity:slot?.quantity??0,ownedEquipped:slot?.equipped??false,ownedStored:slot?.stored??false,
        canSell:product.canSell&&product.tradable&&!protectedItem({code:product.code,category:product.category,metadata:JSON.parse(product.metadataJson)})};
    });
    return {...result,balance:character.money};
  }

  async trade(user:string, characterId:string, direction:Direction, input:TradeInput) {
    validTrade(input);
    await this.characters.owned(user,characterId);
    const position=this.world.positionForStore(characterId);
    if (!position) throw new ConflictException('Entre novamente no mundo para negociar.');
    const store=await this.db.store.findUnique({where:{code:input.storeCode,active:true},select:{x:true,z:true,interactionRadius:true}});
    if (!store || Math.hypot(position.x-store.x,position.z-store.z)>store.interactionRadius)
      throw new ConflictException('Aproxime-se do estabelecimento.');
    return this.operations.submit({accountId:user,characterId,source:'store',intentId:input.requestId,
      kind:direction==='BUY'?'STORE_PURCHASE':'STORE_SELL',
      payload:{storeCode:input.storeCode,itemCode:input.itemCode,quantity:input.quantity}},value=>value);
  }

  private publicStore(store:any) {
    return {id:store.id,code:store.code,name:store.name,description:store.description,category:store.category,
      x:store.x,y:store.y,z:store.z,interactionRadius:store.interactionRadius,configurationVersion:store.configurationVersion,
      products:store.products.map((product:any)=>({code:product.item.code,name:product.item.name,description:product.item.description,
        category:product.item.category,iconKey:product.item.iconKey??'',assetKey:product.item.assetKey??'',
        buyPriceReais:product.buyPriceReais??0,sellPriceReais:product.sellPriceReais??0,
        canBuy:product.buyPriceReais!==null,canSell:product.sellPriceReais!==null,stock:product.stock??-1,
        maxBuyQuantity:product.maxBuyQuantity,maxSellQuantity:product.maxSellQuantity,stackLimit:product.item.stackLimit,
        tradable:product.item.tradable,metadataJson:JSON.stringify(product.item.metadata??{})}))};
  }

  private async applyTrade(tx:Prisma.TransactionClient,operationId:string,user:string,characterId:string,
                           direction:Direction,input:Trade) {
    validTrade(input);
    const rows=await tx.$queryRaw<{product_id:string;store_id:string;item_id:string;buy_price_reais:number|null;
      sell_price_reais:number|null;stock:number|null;max_buy_quantity:number;max_sell_quantity:number;
      arbitrage_approved:boolean;quantity:number|null;equipped:boolean|null;stored:boolean|null;
      stack_limit:number;tradable:boolean;active:boolean;code:string;category:string;metadata:Prisma.JsonValue;
      x:number;z:number;interaction_radius:number;store_active:boolean}[]>`
      SELECT p.id AS product_id,p.store_id,p.item_id,p.buy_price_reais,p.sell_price_reais,p.stock,
        p.max_buy_quantity,p.max_sell_quantity,p.arbitrage_approved,i.stack_limit,i.tradable,i.active,i.code,i.category,i.metadata,
        s.x,s.z,s.interaction_radius,s.active AS store_active,inv.quantity,inv.equipped,inv.stored
      FROM public.store_products p JOIN public.stores s ON s.id=p.store_id
      JOIN public.items i ON i.id=p.item_id
      LEFT JOIN public.inventory inv ON inv.character_id=${characterId}::uuid AND inv.item_id=i.id
      WHERE s.code=${input.storeCode} AND i.code=${input.itemCode} AND p.enabled AND i.active
      FOR UPDATE OF p, s, i`;
    const row=rows[0];
    if (!row || !row.store_active) throw new OperationRejection('PRODUCT_UNAVAILABLE',409,'Produto indisponível.');
    const position=this.world.positionForStore(characterId);
    if (!position || Math.hypot(position.x-row.x,position.z-row.z)>row.interaction_radius)
      throw new OperationRejection('TOO_FAR',409,'Aproxime-se do estabelecimento.');
    if (direction==='BUY') {
      const price=row.buy_price_reais;
      if (price===null) throw new OperationRejection('NOT_FOR_SALE',409,'Este item não está à venda.');
      if (input.quantity>row.max_buy_quantity) throw new OperationRejection('QUANTITY_LIMIT',409,'Quantidade acima do limite da loja.');
      if (row.stock!==null && input.quantity>row.stock) throw new OperationRejection('OUT_OF_STOCK',409,'Estoque insuficiente.');
      if ((row.quantity??0)+input.quantity>row.stack_limit) throw new OperationRejection('STACK_LIMIT_EXCEEDED',409,'Limite de empilhamento excedido.');
      const total=price*input.quantity;
      if (!Number.isSafeInteger(total) || total<1 || total>2147483647) throw new OperationRejection('INVALID_TOTAL',409,'Valor total inválido.');
      const character=await tx.character.findUniqueOrThrow({where:{id:characterId,userId:user},select:{money:true}});
      if (character.money<total) throw new OperationRejection('INSUFFICIENT_FUNDS',409,'Saldo em mãos insuficiente.');
      const balance=character.money-total;
      await tx.character.update({where:{id:characterId},data:{money:balance}});
      await tx.transaction.create({data:{characterId,amount:total,transactionType:'DEBIT',description:`Compra: ${row.code}`.slice(0,160)}});
      const inv=await tx.inventory.upsert({where:{characterId_itemId:{characterId,itemId:row.item_id}},
        create:{characterId,itemId:row.item_id,quantity:input.quantity},update:{quantity:{increment:input.quantity}}});
      const stock=row.stock===null?null:row.stock-input.quantity;
      if (stock!==null) await tx.storeProduct.update({where:{id:row.product_id},data:{stock}});
      const result={direction,storeCode:input.storeCode,itemCode:row.code,quantity:input.quantity,unitPriceReais:price,
        totalReais:total,balance,inventoryQuantity:inv.quantity,stock:stock??-1};
      await tx.storeOperation.create({data:{operationId,characterId,storeId:row.store_id,storeProductId:row.product_id,
        itemId:row.item_id,direction,quantity:input.quantity,unitPriceReais:price,totalReais:total,balanceAfter:balance,
        stockAfter:stock,inventoryAfter:inv.quantity}});
      return result;
    }
    const price=row.sell_price_reais;
    if (price===null) throw new OperationRejection('NOT_ACCEPTED',409,'A loja não compra este item.');
    if (!row.tradable || protectedItem(row) || row.equipped || row.stored || (row.quantity??0)<input.quantity)
      throw new OperationRejection('ITEM_NOT_ELIGIBLE',409,'Este item não pode ser vendido nessa condição.');
    if (input.quantity>row.max_sell_quantity) throw new OperationRejection('QUANTITY_LIMIT',409,'Quantidade acima do limite da loja.');
    if (!row.arbitrage_approved && row.buy_price_reais!==null && price>row.buy_price_reais)
      throw new OperationRejection('ARBITRAGE_CONFIGURATION',409,'Configuração de preço requer aprovação explícita.');
    const total=price*input.quantity;
    if (!Number.isSafeInteger(total) || total<1 || total>2147483647) throw new OperationRejection('INVALID_TOTAL',409,'Valor total inválido.');
    const character=await tx.character.findUniqueOrThrow({where:{id:characterId,userId:user},select:{money:true}});
    if (character.money+total>2147483647) throw new OperationRejection('BALANCE_OUT_OF_RANGE',409,'Saldo fora do limite permitido.');
    const balance=character.money+total, remaining=row.quantity!-input.quantity;
    await tx.character.update({where:{id:characterId},data:{money:balance}});
    await tx.transaction.create({data:{characterId,amount:total,transactionType:'CREDIT',description:`Venda: ${row.code}`.slice(0,160)}});
    if (remaining===0) await tx.inventory.deleteMany({where:{characterId,itemId:row.item_id,equipped:false,stored:false}});
    else await tx.inventory.update({where:{characterId_itemId:{characterId,itemId:row.item_id}},data:{quantity:remaining}});
    const stock=row.stock===null?null:row.stock+input.quantity;
    if (stock!==null) await tx.storeProduct.update({where:{id:row.product_id},data:{stock}});
    const result={direction,storeCode:input.storeCode,itemCode:row.code,quantity:input.quantity,unitPriceReais:price,
      totalReais:total,balance,inventoryQuantity:remaining,stock:stock??-1};
    await tx.storeOperation.create({data:{operationId,characterId,storeId:row.store_id,storeProductId:row.product_id,
      itemId:row.item_id,direction,quantity:input.quantity,unitPriceReais:price,totalReais:total,balanceAfter:balance,
      stockAfter:stock,inventoryAfter:remaining}});
    return result;
  }
}

@Controller('characters/:characterId/stores')
@UseGuards(AccessGuard)
class StoresController {
  constructor(private readonly stores:StoresService) {}
  @Get('nearby') nearby(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string) { return this.stores.nearby(user,id); }
  @Get(':code') catalog(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Param('code') code:string) {
    return this.stores.catalog(user,id,code);
  }
  @Post(':code/purchase') purchase(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Param('code') code:string,@Body() input:TradeInput) {
    return this.stores.trade(user,id,'BUY',{...input,storeCode:code});
  }
  @Post(':code/sell') sell(@UserId() user:string,@Param('characterId',ParseUUIDPipe) id:string,@Param('code') code:string,@Body() input:TradeInput) {
    return this.stores.trade(user,id,'SELL',{...input,storeCode:code});
  }
}

@Module({imports:[AuthModule,CharactersModule,OperationsModule,WorldModule],providers:[StoresService],controllers:[StoresController],exports:[StoresService]})
export class StoresModule {}
