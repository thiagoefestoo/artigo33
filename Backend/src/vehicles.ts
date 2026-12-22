import { Body, ConflictException, Controller, Get, Module, Param, ParseUUIDPipe, Post, UseGuards } from '@nestjs/common';
import { Throttle } from '@nestjs/throttler';
import { ArrayMaxSize, IsArray, IsIn, IsNumber, IsString, MaxLength } from 'class-validator';
import { AccessGuard, AuthModule, UserId } from './auth';
import { Database } from './database';
import { World } from './world';

class SeatCommand {
  @IsIn(['enter', 'renew', 'leave']) action!: string;
  @IsString() @MaxLength(48) seat!: string;
  @IsString() @MaxLength(36) lease!: string;
  @IsArray() @ArrayMaxSize(8) @IsNumber({}, { each: true }) motion!: number[];
}
type Pose = { x:number; y:number; z:number; speed:number };
type Car = { pose:Pose; age:number; seats:string[] };

@Controller('vehicles')
@UseGuards(AccessGuard)
class VehiclesController {
  constructor(private readonly db: Database, private readonly world: World) {}

  @Get(':vehicle')
  @Throttle({ default: { limit: 1800, ttl: 60000 } })
  async read(@Param('vehicle') vehicle:string) {
    const [car] = await this.db.$queryRaw<{pose:Pose; occupied:string[]}[]>`
      SELECT pose, ARRAY(SELECT seat FROM vehicle_seats
        WHERE vehicle=v.id AND expires>clock_timestamp()) AS occupied
      FROM world_vehicles v WHERE id=${vehicle}`;
    if (!car) throw new ConflictException('VeÃ­culo desconhecido.');
    if (!car.occupied.includes('driver')) car.pose.speed = 0;
    return car;
  }

  @Post(':vehicle/:character')
  @Throttle({ default: { limit: 600, ttl: 60000 } })
  async command(@UserId() user:string, @Param('vehicle') vehicle:string,
          @Param('character', ParseUUIDPipe) id:string, @Body() cmd:SeatCommand) {
    const result = await this.db.atomic(async tx => {
      const owner = await tx.$queryRaw<{id:string}[]>`
        SELECT c.id FROM characters c JOIN users u ON u.id=c.user_id AND u.selected_character_id=c.id
        WHERE c.id=${id}::uuid AND c.user_id=${user}::uuid FOR SHARE OF c,u`;
      if (!owner.length) throw new ConflictException('Selecione o personagem novamente.');
      const { seat, lease, motion } = cmd;
      if (cmd.action === 'leave') {
        const removed = await tx.$executeRaw`DELETE FROM vehicle_seats WHERE vehicle=${vehicle} AND seat=${seat}
          AND occupant=${id}::uuid AND lease::text=${lease}`;
        return { lease: '', removed };
      }
      if (cmd.action === 'enter') {
        const [car] = await tx.$queryRaw<Car[]>`SELECT seats,pose FROM world_vehicles WHERE id=${vehicle} FOR UPDATE`;
        if (!car?.seats.includes(seat)) throw new ConflictException('Banco desconhecido.');
        if (!this.world.nearVehicle(id, car.pose)) throw new ConflictException('Aproxime-se do veículo.');
        await tx.$executeRaw`DELETE FROM vehicle_seats WHERE (vehicle=${vehicle} OR occupant=${id}::uuid)
          AND expires<=clock_timestamp()`;
        const driver = await tx.$queryRaw<{seat:string}[]>`SELECT seat FROM vehicle_seats WHERE vehicle=${vehicle} AND seat='driver'`;
        if (driver.length && car.pose.speed >= .45) throw new ConflictException('VeÃ­culo em movimento.');
        const [row] = await tx.$queryRaw<{lease:string}[]>`
          INSERT INTO vehicle_seats(vehicle,seat,occupant,expires)
          VALUES (${vehicle},${seat},${id}::uuid,clock_timestamp()+interval '15 seconds')
          ON CONFLICT DO NOTHING RETURNING lease`;
        if (!row) throw new ConflictException('Banco ou personagem ocupado.');
        if (seat === 'driver') await tx.$executeRaw`UPDATE world_vehicles SET updated_at=clock_timestamp(),
          pose=jsonb_set(pose,'{speed}','0') WHERE id=${vehicle}`;
        return { lease: row.lease, pose: car.pose };
      }
      const renewed = await tx.$executeRaw`UPDATE vehicle_seats SET expires=clock_timestamp()+interval '15 seconds'
        WHERE vehicle=${vehicle} AND seat=${seat} AND occupant=${id}::uuid AND lease::text=${lease}
        AND expires>clock_timestamp()`;
      if (!renewed) throw new ConflictException('Reserva expirada.');
      if (motion.length) {
        if (seat !== 'driver' || motion.length !== 8) throw new ConflictException('Comando invÃ¡lido.');
        const [car] = await tx.$queryRaw<Car[]>`SELECT pose,
          extract(epoch FROM clock_timestamp()-updated_at)::float8 AS age FROM world_vehicles
          WHERE id=${vehicle} FOR UPDATE`;
        const [x,y,z,qx,qy,qz,qw,speed] = motion;
        const distance = Math.hypot(x-car.pose.x,y-car.pose.y,z-car.pose.z);
        if (Math.abs(Math.hypot(qx,qy,qz,qw)-1) > .001 || speed < 0 || speed > 45 ||
            distance > 1 + 40*Math.min(car.age, 12)) return { lease, corrected: true, correction: car.pose };
        const pose = JSON.stringify({x,y,z,qx,qy,qz,qw,speed});
        await tx.$executeRaw`UPDATE world_vehicles SET pose=${pose}::jsonb,updated_at=clock_timestamp() WHERE id=${vehicle}`;
      }
      return { lease };
    });
    if (cmd.action === 'leave') {
      if (result.removed) this.world.seat(id, vehicle, cmd.seat, cmd.lease, 'leave',
        cmd.motion.length === 3 ? {x:cmd.motion[0],y:cmd.motion[1],z:cmd.motion[2]} :
          cmd.motion.length === 2 ? {x:cmd.motion[0],z:cmd.motion[1]} : undefined);
      return { lease:'' };
    }
    this.world.seat(id, vehicle, cmd.seat, result.lease, cmd.action, result.pose ?? result.correction ??
      (cmd.motion.length === 8 ? {x:cmd.motion[0],y:cmd.motion[1],z:cmd.motion[2]} : undefined));
    return result;
  }
}

@Module({ imports: [AuthModule], controllers: [VehiclesController] })
export class VehiclesModule {}
