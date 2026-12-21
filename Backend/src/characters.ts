import {
  Body, ConflictException, Controller, Delete, Get, HttpCode, Injectable, Module,
  NotFoundException, Param, ParseUUIDPipe, Patch, Post, UseGuards,
} from '@nestjs/common';
import { Type } from 'class-transformer';
import { IsUUID, IsDefined, IsInt, IsObject, IsString, Length, Matches, Max, Min, ValidateNested } from 'class-validator';
import { Prisma } from '@prisma/client';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Database } from './database';
import { CharacterHealthController, HealthService } from './health';
import { DiceController, DiceService } from './dice';
import { World } from './world';
import { DropsModule } from './drops';

class Appearance {
  @IsInt() @Min(0) @Max(31) body!: number;
  @IsInt() @Min(0) @Max(31) hair!: number;
  @IsString() @Matches(/^#[0-9a-fA-F]{6}$/) outfitColor!: string;
}
class AppearanceInput {
  @IsDefined() @IsObject() @ValidateNested() @Type(() => Appearance) appearance!: Appearance;
}
class EditInput extends AppearanceInput {
  @IsInt() @Min(0) @Max(2147483646) appearanceVersion!: number;
}
class CharacterInput extends AppearanceInput {
  @IsUUID('4') requestId!: string;
  @IsString() @Length(2, 32) @Matches(/^[\p{L}\p{N}]+(?:[ '-][\p{L}\p{N}]+)*$/u) name!: string;
}

const characterFields = { id: true, name: true, appearance: true, appearanceVersion: true, hp: true, maxHp: true, hpVersion: true, level: true, reputation: true, createdAt: true, updatedAt: true } as const;

@Injectable()
export class Characters {
  constructor(private readonly db: Database) {}

  list(userId: string) {
    return this.db.character.findMany({ where: { userId }, orderBy: { slot: 'asc' }, select: characterFields });
  }

  async owned(userId: string, id: string, tx: Prisma.TransactionClient = this.db) {
    const character = await tx.character.findUnique({ where: { id, userId } });
    if (!character) throw new NotFoundException('Personagem não encontrado.');
    return character;
  }

  async get(userId: string, id: string) {
    const character = await this.db.character.findUnique({ where: { id, userId }, select: characterFields });
    if (!character) throw new NotFoundException('Personagem não encontrado.');
    return character;
  }

  async create(userId: string, input: CharacterInput) {
    try {
      return await this.db.$transaction(async tx => {
        await tx.$queryRaw`SELECT id FROM users WHERE id = ${userId}::uuid FOR UPDATE`;
        const { requestId, name, appearance } = input;
        const payload = JSON.stringify([name, appearance.body, appearance.hair, appearance.outfitColor]);
        const receipt = await tx.characterCreation.findUnique({ where: { userId_requestId: { userId, requestId } } });
        if (receipt) {
          if (receipt.payload !== payload) throw new ConflictException('Pedido reutilizado com dados diferentes.');
          const saved = await tx.character.findUnique({ where: { id: receipt.characterId, userId }, select: characterFields });
          if (!saved) throw new ConflictException('Personagem removido.');
          return saved;
        }
        const existing = await tx.character.findMany({ where: { userId }, select: { slot: true } });
        const slot = [1, 2, 3].find(candidate => !existing.some(character => character.slot === candidate));
        if (!slot) throw new ConflictException('Limite de três personagens atingido.');
        const created = await tx.character.create({
          data: { userId, slot, name: input.name, appearance: { ...input.appearance } },
          select: characterFields,
        });
        await tx.characterCreation.create({ data: { userId, requestId, characterId: created.id, payload } });
        return created;
      }, { isolationLevel: 'ReadCommitted' });
    } catch (error) {
      if (error instanceof Prisma.PrismaClientKnownRequestError && error.code === 'P2002') {
        throw new ConflictException('Slot ocupado. Atualize a lista e tente novamente.');
      }
      throw error;
    }
  }

  async appearance(userId: string, id: string, input: EditInput) {
    try {
      return await this.db.character.update({
        where: { id, userId, appearanceVersion: input.appearanceVersion }, data: { appearanceVersion: { increment: 1 }, appearance: { ...input.appearance } }, select: characterFields,
      });
    } catch (error) {
      if (error instanceof Prisma.PrismaClientKnownRequestError && error.code === 'P2025') {
        if (await this.db.character.count({ where: { id, userId } }))
          throw new ConflictException('Aparencia alterada. Recarregue o personagem.');
        throw new NotFoundException('Personagem não encontrado.');
      }
      throw error;
    }
  }

  select(userId: string, id: string) {
    return this.db.atomic(async tx => {
      await this.owned(userId, id, tx);
      await tx.user.update({ where: { id: userId }, data: { selectedCharacterId: id } });
      return this.getSelected(tx, id, userId);
    });
  }

  private getSelected(tx: Prisma.TransactionClient, id: string, userId: string) {
    return tx.character.findUniqueOrThrow({ where: { id, userId }, select: characterFields });
  }

  async remove(userId: string, id: string) {
    await this.db.$transaction(async tx => {
      await tx.$queryRaw`SELECT id FROM users WHERE id=${userId}::uuid FOR UPDATE`;
      const [account] = await tx.$queryRaw<{ balance: bigint }[]>`
        SELECT a.balance FROM bank_accounts a JOIN characters c ON c.id=a.character_id
        WHERE c.id=${id}::uuid AND c.user_id=${userId}::uuid FOR UPDATE OF a`;
      if (!account) throw new NotFoundException('Personagem não encontrado.');
      if (account.balance > 0n) throw new ConflictException('Transfira todo o saldo do BB antes de excluir o personagem.');
      await tx.character.delete({ where: { id, userId } });
    });
  }
}

@Controller('characters') @UseGuards(AccessGuard)
class CharactersController {
  constructor(private readonly characters: Characters, private readonly world: World) {}

  @Get() list(@UserId() user: string) { return this.characters.list(user); }
  @Post() create(@UserId() user: string, @Body() input: CharacterInput) { return this.characters.create(user, input); }
  @Get(':id') get(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string) { return this.characters.get(user, id); }
  @Patch(':id') patch(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string, @Body() input: EditInput) {
    return this.characters.appearance(user, id, input);
  }
  @Post(':id/select') @HttpCode(200)
  async select(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string) {
    const character = await this.characters.select(user, id);
    this.world.selected(user, character.id);
    return character;
  }
  @Delete(':id') @HttpCode(204)
  async remove(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string) {
    await this.characters.remove(user, id);
    this.world.deleted(id);
  }
}

@Module({ imports: [AuthModule, DropsModule], providers: [Characters, DiceService, HealthService], controllers: [CharactersController, DiceController, CharacterHealthController], exports: [Characters, DiceService, HealthService] })
export class CharactersModule {}
