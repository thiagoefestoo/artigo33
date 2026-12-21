import {
  Body, CanActivate, ConflictException, Controller, createParamDecorator, ExecutionContext,
  Get, HttpCode, Injectable, Module, Post, UnauthorizedException, UseGuards,
} from '@nestjs/common';
import { JwtModule, JwtService } from '@nestjs/jwt';
import { Subject } from 'rxjs';
import { Throttle } from '@nestjs/throttler';
import { IsEmail, IsString, Length, Matches, MaxLength, MinLength } from 'class-validator';
import { randomUUID, timingSafeEqual } from 'node:crypto';
import { Prisma } from '@prisma/client';
import { AlphaAccess } from './alpha-access';
import { Accounts, AccountsModule } from './accounts';
import { Database } from './database';
import { digest, emailKey, hashPassword, PasswordRecovery, verifyPassword } from './passwords';

class LoginInput {
  @IsEmail() @MaxLength(254) email!: string;
  @IsString() @MinLength(1) @MaxLength(128) password!: string;
}
class RegisterInput extends LoginInput {
  @IsString() @Length(3, 24) @Matches(/^[a-zA-Z0-9_]+$/) username!: string;
  @IsString() @Length(12, 128) declare password: string;
}
class RefreshInput {
  @IsString() @Length(20, 2048) refreshToken!: string;
}
interface Claims { sub: string; sid: string; jti?: string; exp: number; kind: 'access' | 'refresh' }
const refreshSeconds = 30 * 24 * 60 * 60;
const accessSeconds = 10 * 60;
const jwtOptions = { issuer: 'artigo33', audience: 'artigo33-game' };
const invalidSession = () => new UnauthorizedException('Sessão inválida ou expirada.');

@Injectable()
export class Auth {
  readonly revoked = new Subject<string>();
  private readonly dummyHash = hashPassword(randomUUID());
  private readonly alpha = new AlphaAccess();

  constructor(private readonly db: Database, private readonly jwt: JwtService, private readonly accounts: Accounts) {}

  async register(input: RegisterInput) {
    this.alpha.assertRegistrationAllowed(input.email);
    const passwordHash = await hashPassword(input.password);
    try {
      return await this.db.$transaction(async tx => {
        const user = await tx.user.create({
          data: { email: emailKey(input.email), username: input.username.toLowerCase(), passwordHash },
          select: { id: true },
        });
        return this.issue(tx, user.id, randomUUID(), new Date(Date.now() + refreshSeconds * 1000));
      });
    } catch (error) {
      if (error instanceof Prisma.PrismaClientKnownRequestError && error.code === 'P2002') {
        throw new ConflictException('Email ou nome de usuário já cadastrado.');
      }
      throw error;
    }
  }

  async login(input: LoginInput) {
    if (!this.alpha.isAllowed(input.email)) {
      await verifyPassword(await this.dummyHash, input.password);
      throw new UnauthorizedException('Credenciais invÃ¡lidas.');
    }
    const user = await this.db.user.findUnique({ where: { email: emailKey(input.email) } });
    const matches = await verifyPassword(user?.passwordHash ?? await this.dummyHash, input.password);
    if (!matches || user?.status !== 'ACTIVE') throw new UnauthorizedException('Credenciais inválidas.');
    return this.db.atomic(async tx => {
      const current = await tx.user.findUnique({
        where: { id: user.id }, select: { status: true, passwordHash: true },
      });
      if (current?.status !== 'ACTIVE' || current.passwordHash !== user.passwordHash) {
        throw new UnauthorizedException('Credenciais inválidas.');
      }
      return this.issue(tx, user.id, randomUUID(), new Date(Date.now() + refreshSeconds * 1000));
    });
  }

  private async issue(tx: Prisma.TransactionClient, sub: string, sid: string, expiresAt: Date) {
    const jti = randomUUID();
    const accessToken = this.jwt.sign({ sub, sid, kind: 'access' }, {
      ...jwtOptions, secret: process.env.JWT_SECRET, expiresIn: accessSeconds,
    });
    const refreshToken = this.jwt.sign({ sub, sid, jti, kind: 'refresh', exp: Math.floor(expiresAt.getTime() / 1000) }, {
      ...jwtOptions, secret: process.env.JWT_REFRESH_SECRET,
    });
    await tx.refreshToken.create({ data: { id: jti, userId: sub, familyId: sid, tokenHash: digest(refreshToken), expiresAt } });
    return { accessToken, refreshToken, expiresIn: accessSeconds };
  }

  private decode(token: string, kind: Claims['kind']): Claims {
    try {
      const claims = this.jwt.verify<Claims>(token, {
        ...jwtOptions, algorithms: ['HS256'],
        secret: kind === 'access' ? process.env.JWT_SECRET : process.env.JWT_REFRESH_SECRET,
      });
      if (claims.kind === kind && claims.sub && claims.sid && (kind === 'access' || claims.jti)) return claims;
    } catch {
      throw invalidSession();
    }
    throw invalidSession();
  }

  async worldIdentity(token: string, id: string) {
    const claims = this.decode(token, 'access');
    const active = await this.db.refreshToken.findFirst({
      where: { userId: claims.sub, familyId: claims.sid, revokedAt: null, expiresAt: { gt: new Date() },
        user: { status: 'ACTIVE', selectedCharacterId: id, selectedCharacter: { userId: claims.sub } } },
      select: { user: { select: { email: true, selectedCharacter: { select: {
        id: true, name: true, hp: true, maxHp: true, hpVersion: true, loadoutRevision: true,
        inventory: { where: { equipped: true, stored: false, quantity: { gt: 0 },
          item: { assetKey: 'test.44c.pistol_compact_east' } }, select: { id: true }, take: 1 },
      } } } } },
    });
    const character = active?.user.selectedCharacter;
    if (!active || !character || !this.alpha.isAllowed(active.user.email) || !Number.isFinite(claims.exp)) throw invalidSession();
    return { ...character, account: claims.sub, session: claims.sid, expiry: claims.exp * 1000 };
  }

  async authenticate(token: string) {
    const claims = this.decode(token, 'access');
    const active = await this.db.refreshToken.findFirst({
      where: { userId: claims.sub, familyId: claims.sid, revokedAt: null, expiresAt: { gt: new Date() }, user: { status: 'ACTIVE' } },
      select: { id: true, user: { select: { email: true } } },
    });
    if (!active || !this.alpha.isAllowed(active.user.email)) throw invalidSession();
    return claims.sub;
  }

  async refresh(token: string) {
    const claims = this.decode(token, 'refresh');
    const tokens = await this.db.atomic(async tx => {
      const row = await tx.refreshToken.findUnique({ where: { id: claims.jti }, include: { user: { select: { status: true, email: true } } } });
      if (!row || row.userId !== claims.sub || row.familyId !== claims.sid ||
          !timingSafeEqual(Buffer.from(row.tokenHash), Buffer.from(digest(token)))) return null;
      if (row.revokedAt) {
        await tx.refreshToken.updateMany({ where: { userId: claims.sub, familyId: claims.sid, revokedAt: null }, data: { revokedAt: new Date() } });
        return null;
      }
      if (!this.alpha.isAllowed(row.user.email)) {
        await tx.refreshToken.updateMany({ where: { userId: claims.sub, familyId: claims.sid, revokedAt: null }, data: { revokedAt: new Date() } });
        return null;
      }
      if (row.expiresAt <= new Date() || row.user.status !== 'ACTIVE') return null;
      await tx.refreshToken.update({ where: { id: row.id }, data: { revokedAt: new Date() } });
      return this.issue(tx, row.userId, row.familyId, row.expiresAt);
    });
    if (!tokens) {
      this.revoked.next(claims.sid);
      throw invalidSession();
    }
    return tokens;
  }

  async logout(token: string) {
    const claims = this.decode(token, 'refresh');
    await this.db.atomic(async tx => {
      await tx.refreshToken.updateMany({
        where: { userId: claims.sub, familyId: claims.sid, revokedAt: null },
        data: { revokedAt: new Date() },
      });
    });
    this.revoked.next(claims.sid);
  }

  me(id: string) {
    return this.accounts.profile(id);
  }
}

interface AuthRequest { headers: { authorization?: string }; userId: string }
export const UserId = createParamDecorator((_data: unknown, context: ExecutionContext) =>
  context.switchToHttp().getRequest<AuthRequest>().userId);

@Injectable()
export class AccessGuard implements CanActivate {
  constructor(private readonly auth: Auth) {}

  async canActivate(context: ExecutionContext) {
    const request = context.switchToHttp().getRequest<AuthRequest>();
    const match = request.headers.authorization?.match(/^Bearer ([^ ]+)$/i);
    if (!match) throw invalidSession();
    request.userId = await this.auth.authenticate(match[1]);
    return true;
  }
}

@Controller('auth')
class AuthController {
  constructor(private readonly auth: Auth) {}

  @Post('register') @Throttle({ default: { limit: 5, ttl: 60_000 } })
  register(@Body() input: RegisterInput) { return this.auth.register(input); }

  @Post('login') @HttpCode(200) @Throttle({ default: { limit: 10, ttl: 60_000 } })
  login(@Body() input: LoginInput) { return this.auth.login(input); }

  @Post('refresh') @HttpCode(200) @Throttle({ default: { limit: 20, ttl: 60_000 } })
  refresh(@Body() input: RefreshInput) { return this.auth.refresh(input.refreshToken); }

  @Post('logout') @HttpCode(204)
  logout(@Body() input: RefreshInput) { return this.auth.logout(input.refreshToken); }

  @Get('me') @UseGuards(AccessGuard)
  me(@UserId() id: string) { return this.auth.me(id); }
}

@Module({
  imports: [JwtModule.register({}), AccountsModule],
  controllers: [AuthController],
  providers: [Auth, AccessGuard, PasswordRecovery],
  exports: [Auth, AccessGuard, PasswordRecovery],
})
export class AuthModule {}
