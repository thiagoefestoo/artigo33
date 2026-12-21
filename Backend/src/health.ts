import {
  Body, ConflictException, Controller, ForbiddenException, Headers, Injectable,
  NotFoundException, Param, ParseUUIDPipe, Post, UnauthorizedException,
} from '@nestjs/common';
import { IsInt, IsUUID, isUUID, Max, Min } from 'class-validator';
import { Auth } from './auth';
import { Database } from './database';
import { World } from './world';
import { DropsService } from './drops';

const fields = { hp: true, maxHp: true, hpVersion: true } as const;
type Actor = Awaited<ReturnType<Auth['worldIdentity']>>;
class RespawnInput {
  @IsUUID('4') requestId!: string;
  @IsInt() @Min(0) @Max(2147483647) hpVersion!: number;
}

@Injectable()
export class HealthService {
  constructor(private readonly db: Database, private readonly world: World, private readonly drops: DropsService) {}

  // Internal only. The server rule producing an effect owns its amount and event ID.
  damage(characterId: string, eventId: string, amount: number) {
    return this.apply(characterId, eventId, 'damage', amount);
  }

  heal(characterId: string, eventId: string, amount: number) {
    return this.apply(characterId, eventId, 'heal', amount);
  }

  respawn(actor: Actor, input: RespawnInput) {
    return this.apply(actor.id, input.requestId, 'respawn', input.hpVersion, actor);
  }

  private async apply(characterId: string, requestId: string, kind: 'damage' | 'heal' | 'respawn',
                      argument: number, actor?: Actor) {
    if (!isUUID(requestId, '4') || !Number.isInteger(argument) || argument > 2147483647 ||
        argument < (kind === 'respawn' ? 0 : 1)) throw new RangeError('Invalid health event');
    const position = kind === 'damage' ? this.world.positionForDeath(characterId) : null;
    let createdDrops = false;
    const result = await this.db.$transaction(async tx => {
      if (actor) {
        const owner = await tx.$queryRaw<{ id: string }[]>`
          SELECT id FROM users WHERE id = ${actor.account}::uuid
          AND selected_character_id = ${characterId}::uuid FOR UPDATE`;
        if (!owner.length || !this.world.connected(characterId, actor.session)) throw new ForbiddenException();
      }
      const [current] = await tx.$queryRaw<{ hp: number; maxHp: number; hpVersion: number }[]>`
        SELECT hp, max_hp AS "maxHp", hp_version AS "hpVersion"
        FROM characters WHERE id = ${characterId}::uuid FOR UPDATE`;
      if (!current) throw new NotFoundException();
      const previous = await tx.healthEvent.findUnique({
        where: { characterId_requestId: { characterId, requestId } },
      });
      if (previous) {
        if (previous.kind !== kind || previous.argument !== argument) throw new ConflictException();
        return { hp: previous.hp, maxHp: previous.maxHp, hpVersion: previous.hpVersion };
      }
      if (kind === 'respawn' && (current.hp !== 0 || current.hpVersion !== argument))
        throw new ConflictException('Renascimento indisponível.');
      // A heal cannot substitute for a manual respawn. Record even a no-op for safe retries.
      const hp = kind === 'respawn' ? current.maxHp :
        kind === 'damage' ? Math.max(0, current.hp - argument) :
        current.hp === 0 ? 0 : Math.min(current.maxHp, current.hp + argument);
      const saved = hp === current.hp ? current : await tx.character.update({
        where: { id: characterId }, data: { hp, hpVersion: { increment: 1 } }, select: fields,
      });
      await tx.healthEvent.create({ data: { characterId, requestId, kind, argument, ...saved } });
      if (kind === 'damage' && current.hp > 0 && hp === 0 && position) {
        createdDrops = (await this.drops.dropOnDeath(tx, characterId, requestId, position)) > 0;
      }
      return saved;
    }, { isolationLevel: 'ReadCommitted' });
    this.world.health(characterId, result);
    if (createdDrops) { await this.drops.syncWorldLoadout(characterId); await this.drops.refresh(); }
    return result;
  }
}

@Controller('characters')
export class CharacterHealthController {
  constructor(private readonly auth: Auth, private readonly health: HealthService) {}

  @Post(':id/respawn')
  async respawn(@Headers('authorization') header: string | undefined, @Param('id', ParseUUIDPipe) id: string,
                @Body() input: RespawnInput) {
    const token = header?.match(/^Bearer ([^ ]{1,2048})$/i)?.[1];
    if (!token) throw new UnauthorizedException();
    return this.health.respawn(await this.auth.worldIdentity(token, id), input);
  }
}
