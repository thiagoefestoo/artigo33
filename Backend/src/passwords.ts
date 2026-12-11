import { Injectable, UnauthorizedException } from '@nestjs/common';
import { argon2id, hash, verify } from 'argon2';
import { createHash, randomBytes } from 'node:crypto';
import { Database } from './database';

const options = { type: argon2id, memoryCost: 19456, timeCost: 2, parallelism: 1 };
export const hashPassword = (password: string) => hash(password, options);
export const verifyPassword = verify;
export const digest = (value: string) => createHash('sha256').update(value).digest('hex');
export const emailKey = (email: string) => email.trim().toLowerCase();

export interface PasswordResetDelivery {
  send(email: string, token: string): Promise<void>;
}

@Injectable()
export class PasswordRecovery {
  constructor(private readonly db: Database) {}

  async request(email: string, delivery: PasswordResetDelivery) {
    const user = await this.db.user.findUnique({ where: { email: emailKey(email) }, select: { id: true, email: true, status: true } });
    if (user?.status !== 'ACTIVE') return;
    const token = randomBytes(32).toString('base64url');
    const expiresAt = new Date(Date.now() + 15 * 60 * 1000);
    await this.db.passwordResetToken.create({ data: { userId: user.id, tokenHash: digest(token), expiresAt } });
    await delivery.send(user.email, token);
  }

  async complete(token: string, password: string) {
    if (password.length < 12 || password.length > 128) throw new RangeError('Senha fora do tamanho permitido.');
    const passwordHash = await hashPassword(password);
    await this.db.atomic(async tx => {
      const reset = await tx.passwordResetToken.findUnique({
        where: { tokenHash: digest(token) },
        include: { user: { select: { status: true } } },
      });
      const now = new Date();
      if (!reset || reset.usedAt || reset.expiresAt <= now || reset.user.status !== 'ACTIVE') {
        throw new UnauthorizedException('Recuperação inválida ou expirada.');
      }
      await tx.user.update({ where: { id: reset.userId }, data: { passwordHash } });
      await tx.passwordResetToken.updateMany({ where: { userId: reset.userId, usedAt: null }, data: { usedAt: now } });
      await tx.refreshToken.updateMany({ where: { userId: reset.userId, revokedAt: null }, data: { revokedAt: now } });
    });
  }
}
