export class NeonConfigurationError extends Error {}

export function neonUrls(env: NodeJS.ProcessEnv = process.env) {
  const required = ['DATABASE_URL', 'DIRECT_URL', 'NEON_EXPECTED_HOST'];
  const missing = required.filter(key => !env[key]?.trim());
  if (missing.length) throw new NeonConfigurationError(`Variáveis ausentes: ${missing.join(', ')}.`);

  function parse(key: 'DATABASE_URL' | 'DIRECT_URL') {
    try {
      const url = new URL(env[key]!);
      const mode = url.searchParams.get('sslmode');
      const accepted = new Set(['sslmode', 'channel_binding']);
      if (!['postgres:', 'postgresql:'].includes(url.protocol) || !url.username || !url.password ||
          !/^ep-[a-z0-9-]+(?:\.[a-z0-9-]+)+\.neon\.tech$/.test(url.hostname) ||
          !(url.pathname.length > 1 && !url.pathname.slice(1).includes('/')) ||
          !['require', 'verify-full'].includes(mode ?? '') || url.hash ||
          (url.port && url.port !== '5432') ||
          [...url.searchParams.keys()].some(name => !accepted.has(name) || url.searchParams.getAll(name).length !== 1)) {
        throw new Error();
      }
      return url;
    } catch {
      throw new NeonConfigurationError(`${key} deve ser uma URL PostgreSQL do Neon com TLS e banco explícito.`);
    }
  }

  const direct = parse('DIRECT_URL');
  const pooled = parse('DATABASE_URL');
  const endpoint = direct.hostname.split('.')[0];
  if (direct.hostname !== env.NEON_EXPECTED_HOST!.trim().toLowerCase() || endpoint.endsWith('-pooler') ||
      pooled.hostname !== direct.hostname.replace(endpoint, endpoint + '-pooler') ||
      pooled.pathname !== direct.pathname) {
    throw new NeonConfigurationError('As URLs devem apontar para o mesmo banco no endpoint Neon direto confirmado.');
  }

  return { direct: direct.href, pooled: pooled.href };
}
