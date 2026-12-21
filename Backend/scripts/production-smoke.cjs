const { randomBytes, randomUUID } = require('node:crypto');
const { inspect, readNeon, CheckError, report } = require('./neon.cjs');

function publicOrigin() {
  const value = process.env.ARTIGO33_PRODUCTION_API_URL;
  if (!value?.trim()) throw new CheckError('Variável ausente: ARTIGO33_PRODUCTION_API_URL.');
  let url;
  try { url = new URL(value); } catch { throw new CheckError('ARTIGO33_PRODUCTION_API_URL inválida.'); }
  if (url.protocol !== 'https:' || !/^(?:[a-z0-9-]+\.)+[a-z][a-z0-9-]*$/i.test(url.hostname) ||
      /\.(localhost|local)$/i.test(url.hostname) || url.username || url.password || url.search || url.hash ||
      url.pathname !== '/') {
    throw new CheckError('ARTIGO33_PRODUCTION_API_URL deve ser a origem pública HTTPS da API.');
  }
  return url.origin;
}

function requireValue(condition, message) {
  if (!condition) throw new CheckError(message);
}

async function run() {
  const origin = publicOrigin();
  const urls = await inspect(true);

  async function call(method, path, expected, body, token) {
    const headers = { accept: 'application/json' };
    if (body !== undefined) headers['content-type'] = 'application/json';
    if (token) headers.authorization = `Bearer ${token}`;
    let response;
    try {
      response = await fetch(origin + path, {
        method, headers, redirect: 'error', signal: AbortSignal.timeout(20000),
        body: body === undefined ? undefined : JSON.stringify(body),
      });
    } catch {
      throw new CheckError(`Falha HTTPS em ${method} ${path.replace(/[a-f0-9-]{36}/g, ':id')}.`);
    }
    requireValue(response.status === expected,
      `HTTP ${response.status} em ${method} ${path.replace(/[a-f0-9-]{36}/g, ':id')}. Esperado: ${expected}.`);
    if (expected === 204 || expected >= 400) {
      await response.body?.cancel();
      return;
    }
    return response.json();
  }

  async function tokens(path, body) {
    const result = await call('POST', path, path === '/auth/register' ? 201 : 200, body);
    requireValue(typeof result?.accessToken === 'string' && typeof result.refreshToken === 'string', 'Resposta de autenticação inválida.');
    return result;
  }

  const health = await call('GET', '/health', 200);
  requireValue(health?.status === 'ok', 'Health check retornou um estado inesperado.');
  console.log('HTTPS e GET /health verificados.');

  const suffix = randomUUID().replace(/-/g, '').slice(0, 14);
  const password = randomBytes(32).toString('base64url');
  const owner = { email: `smoke_owner_${suffix}@example.test`, username: `smoke_o_${suffix}`, password };
  const other = { email: `smoke_other_${suffix}@example.test`, username: `smoke_x_${suffix}`, password };
  const sessions = new Set();

  async function signIn(path, body) {
    const session = await tokens(path, body);
    sessions.add(session.refreshToken);
    return session;
  }

  try {
    const registered = await signIn('/auth/register', owner);
    const outsider = await signIn('/auth/register', other);
    const login = await signIn('/auth/login', { email: owner.email, password });
    const rotated = await signIn('/auth/refresh', { refreshToken: login.refreshToken });
    sessions.delete(login.refreshToken);
    requireValue(rotated.refreshToken !== login.refreshToken, 'O refresh token não foi rotacionado.');
    const access = rotated.accessToken;
    const profile = await call('GET', '/auth/me', 200, undefined, access);
    const registeredProfile = await call('GET', '/auth/me', 200, undefined, registered.accessToken);
    requireValue(profile.email === owner.email && profile.id === registeredProfile.id, 'Identidade da sessão divergente.');
    console.log('Registro, login e renovação verificados.');

    const character = await call('POST', '/characters', 201, { requestId: randomUUID(),
      name: 'Smoke ARTIGO33', appearance: { body: 1, hair: 1, outfitColor: '#334455' },
    }, access);
    requireValue(typeof character.id === 'string' && /^[a-f0-9-]{36}$/i.test(character.id), 'Personagem sem UUID válido.');
    const id = character.id;
    await call('POST', `/characters/${id}/select`, 200, undefined, access);
    const profileAfter = await call('GET', '/auth/me', 200, undefined, access);
    requireValue(profileAfter.selectedCharacterId === id, 'Seleção não persistida na API.');

    const xp = await call('GET', `/progression/${id}`, 200, undefined, access);
    const wallet = await call('GET', `/economy/${id}`, 200, undefined, access);
    requireValue(xp.level === 1 && xp.currentXp === 0 && xp.totalXp === 0 && xp.xpToNextLevel === 100 && wallet.money === 0,
      'XP e saldo iniciais divergentes.');

    for (const path of [`/characters/${id}`, `/progression/${id}`, `/economy/${id}`, `/inventory/${id}`]) {
      await call('GET', path, 404, undefined, outsider.accessToken);
    }
    await call('PATCH', `/characters/${id}`, 404, { appearanceVersion: character.appearanceVersion, appearance: character.appearance }, outsider.accessToken);
    await call('POST', `/characters/${id}/select`, 404, undefined, outsider.accessToken);
    await call('PATCH', `/characters/${id}`, 400, { appearanceVersion: character.appearanceVersion, appearance: character.appearance, money: 1, totalXp: 1 }, access);

    await readNeon(urls.direct, async client => {
      const { rows } = await client.query(
        `SELECT u.selected_character_id, c.level, c.current_xp, c.total_xp, c.money,
                u.password_hash LIKE '$argon2id$%' AS password_hashed
         FROM public.users u JOIN public.characters c ON c.user_id = u.id
         WHERE u.id = $1 AND c.id = $2`, [profile.id, id]);
      const row = rows[0];
      requireValue(row?.selected_character_id === id && row.password_hashed &&
        row.level === xp.level && row.current_xp === xp.currentXp && row.total_xp === xp.totalXp && row.money === wallet.money,
      'Os dados da API divergem dos dados do endpoint Neon confirmado.');
    });
    console.log('Criação, seleção, propriedade, XP, dinheiro e persistência Neon verificados.');

    await call('POST', '/auth/logout', 204, { refreshToken: rotated.refreshToken });
    sessions.delete(rotated.refreshToken);
    await call('GET', '/auth/me', 401, undefined, access);
    console.log('Logout e revogação verificados. A execução preservou os registros de teste para auditoria.');
  } finally {
    await Promise.allSettled([...sessions].map(refreshToken => call('POST', '/auth/logout', 204, { refreshToken })));
  }
}
void run().catch(report);
