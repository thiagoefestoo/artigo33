import { Controller, Get, Injectable, Module, Param, ParseUUIDPipe, UseGuards } from '@nestjs/common';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Characters, CharactersModule } from './characters';
import { Database } from './database';

@Injectable()
export class Inventory {
  constructor(private readonly db: Database, private readonly characters: Characters) {}

  list(user: string, id: string) {
    return this.db.$transaction(async tx => {
      await this.characters.owned(user, id, tx);
      return tx.inventory.findMany({ where: { characterId: id }, include: { item: true }, orderBy: { itemId: 'asc' } });
    });
  }

  acquire(user: string, id: string, itemId: string, quantity: number) {
    if (!Number.isInteger(quantity) || quantity < 1 || quantity > 2147483647) throw new RangeError('Quantidade inválida.');
    return this.db.atomic(async tx => {
      await this.characters.owned(user, id, tx);
      return tx.inventory.upsert({
        where: { characterId_itemId: { characterId: id, itemId } },
        create: { characterId: id, itemId, quantity },
        update: { quantity: { increment: quantity } },
      });
    });
  }
}

@Controller('inventory') @UseGuards(AccessGuard)
class InventoryController {
  constructor(private readonly inventory: Inventory) {}

  @Get(':characterId')
  get(@UserId() user: string, @Param('characterId', ParseUUIDPipe) id: string) { return this.inventory.list(user, id); }
}

@Module({ imports: [AuthModule, CharactersModule], providers: [Inventory], controllers: [InventoryController], exports: [Inventory] })
export class InventoryModule {}
