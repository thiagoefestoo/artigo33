import { ForbiddenException } from '@nestjs/common';
import { emailKey } from './passwords';

export class AlphaAccess {
  private readonly privateMode: boolean;
  private readonly allowedEmails: ReadonlySet<string>;

  constructor(env: NodeJS.ProcessEnv = process.env) {
    const mode = env.ALPHA_PRIVATE_MODE?.trim().toLowerCase();
    if (mode !== undefined && mode !== 'true' && mode !== 'false')
      throw new Error('ALPHA_PRIVATE_MODE deve ser true ou false.');

    this.privateMode = mode === 'true';
    const entries = (env.ALPHA_ALLOWED_EMAILS ?? '')
      .split(/[\s,;]+/)
      .map(emailKey)
      .filter(Boolean);
    if (this.privateMode && entries.length === 0)
      throw new Error('ALPHA_ALLOWED_EMAILS deve conter os convidados quando ALPHA_PRIVATE_MODE=true.');
    if (entries.some(email => !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)))
      throw new Error('ALPHA_ALLOWED_EMAILS contém um endereço inválido.');

    this.allowedEmails = new Set(entries);
  }

  isAllowed(email: string): boolean {
    return !this.privateMode || this.allowedEmails.has(emailKey(email));
  }

  assertRegistrationAllowed(email: string): void {
    if (!this.isAllowed(email))
      throw new ForbiddenException('Cadastro disponível apenas para convidados da Alpha.');
  }
}
