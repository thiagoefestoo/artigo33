import 'dotenv/config';
import 'reflect-metadata';
import { Logger } from '@nestjs/common';
import { createApp } from './app';
import { SchemaCompatibilityError } from './database';

async function start() {
  const port = Number(process.env.PORT ?? 3000);
  if (!Number.isInteger(port) || port < 1 || port > 65535) throw new Error('PORT inválida.');
  const app = await createApp();
  app.enableShutdownHooks();
  await app.listen(port, '0.0.0.0');
}

void start().catch(error => {
  new Logger('Bootstrap').error({
    event: 'startup_failed',
    errorType: error instanceof Error ? error.name : 'Unknown',
    ...(error instanceof SchemaCompatibilityError ? { message: error.message } : {}),
  });
  process.exitCode = 1;
});
