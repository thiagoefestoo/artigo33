import {
  BadRequestException, Body, ConflictException, Controller, ForbiddenException, Headers, HttpException,
  Injectable, Param, ParseUUIDPipe, Post, UnauthorizedException,
} from '@nestjs/common';
import { Throttle } from '@nestjs/throttler';
import { IsIn, IsInt, IsUUID, Max, Min, validateSync } from 'class-validator';
import { randomInt } from 'node:crypto';
import { Auth } from './auth';
import { Database } from './database';
import { World } from './world';

class DiceParameters {
  @IsInt() @Min(1) @Max(20) count!: number;
  @IsIn([4, 6, 8, 10, 12, 20, 100]) faces!: number;
  @IsInt() @Min(-100) @Max(100) modifier!: number;
}

class RollInput extends DiceParameters {
  @IsUUID('4') requestId!: string;
}

const fields = { id: true, characterId: true, faces: true, values: true, modifier: true, total: true } as const;
export type RollResult = {
  id: string; characterId: string; faces: number; values: number[]; modifier: number; total: number;
};

// Shared server-side calculation. Combat must supply its own authorized parameters.
export function rollDice({ count, faces, modifier }: DiceParameters) {
  const parameters = Object.assign(new DiceParameters(), { count, faces, modifier });
  if (validateSync(parameters).length) throw new BadRequestException();
  const values = Array.from({ length: count }, () => randomInt(1, faces + 1));
  return { values, total: values.reduce((sum, value) => sum + value, modifier) };
}

@Injectable()
export class DiceService {
  constructor(private readonly db: Database, private readonly world: World) {}

  async roll(actor: Awaited<ReturnType<Auth['worldIdentity']>>, input: RollInput): Promise<RollResult> {
    const { account: userId, id: characterId, session } = actor;
    const { requestId, count, faces, modifier } = input;
    const { result, fresh } = await this.db.$transaction(async tx => {
      // Serialize retries and rate checks across connections and server processes.
      const owners = await tx.$queryRaw<{ id: string }[]>`
        SELECT id FROM users WHERE id = ${userId}::uuid AND selected_character_id = ${characterId}::uuid FOR UPDATE`;
      if (!owners.length || !this.world.connected(characterId, session)) throw new ForbiddenException();
      const previous = await tx.diceRoll.findUnique({
        where: { userId_requestId: { userId, requestId } }, select: fields,
      });
      if (previous) {
        if (previous.characterId !== characterId || previous.values.length !== count ||
            previous.faces !== faces || previous.modifier !== modifier) throw new ConflictException();
        return { result: previous, fresh: false };
      }
      const recent = await tx.$queryRaw<{ id: string }[]>`
        SELECT id FROM dice_rolls WHERE user_id = ${userId}::uuid
        AND created_at > (clock_timestamp() AT TIME ZONE 'UTC') - interval '1 second' LIMIT 1`;
      if (recent.length) throw new HttpException('Aguarde um segundo para rolar novamente.', 429);
      const { values, total } = rollDice(input);
      const result = await tx.diceRoll.create({
        data: { userId, requestId, characterId, faces, values, modifier, total }, select: fields,
      });
      return { result, fresh: true };
    }, { isolationLevel: 'ReadCommitted' });
    if (fresh) this.world.publishRoll(result);
    return result;
  }
}

@Controller('characters')
export class DiceController {
  constructor(private readonly auth: Auth, private readonly dice: DiceService) {}

  @Post(':id/rolls')
  @Throttle({ default: { limit: 90, ttl: 60000 } })
  async roll(@Headers('authorization') header: string | undefined, @Param('id', ParseUUIDPipe) id: string,
             @Body() input: RollInput) {
    const token = header?.match(/^Bearer ([^ ]{1,2048})$/i)?.[1];
    if (!token) throw new UnauthorizedException();
    return this.dice.roll(await this.auth.worldIdentity(token, id), input);
  }
}
