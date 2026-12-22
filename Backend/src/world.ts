import { Global, Injectable, Module, OnApplicationBootstrap, OnModuleDestroy, UnauthorizedException } from '@nestjs/common';
import { HttpAdapterHost } from '@nestjs/core';
import { isUUID } from 'class-validator';
import { IncomingMessage } from 'node:http';
import { WebSocket, WebSocketServer } from 'ws';
import { Subscription } from 'rxjs';
import { Auth, AuthModule } from './auth';
import type { RollResult } from './dice';
import { Database } from './database';

type Input = {
  seq:number; protocol?:number; x:number; y?:number; z:number; look:number; pitch:number; aim:boolean; phone:number;
  reload:boolean; recoil:boolean; lightLease?:string; exitLease?:string;
};
type Lighting = {
  on:boolean; doorAt:number; nextSwitch:number;
  exits:Map<string,{lease:string; at:number}>;
};
type Position = { x:number; y?:number; z:number };
export type PublicWorldDrop = { id:string; itemCode:string; itemName:string; category:string; iconKey:string|null; prefabKey:string|null; quantity:number; x:number; y:number; z:number; expiresAt:string };
type Seat = { vehicle:string; seat:string; lease:string; until:number };
type Identity = Awaited<ReturnType<Auth['worldIdentity']>>;
const step = 50;
const worldProtocol = 2;
const maximumVerticalStep = 1.25;
const maximumWorldY = 4096;
const clamp = (x:number, limit:number) => Math.max(-limit, Math.min(limit, x));
const round = (x:number) => Math.round(x * 1000) / 1000;

class Player {
  x = 0; y = 1; z = 0; yaw = 0;
  vx = 0; vy = 0; vz = 0; look = 0; pitch = 0; aim = false;
  phone = 0; phoneStart = 0; reload = false; reloadStart = 0;
  ack = 0; received = 0;
  recoil = 0; nextRecoil = 0;
  inputs: Input[] = [];
  last = performance.now();
  cityStart = this.last;
  check = this.last + 60000;
  checking = false;
  armed: boolean;
  seat?: Seat;
  constructor(readonly socket:WebSocket, readonly identity:Identity, readonly token:string, readonly protocol:1|2) {
    this.armed = identity.inventory.length > 0;
  }

  receive(raw:string) {
    const cmd:Input = JSON.parse(raw);
    const lightingCommand = typeof cmd?.lightLease === 'string' && cmd.lightLease.length > 0;
    const messageType = lightingCommand ? 'lighting' : typeof cmd?.exitLease === 'string' && cmd.exitLease.length > 0 ? 'exit' : 'input';
    if (lightingCommand) console.info('[PoloLighting] Comando recebido; tipo=lighting.');
    if (!cmd || cmd.seq !== this.received + 1 || this.inputs.length >= 12 ||
        (this.protocol === 2 && (cmd.protocol !== worldProtocol || !Number.isFinite(cmd.y))) ||
        (this.protocol === 1 && cmd.protocol != null && cmd.protocol !== 1) ||
        (cmd.lightLease != null && (typeof cmd.lightLease !== 'string' || cmd.lightLease.length > 36)) ||
        (cmd.exitLease != null && (typeof cmd.exitLease !== 'string' || cmd.exitLease.length > 36)) ||
        ![cmd.x,cmd.z,cmd.look,cmd.pitch].every(Number.isFinite) ||
        Math.hypot(cmd.x,cmd.z) > 1.001 ||
        (this.protocol === 2 && (Math.abs(cmd.y!) > maximumVerticalStep * 4 || Math.abs(this.y + cmd.y! * .25) > maximumWorldY)) ||
        Math.abs(cmd.look)>360 || Math.abs(cmd.pitch)>90 ||
        typeof cmd.aim !== 'boolean' || typeof cmd.reload !== 'boolean' || typeof cmd.recoil !== 'boolean' ||
        ![0,1,2,3].includes(cmd.phone)) {
      if (lightingCommand) console.warn(`[PoloLighting] Comando rejeitado na validação JSON; tipo=${messageType}.`);
      throw new Error('Invalid input');
    }
    this.received = cmd.seq;
    this.last = performance.now();
    if (this.identity.hp === 0) cmd.recoil = false;
    this.inputs.push(cmd);
  }

  advance(now:number, lights:Map<string,Lighting>) {
    if (this.seat && this.seat.until <= now) this.seat = undefined;
    const cmd = this.inputs.shift();
    if (!cmd) {
      if (now - this.last > 150) this.vx = this.vy = this.vz = 0;
      return;
    }
    this.ack = cmd.seq;
    const lightingCommand = typeof cmd.lightLease === 'string' && cmd.lightLease.length > 0;
    if (this.seat) {
      const seat = this.seat;
      const state = lights.get(seat.vehicle);
      if (lightingCommand) {
        const seatMatches = !!state && seat.seat === 'driver' && cmd.lightLease === seat.lease;
        if (!seatMatches) console.warn(`[PoloLighting] Reserva rejeitada; estado=${state ? 'encontrado' : 'ausente'}, assentoMotorista=${seat.seat === 'driver'}, leaseCoincide=${!!state && cmd.lightLease === seat.lease}.`);
        else if (now < state.nextSwitch) console.info('[PoloLighting] Comando ignorado pelo intervalo mínimo entre alternâncias.');
        else {
          const previous = state.on;
          state.on = !state.on;
          state.nextSwitch = now + 200;
          console.info(`[PoloLighting] Reserva validada; luzes ${previous ? 'ligadas' : 'desligadas'} -> ${state.on ? 'ligadas' : 'desligadas'}.`);
        }
      }
      // Opening a door starts the courtesy timer before the exit animation releases the seat.
      if (state && cmd.exitLease === seat.lease) {
        const last = state.exits.get(seat.seat);
        if (!last || last.lease !== seat.lease || now - last.at >= 6000) {
          state.exits.set(seat.seat, {lease:seat.lease, at:now});
          state.doorAt = now;
        }
      }
      this.vx = this.vy = this.vz = 0;
      return;
    }
    if (lightingCommand) console.warn('[PoloLighting] Comando rejeitado; jogador sem assento ativo no servidor.');
    // One normalized command per server step. The current world is a 120 m plane.
    const scale = .25 / Math.max(1, Math.hypot(cmd.x,cmd.z));
    const x = clamp(this.x + cmd.x * scale, 59.5);
    const z = clamp(this.z + cmd.z * scale, 59.5);
    this.vx = (x-this.x)*20; this.vz = (z-this.z)*20;
    this.x = x; this.z = z;
    if (this.protocol === 2) {
      const nextY = this.y + clamp(cmd.y! * .25, maximumVerticalStep);
      this.vy = (nextY-this.y)*20;
      this.y = nextY;
    } else this.vy = 0;
    this.look = cmd.look; this.pitch = cmd.pitch;
    if (this.phone !== cmd.phone) this.phoneStart = now;
    this.phone = cmd.phone;
    this.aim = !this.phone && cmd.aim;
    const reload = this.armed && !this.phone && cmd.reload;
    if (reload !== this.reload) this.reloadStart = now;
    this.reload = reload;
    // Cosmetic cue only. This command cannot apply damage or consume/grant inventory.
    if (cmd.recoil && this.identity.hp > 0 && this.armed && !this.phone && !reload && now >= this.nextRecoil) {
      this.recoil++;
      this.nextRecoil = now + 200;
    }
    if (this.aim || Math.hypot(this.vx,this.vz) > .05) {
      const facing = this.aim ? cmd.look : Math.atan2(this.vx,this.vz)*180/Math.PI;
      this.yaw = (this.yaw + clamp((facing-this.yaw+900)%360-180,36) + 360)%360;
    }
  }

  snapshot(now:number) {
    return { id:this.identity.id, name:this.identity.name, ack:this.ack,
      protocol:this.protocol, hp:this.identity.hp, maxHp:this.identity.maxHp, hpVersion:this.identity.hpVersion,
      x:round(this.x), y:this.protocol === 2 ? round(this.y) : 1, z:round(this.z), yaw:round(this.yaw), vx:round(this.vx), vy:round(this.vy), vz:round(this.vz),
      look:round(this.look), pitch:round(this.pitch), aim:this.aim, armed:this.armed,
      phone:this.phone, phoneAge:this.phone ? round((now-this.phoneStart)/1000) : 0,
      recoil:this.recoil, reload:this.reload && this.armed, reloadAge:this.reload ? round((now-this.reloadStart)/1000) : 0,
      vehicle:this.seat?.vehicle ?? '', seat:this.seat?.seat ?? '' };
  }
}

@Injectable()
export class World implements OnApplicationBootstrap, OnModuleDestroy {
  private server?: WebSocketServer;
  private revocations?: Subscription;
  private timer?: NodeJS.Timeout;
  private players = new Map<string,Player>();
  // Vehicle state survives player disconnects. Never include private leases in a snapshot.
  private lights = new Map<string,Lighting>();
  private drops: PublicWorldDrop[] = [];
  private saved = new Map<string,Position & { yaw:number; until:number }>();
  private tick = 0;
  private nextStep = 0;
  private changed = false;
  constructor(private readonly host:HttpAdapterHost, private readonly auth:Auth, private readonly db:Database) {}

  onApplicationBootstrap() {
    this.revocations = this.auth.revoked.subscribe(session => {
      for (const p of this.players.values()) {
        if (p.identity.session !== session) continue;
        this.remove(p);
        p.socket.close(4004);
      }
    });
    this.server = new WebSocketServer({ server:this.host.httpAdapter.getHttpServer(), path:'/world',
      maxPayload:1024, perMessageDeflate:false });
    this.server.on('connection', (socket,req) => {
      socket.on('error', () => socket.terminate());
      if (this.server!.clients.size > 64) return socket.close(1013);
      const requestedProtocol = req.headers['x-world-protocol'];
      if (requestedProtocol != null && requestedProtocol !== '2' && requestedProtocol !== '1') return socket.close(1002);
      // v1 has no authoritative Y. Mixing it with v2 recreates the remote-avatar
      // float at legacy Y=1, so require the coordinated v2 client release.
      if (requestedProtocol !== '2') return socket.close(4005, 'Atualize o ARTIGO33 para continuar no mundo.');
      void this.join(socket,req);
    });
    // Accumulate monotonic server time so timer jitter cannot grow the input queue.
    this.nextStep = performance.now()+step;
    this.timer = setInterval(() => {
      const now = performance.now();
      this.nextStep = Math.max(this.nextStep, now-3*step);
      while (this.nextStep <= now) {
        this.nextStep += step;
        this.advance();
      }
    }, step/2);
  }

  private async join(socket:WebSocket, req:IncomingMessage) {
    const id = req.headers['x-character-id'];
    const token = req.headers.authorization?.match(/^Bearer ([^ ]{1,2048})$/)?.[1];
    if (!token || typeof id !== 'string' || !isUUID(id)) return socket.close(4001);
    const timeout = setTimeout(() => socket.terminate(), 15000);
    try {
      const identity = await this.auth.worldIdentity(token,id);
      const held = await this.db.vehicleSeat.findUnique({ where:{ occupant:id }, include:{car:true} });
      if (socket.readyState !== WebSocket.OPEN) return;
      const requestedProtocol = req.headers['x-world-protocol'];
      const protocol:1|2 = requestedProtocol === '2' ? 2 : 1;
      const p = new Player(socket,identity,token,protocol);
      for (const old of this.players.values()) {
        if (old.identity.account !== identity.account) continue;
        this.remove(old);
        old.socket.close(4003);
      }
      const last = this.saved.get(identity.id);
      if (last && last.until > performance.now()) { p.x=last.x; p.y=last.y ?? 1; p.z=last.z; p.yaw=last.yaw; }
      else {
        // Keep the original spawn for the first player and separate simultaneous arrivals.
        for (let i=0; i<64; i++) {
          p.x = -(i%8)*1.6;
          p.z = -Math.floor(i/8)*1.6;
          if (![...this.players.values()].some(other => Math.hypot(p.x-other.x,p.z-other.z)<1.1)) break;
        }
      }
      this.saved.delete(identity.id);
      this.players.set(identity.id,p);
      if (held && held.expires.getTime()>Date.now()) {
        this.vehicleLights(held.vehicle);
        p.seat = { vehicle:held.vehicle, seat:held.seat, lease:held.lease,
          until:performance.now() + held.expires.getTime()-Date.now() };
        this.carPose(held.vehicle, held.car.pose as Position);
      }
      socket.on('message', (data,binary) => {
        if (binary || socket.readyState !== WebSocket.OPEN) return socket.close(1008);
        try { p.receive(data.toString()); } catch { socket.close(1008); }
      });
      socket.once('close', () => this.remove(p));
      // Catch commits between authentication and insertion into the live player map.
      const health = await this.db.character.findUniqueOrThrow({
        where: { id }, select: { hp: true, maxHp: true, hpVersion: true },
      });
      this.health(id, health);
      this.broadcast();
    } catch (error) { socket.close(error instanceof UnauthorizedException ? 4001 : 1011); }
    finally { clearTimeout(timeout); }
  }

  private remove(p:Player) {
    if (this.players.get(p.identity.id)!==p) return;
    this.checkpoint(p, performance.now());
    this.players.delete(p.identity.id);
    this.changed = true;
    this.saved.set(p.identity.id, { x:p.x,y:p.y,z:p.z,yaw:p.yaw,until:performance.now()+60000 });
  }

  // Serialize close/rejoin writes. A database watermark excludes overlapping
  // sessions, duplicate flushes and retries, without charging offline gaps.
  private readonly writes = new Map<string, Promise<void>>();
  private checkpoint(p: Player, now: number) {
    const id = p.identity.id;
    const start = Math.floor(performance.timeOrigin + p.cityStart);
    const end = Math.min(p.identity.expiry, Math.floor(performance.timeOrigin +
      (now - p.last > 10000 ? p.last : now)));
    if (end <= start) return;
    p.cityStart = now;
    const write = (this.writes.get(id) ?? Promise.resolve()).then(async () => {
      for (let attempt = 0; attempt < 3; attempt++) {
        try {
          await this.db.$executeRaw`UPDATE characters SET
            "cityMs" = "cityMs" + ${end}::bigint - GREATEST("cityThrough", ${start}::bigint),
            "cityThrough" = ${end}::bigint
            WHERE id = ${id}::uuid AND "cityThrough" < ${end}::bigint`;
          return;
        } catch {
          if (attempt === 2) console.error('City time checkpoint failed');
          else await new Promise(resolve => setTimeout(resolve, 200 * (attempt + 1)));
        }
      }
    });
    this.writes.set(id, write);
    void write.then(() => { if (this.writes.get(id) === write) this.writes.delete(id); });
  }

  private async verify(p:Player) {
    p.checking = true;
    try {
      const identity = await this.auth.worldIdentity(p.token,p.identity.id);
      this.health(identity.id, identity);
      this.loadout(identity.id,identity.loadoutRevision,identity.inventory.length>0);
      p.check = performance.now()+60000;
    } catch (error) { p.socket.close(error instanceof UnauthorizedException ? 4001 : 1011); }
    finally { p.checking = false; }
  }

  health(id:string, state:Pick<Identity, 'hp' | 'maxHp' | 'hpVersion'>) {
    const p = this.players.get(id);
    if (!p || state.hpVersion <= p.identity.hpVersion) return;
    p.identity.hp = state.hp;
    p.identity.maxHp = state.maxHp;
    p.identity.hpVersion = state.hpVersion;
    if (!state.hp) for (const input of p.inputs) input.recoil = false;
    this.changed = true;
  }

  loadout(id:string, revision:number, armed:boolean) {
    const p = this.players.get(id);
    if (!p || revision < p.identity.loadoutRevision) return;
    p.identity.loadoutRevision = revision;
    if (p.armed !== armed) this.changed = true;
    p.armed = armed;
  }

  selected(account:string, id:string) {
    for (const p of this.players.values()) {
      if (p.identity.account === account && p.identity.id !== id) {
        this.remove(p);
        p.socket.close(4003);
      }
    }
  }

  deleted(id:string) {
    const p = this.players.get(id);
    if (p) {
      this.remove(p);
      p.socket.close(4004);
    }
    this.saved.delete(id);
  }

  nearVehicle(id:string, pose:Position) {
    const p = this.players.get(id);
    return !!p && !p.seat && Math.hypot(p.x-pose.x,p.z-pose.z) <= 5;
  }

  private carPose(vehicle:string, pose:Position) {
    for (const p of this.players.values()) {
      if (p.seat?.vehicle !== vehicle) continue;
      p.x=pose.x; if (Number.isFinite(pose.y)) p.y=pose.y!; p.z=pose.z;
    }
  }

  private vehicleLights(vehicle:string) {
    let state = this.lights.get(vehicle);
    if (!state) {
      state = {on:false, doorAt:-1, nextSwitch:0, exits:new Map()};
      this.lights.set(vehicle,state);
    }
    return state;
  }

  // Called only after a seat transaction commits. Never trust a seat in a movement packet.
  seat(id:string, vehicle:string, seat:string, lease:string, action:string, pose?:Position) {
    this.changed = true;
    const lights = this.vehicleLights(vehicle);
    if (action === 'enter' || action === 'leave') {
      const exit = lights.exits.get(seat);
      const now = performance.now();
      if (action === 'enter' || exit?.lease !== lease || now - exit.at > 12000) lights.doorAt = now;
      lights.exits.delete(seat);
    }
    const p = this.players.get(id);
    if (action === 'leave') {
      if (p?.seat?.lease === lease) {
        p.seat = undefined;
        if (pose && Math.hypot(pose.x-p.x,(pose.y ?? p.y)-p.y,pose.z-p.z)<5) {
          p.x=pose.x; if (Number.isFinite(pose.y)) p.y=pose.y!; p.z=pose.z;
        }
      }
      return;
    }
    if (p && (action === 'enter' || !p.seat || p.seat.lease===lease))
      p.seat = {vehicle,seat,lease,until:performance.now()+15000};
    if (pose) this.carPose(vehicle,pose);
  }

  private advance() {
    const now = performance.now();
    for (const [id,pos] of this.saved) if (pos.until<=now) this.saved.delete(id);
    for (const p of this.players.values()) {
      if (p.socket.readyState !== WebSocket.OPEN || now-p.last > 10000 || Date.now() >= p.identity.expiry) {
        this.remove(p);
        if (p.socket.readyState===WebSocket.OPEN) p.socket.close(Date.now()>=p.identity.expiry ? 4001 : 4000);
        continue;
      }
      if (now - p.cityStart >= 15000) this.checkpoint(p, now);
      if (now>=p.check && !p.checking) void this.verify(p);
      if (p.inputs.length || p.vx || p.vy || p.vz || (p.seat && p.seat.until <= now)) this.changed = true;
      p.advance(now, this.lights);
    }
    if (++this.tick % 2 === 0 && (this.changed || this.tick % 20 === 0)) this.broadcast();
  }

  connected(id:string, session:string) {
    const player = this.players.get(id);
    return player?.identity.session === session && player.identity.expiry > Date.now() &&
      player.socket.readyState === WebSocket.OPEN;
  }

  // HTTP store requests are accepted only for an authenticated character with a live server-owned world session.
  positionForStore(id:string) {
    const player = this.players.get(id);
    if (!player || player.socket.readyState !== WebSocket.OPEN || player.identity.expiry <= Date.now() ||
        player.seat || player.identity.hp <= 0) return null;
    return { x:player.x, y:player.y, z:player.z };
  }

  // Storage uses the same server-owned live-position and eligibility checks as a store.
  positionForStorage(id:string) { return this.positionForStore(id); }

  tradeNear(a:string,b:string,radius=5) {
    const first=this.players.get(a), second=this.players.get(b);
    return !!first && !!second && a!==b && first.socket.readyState===WebSocket.OPEN && second.socket.readyState===WebSocket.OPEN &&
      first.identity.expiry>Date.now() && second.identity.expiry>Date.now() && first.identity.hp>0 && second.identity.hp>0 &&
      !first.seat && !second.seat && Math.hypot(first.x-second.x,first.z-second.z)<=radius;
  }

  nearbyTradePlayers(id:string,radius=5) {
    const source=this.players.get(id);
    if(!source || source.socket.readyState!==WebSocket.OPEN || source.identity.hp<=0 || source.seat) return [];
    return [...this.players.values()].filter(candidate=>candidate!==source && candidate.socket.readyState===WebSocket.OPEN &&
      candidate.identity.expiry>Date.now() && candidate.identity.hp>0 && !candidate.seat &&
      Math.hypot(source.x-candidate.x,source.z-candidate.z)<=radius)
      .map(candidate=>({characterId:candidate.identity.id,name:candidate.identity.name}));
  }

  positionForInteraction(id:string, session:string) {
    const player = this.players.get(id);
    if (!player || player.identity.session !== session || player.identity.expiry <= Date.now() ||
        player.socket.readyState !== WebSocket.OPEN || player.seat || player.identity.hp <= 0) return null;
    return { x:player.x, y:player.y, z:player.z };
  }

  positionForDeath(id:string) {
    const player=this.players.get(id);
    return player && player.socket.readyState===WebSocket.OPEN && !player.seat
      ? {x:player.x,y:player.y,z:player.z} : null;
  }

  updateDrops(drops:PublicWorldDrop[]) {
    this.drops = drops;
    this.changed = true;
    this.broadcast();
  }

  publishRoll(roll:RollResult) {
    this.broadcast(roll);
  }

  private broadcast(roll?:RollResult) {
    const changed = this.changed;
    this.changed = false;
    if (!this.players.size) return;
    const now = performance.now();
    const lights = Array.from(this.lights, ([vehicle,state]) => ({
      vehicle, on:state.on, doorAge:state.doorAt < 0 ? -1 : round((now-state.doorAt)/1000),
    }));
    const lightingChanged = changed && lights.length > 0;
    if (lightingChanged) console.info(`[PoloLighting] Snapshot inclui ${lights.length} estado(s) de iluminação.`);
    for (const {socket,identity} of this.players.values()) {
      if (socket.readyState !== WebSocket.OPEN || identity.expiry <= Date.now()) continue;
      if (socket.bufferedAmount < 65536) {
        const observer = this.players.get(identity.id)!;
        const data = JSON.stringify({ players:Array.from(this.players.values(), p => p.snapshot(now)), lights, roll,
          drops:this.drops.filter(drop => Math.hypot(drop.x-observer.x, drop.z-observer.z) <= 24) });
        socket.send(data);
        if (lightingChanged) console.info('[PoloLighting] Snapshot de iluminação transmitido a cliente.');
      } else if (roll) socket.close(1013);
    }
  }

  async onModuleDestroy() {
    this.revocations?.unsubscribe();
    clearInterval(this.timer);
    for (const p of this.players.values()) this.remove(p);
    this.server?.clients.forEach(s => s.terminate());
    this.server?.close();
    await Promise.all(this.writes.values());
  }
}

@Global()
@Module({ imports:[AuthModule], providers:[World], exports:[World] })
export class WorldModule {}
