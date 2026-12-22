import {
  BadRequestException, Body, ConflictException, Controller, Get, Header, Injectable, Module,
  NotFoundException, Param, ParseUUIDPipe, Post, Query, UseGuards,
} from '@nestjs/common';
import { Throttle } from '@nestjs/throttler';
import { IsOptional, IsString, IsUUID, Length, Matches, isUUID } from 'class-validator';
import { BankTransfer } from '@prisma/client';
import { AuthModule, AccessGuard, UserId } from './auth';
import { Database } from './database';

const MAX_BANK_BALANCE = 9_223_372_036_854_775_807n;

class PixInput {
  @IsUUID('4') requestId!: string;
  @IsUUID('4') recipientKey!: string;
  // Decimal digits on the wire, integer cents in PostgreSQL. Never round through JS Number.
  @IsString() @Matches(/^[1-9][0-9]{0,18}$/) cents!: string;
}
class Page {
  @IsOptional() @IsUUID('4') before?: string;
}
class Search extends Page {
  @IsString() @Length(1, 36) @Matches(/^[\p{L}\p{M}\p{N} '-]+$/u) q!: string;
}
const missing = () => new NotFoundException('Conta BB indisponível.');
function receipt(t: BankTransfer) {
  const { id, senderKey, recipientKey, senderName, recipientName, createdAt } = t;
  return { id, senderKey, recipientKey, senderName, recipientName, createdAt, cents: String(t.amount) };
}

@Injectable()
export class Bank {
  constructor(private readonly db: Database) {}

  private async own(userId: string, characterId: string) {
    const a = await this.db.bankAccount.findFirst({
      where: { characterId, character: { userId, selectedBy: { some: { id: userId } } } },
      include: { character: { select: { name: true } } },
    });
    if (!a?.character) throw missing();
    return { pixKey: a.pixKey, name: a.character.name, balance: String(a.balance) };
  }

  async account(user: string, id: string) {
    const a = await this.own(user, id);
    const next = await this.db.bankTransfer.findFirst({
      where: { recipientKey: a.pixKey, notifiedAt: null }, orderBy: { sequence: 'asc' },
    });
    return { ...a, pending: next ? receipt(next) : null };
  }

  async acknowledge(user: string, id: string, transfer: string) {
    const a = await this.own(user, id);
    await this.db.bankTransfer.updateMany({
      where: { recipientKey: a.pixKey, id: transfer, notifiedAt: null }, data: { notifiedAt: new Date() },
    });
  }

  async search(user: string, id: string, { q, before }: Search) {
    const a = await this.own(user, id);
    const term = q.trim();
    if (!term) throw new BadRequestException();
    const rows = await this.db.bankAccount.findMany({
      where: { pixKey: { not: a.pixKey, gt: before, equals: isUUID(term) ? term : undefined },
        character: { is: isUUID(term) ? {} : { name: { contains: term, mode: 'insensitive' } } } },
      select: { pixKey: true, character: { select: { name: true } } },
      orderBy: { pixKey: 'asc' }, take: 5,
    });
    return { items: rows.slice(0, 4).map(r => ({ pixKey: r.pixKey, name: r.character!.name })),
      next: rows.length > 4 ? rows[3].pixKey : null };
  }

  async history(user: string, id: string, { before }: Page) {
    const { pixKey } = await this.own(user, id);
    const membership = { OR: [{ senderKey: pixKey }, { recipientKey: pixKey }] };
    const cursor = before && await this.db.bankTransfer.findFirst({ where: { ...membership, id: before } });
    if (before && !cursor) throw new BadRequestException();
    const rows = await this.db.bankTransfer.findMany({
      where: { ...membership, sequence: cursor ? { lt: cursor.sequence } : undefined },
      orderBy: { sequence: 'desc' }, take: 5,
    });
    return { items: rows.slice(0, 4).map(receipt), next: rows.length > 4 ? rows[3].id : null };
  }

  async send(user: string, id: string, input: PixInput) {
    const amount = BigInt(input.cents);
    if (amount > MAX_BANK_BALANCE) throw new BadRequestException('Valor fora do limite permitido.');
    const recipientKey = input.recipientKey.toLowerCase();
    const requestId = input.requestId;
    return this.db.$transaction(async tx => {
      const [sender] = await tx.$queryRaw<{ key: string; name: string }[]>`
        SELECT a.pix_key AS key,c.name FROM users u JOIN characters c ON c.id=u.selected_character_id
        JOIN bank_accounts a ON a.character_id=c.id
        WHERE u.id=${user}::uuid AND c.user_id=u.id AND c.id=${id}::uuid FOR UPDATE OF u`;
      if (!sender) throw missing();
      const senderKey = sender.key;
      if (senderKey === recipientKey) throw new BadRequestException('Escolha outro personagem.');
      const prior = await tx.bankTransfer.findUnique({ where: { senderKey_requestId: { senderKey, requestId } } });
      if (prior) {
        if (prior.recipientKey !== recipientKey || prior.amount !== amount)
          throw new ConflictException('Identificador já usado em outro Pix.');
        return receipt(prior);
      }
      // Opposite transfers acquire the same two locks in the same order.
      const accounts = await tx.$queryRaw<{ key: string; balance: bigint; name: string }[]>`
        SELECT a.pix_key AS key,a.balance,c.name FROM bank_accounts a JOIN characters c ON c.id=a.character_id
        WHERE a.pix_key IN (${senderKey}::uuid,${recipientKey}::uuid) ORDER BY a.pix_key FOR UPDATE OF a`;
      const from = accounts.find(a => a.key === senderKey);
      const to = accounts.find(a => a.key === recipientKey);
      if (!from || !to) throw missing();
      if (amount > from.balance) throw new ConflictException('Saldo bancário insuficiente.');
      if (to.balance > MAX_BANK_BALANCE - amount)
        throw new ConflictException('Saldo do destinatário fora do limite permitido.');
      await tx.bankAccount.update({ where: { pixKey: senderKey }, data: { balance: { decrement: amount } } });
      await tx.bankAccount.update({ where: { pixKey: recipientKey }, data: { balance: { increment: amount } } });
      return receipt(await tx.bankTransfer.create({
        data: { senderKey, recipientKey, requestId, amount, senderName: from.name, recipientName: to.name },
      }));
    }, { isolationLevel: 'ReadCommitted' });
  }
}

@Controller('bank/:id') @UseGuards(AccessGuard)
class BankController {
  constructor(private readonly bank: Bank) {}
  @Get() @Header('Cache-Control', 'private, no-store')
  account(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string) {
    return this.bank.account(user, id);
  }
  @Get('recipients') @Header('Cache-Control', 'private, no-store')
  search(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string, @Query() q: Search) {
    return this.bank.search(user, id, q);
  }
  @Get('history') @Header('Cache-Control', 'private, no-store')
  history(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string, @Query() q: Page) {
    return this.bank.history(user, id, q);
  }
  @Post('pix') @Throttle({ default: { limit: 30, ttl: 60000 } }) @Header('Cache-Control', 'no-store')
  send(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string, @Body() input: PixInput) {
    return this.bank.send(user, id, input);
  }
  @Post('notifications/:transfer/read')
  read(@UserId() user: string, @Param('id', ParseUUIDPipe) id: string, @Param('transfer', ParseUUIDPipe) t: string) {
    return this.bank.acknowledge(user, id, t);
  }
}

@Module({ imports: [AuthModule], providers: [Bank], controllers: [BankController] })
export class BankModule {}
