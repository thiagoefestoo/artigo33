import { Body, ConflictException, Controller, Get, Injectable, Module, Param, ParseUUIDPipe, Post, UseGuards } from '@nestjs/common';
import { Inventory as InventoryRecord, Prisma } from '@prisma/client';
import { IsIn, IsInt, IsString, MaxLength, Min, isUUID } from 'class-validator';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';
import { World } from './world';
import { OperationRejection, Operations } from './operations';

export type GrantInput = { itemId: string; quantity: number };

class LoadoutCommand {
  @IsIn(['sync', 'equip', 'unequip', 'store', 'retrieve'])
  action!: 'sync' | 'equip' | 'unequip' | 'store' | 'retrieve';
  @IsString() @MaxLength(96) key!: string;
  @IsInt() @Min(0) revision!: number;
}

const starter = 'test.44c.pistol_compact_east';

export function validateGrant({ itemId, quantity }: GrantInput) {
  if (typeof itemId !== 'string' || !isUUID(itemId) ||
      !Number.isInteger(quantity) || quantity < 1 || quantity > 2147483647) {
    throw new RangeError('Item ou quantidade inválida.');
  }
}

@Injectable()
export class Inventory {
  constructor(private readonly db: Database, private readonly characters: Characters, private readonly operations: Operations) {}

  list(user: string, id: string) {
    return this.db.$transaction(async tx => {
      await this.characters.owned(user, id, tx);
      return tx.inventory.findMany({ where: { characterId: id }, include: { item: true }, orderBy: { itemId: 'asc' } });
    });
  }

  async catalog() {
    const definitions = await this.db.item.findMany({
      where: { active: true },
      orderBy: { code: 'asc' },
      select: {
        id: true, code: true, assetKey: true, name: true, description: true,
        category: true, subcategory: true, iconKey: true, prefabKey: true,
        unitWeightGrams: true, stackLimit: true, rarity: true, equipmentSlot: true,
        maxDurability: true, usable: true, equippable: true, storable: true,
        droppable: true, discardable: true, transferable: true, tradable: true,
        referencePriceCents: true, active: true, metadata: true, definitionVersion: true,
      },
    });
    return definitions.map(({ metadata, unitWeightGrams, maxDurability, referencePriceCents, ...definition }) => ({
      ...definition,
      hasUnitWeightGrams: unitWeightGrams !== null,
      unitWeightGrams: unitWeightGrams ?? 0,
      hasMaxDurability: maxDurability !== null,
      maxDurability: maxDurability ?? 0,
      hasReferencePrice: referencePriceCents !== null,
      referencePriceCents: referencePriceCents ?? 0,
      metadataJson: JSON.stringify(metadata ?? {}),
    }));
  }

  loadout(user: string, id: string, command: LoadoutCommand) {
    return this.db.atomic(async tx => {
      // Serialize changes across concurrent sessions, including the first admission.
      const rows = await tx.$queryRaw<{ revision: number }[]>`
        SELECT c.loadout_revision AS revision FROM characters c
        JOIN users u ON u.id=c.user_id AND u.selected_character_id=c.id
        WHERE c.id=${id}::uuid AND c.user_id=${user}::uuid FOR UPDATE OF c FOR SHARE OF u`;
      if (!rows.length) throw new ConflictException('Selecione o personagem novamente.');
      let revision = rows[0].revision;
      if (!revision) {
        const pistol = await tx.item.findUniqueOrThrow({ where: { assetKey: starter } });
        await tx.inventory.upsert({
          where: { characterId_itemId: { characterId: id, itemId: pistol.id } },
          create: { characterId: id, itemId: pistol.id, quantity: 1 }, update: {},
        });
        revision = 1;
      }
      const { action, key } = command;
      let accepted = action === 'sync';
      if (!accepted && revision === command.revision) {
        const slot = await tx.inventory.findFirst({
          where: { characterId: id, quantity: { gt: 0 }, item: { assetKey: key } },
          include: { item: true },
        });
        if (slot) {
          accepted = action === 'equip' ? slot.item.equippable && !slot.stored && !slot.equipped :
            action === 'unequip' ? slot.equipped :
            action === 'store' ? !slot.equipped && !slot.stored : slot.stored;
          if (accepted) {
            if (action === 'equip') await tx.inventory.updateMany({
              where: { characterId: id, equipped: true }, data: { equipped: false },
            });
            await tx.inventory.update({ where: { id: slot.id },
              data: { equipped: action === 'equip', stored: action === 'store' } });
            revision++;
          }
        }
      }
      if (rows[0].revision !== revision)
        await tx.character.update({ where: { id }, data: { loadoutRevision: revision } });
      const inventory = await tx.inventory.findMany({
        where: { characterId: id, item: { assetKey: { not: null } } }, include: { item: true },
      });
      const items = inventory.map(s => ({
        key: s.item.assetKey, count: s.quantity, stored: s.stored, equipped: s.equipped,
      }));
      const minutes = Number(process.env.WORLD_DAY_MINUTES);
      const dayMinutes = Number.isFinite(minutes) && minutes >= .1 ? minutes : 60;
      const epoch = Date.parse(process.env.WORLD_EPOCH_UTC || '2026-12-19T00:00:00Z');
      const gameSeconds = 8 * 3600 + Math.max(0, Date.now() - (Number.isFinite(epoch) ? epoch : Date.UTC(2026, 11, 19))) * 1.44 / dayMinutes;
      return { accepted, revision, items, gameSeconds, dayMinutes };
    });
  }

  acquire(user: string, id: string, itemId: string, quantity: number, operationId: string) {
    return this.operations.submit({
      accountId: user, characterId: id, source: 'internal', intentId: operationId,
      kind: 'INVENTORY_GRANT', payload: { itemId: typeof itemId === 'string' ? itemId.toLowerCase() : itemId, quantity },
    }, snapshot => {
      const result = snapshot as Omit<InventoryRecord, 'createdAt' | 'updatedAt'> & { createdAt: string; updatedAt: string };
      return { ...result, createdAt: new Date(result.createdAt), updatedAt: new Date(result.updatedAt) };
    });
  }

  async acquireInTransaction(tx: Prisma.TransactionClient, id: string, { itemId, quantity }: GrantInput) {
    const items = await tx.$queryRaw<{ id: string; stack_limit: number }[]>`
      SELECT id, stack_limit FROM public.items WHERE id = ${itemId}::uuid AND active FOR KEY SHARE
    `;
    if (!items.length) throw new OperationRejection('ITEM_NOT_FOUND', 404, 'Item não encontrado.');
    const where = { characterId_itemId: { characterId: id, itemId } };
    const current = await tx.inventory.findUnique({ where, select: { quantity: true } });
    if ((current?.quantity ?? 0) + quantity > items[0].stack_limit) {
      throw new OperationRejection('STACK_LIMIT_EXCEEDED', 409, 'Limite de empilhamento excedido.');
    }
    return tx.inventory.upsert({
      where, create: { characterId: id, itemId, quantity },
      update: { quantity: { increment: quantity } },
    });
  }
}

@Controller('inventory') @UseGuards(AccessGuard)
class InventoryController {
  constructor(private readonly inventory: Inventory, private readonly world: World) {}

  @Get('catalog')
  catalog() { return this.inventory.catalog(); }

  @Post(':characterId/loadout')
  async loadout(@UserId() user: string, @Param('characterId', ParseUUIDPipe) id: string, @Body() input: LoadoutCommand) {
    const state = await this.inventory.loadout(user, id, input);
    this.world.loadout(id, state.revision, state.items.some(i => i.key === starter && i.equipped && !i.stored && i.count > 0));
    return state;
  }

  @Get(':characterId')
  get(@UserId() user: string, @Param('characterId', ParseUUIDPipe) id: string) { return this.inventory.list(user, id); }
}

@Module({ imports: [AuthModule, CharactersModule], providers: [Inventory], controllers: [InventoryController], exports: [Inventory] })
export class InventoryModule {}
