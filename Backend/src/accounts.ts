import { Injectable, Module, UnauthorizedException } from '@nestjs/common';
import { Database } from './database';

const profileFields = { id: true, email: true, username: true, status: true, createdAt: true, selectedCharacterId: true } as const;

@Injectable()
export class Accounts {
  constructor(private readonly db: Database) {}

  async profile(id: string) {
    const profile = await this.db.user.findUnique({ where: { id }, select: profileFields });
    if (profile?.status !== 'ACTIVE') throw new UnauthorizedException('Conta indisponível.');
    return profile;
  }
}

@Module({ providers: [Accounts], exports: [Accounts] })
export class AccountsModule {}
