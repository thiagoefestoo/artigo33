const networkCodes = new Set(['ENOTFOUND', 'EAI_AGAIN', 'ECONNREFUSED', 'ECONNRESET', 'ETIMEDOUT']);
const tlsCodes = new Set([
  'CERT_HAS_EXPIRED', 'SELF_SIGNED_CERT_IN_CHAIN', 'DEPTH_ZERO_SELF_SIGNED_CERT',
  'UNABLE_TO_VERIFY_LEAF_SIGNATURE', 'ERR_TLS_CERT_ALTNAME_INVALID',
]);

type DatabaseError = {
  code?: unknown;
  errorCode?: unknown;
  meta?: { code?: unknown; driverAdapterError?: { cause?: { originalCode?: unknown; kind?: unknown } } };
  cause?: { code?: unknown; originalCode?: unknown; kind?: unknown };
};

export function isTransientDatabaseError(error: unknown) {
  const failure = (error ?? {}) as DatabaseError;
  const kind = failure.meta?.driverAdapterError?.cause?.kind ?? failure.cause?.kind;
  return (typeof kind === 'string' && ['DatabaseNotReachable', 'ConnectionClosed', 'SocketTimeout'].includes(kind)) ||
    databaseDiagnostics(error).codes.some(code =>
      ['P1001', 'P1002', 'P1008', 'P1017', 'P2024', 'P2028', 'P2034', '40001', '40P01',
        '55P03', '57014', '57P01', '57P02', '57P03'].includes(code) ||
      /^08[A-Z0-9]{3}$/.test(code) || networkCodes.has(code));
}

export function databaseDiagnostics(error: unknown) {
  const pending = [error];
  const visited = new Set<unknown>();
  const codes: string[] = [];
  while (pending.length) {
    const value = pending.pop();
    if (!value || typeof value !== 'object' || visited.has(value)) continue;
    visited.add(value);
    const failure = value as DatabaseError & { errors?: unknown[] };
    for (const code of [failure.code, failure.errorCode, failure.meta?.code,
      failure.meta?.driverAdapterError?.cause?.originalCode, failure.cause?.code, failure.cause?.originalCode]) {
      if (typeof code === 'string' && (/^[A-Z0-9]{5}$/.test(code) || networkCodes.has(code) || tlsCodes.has(code))) codes.push(code);
    }
    if (failure.cause) pending.push(failure.cause);
    if (Array.isArray(failure.errors)) pending.push(...failure.errors);
    const adapterCause = failure.meta?.driverAdapterError?.cause;
    if (adapterCause) pending.push(adapterCause);
  }

  const categories = [
    ['tls', codes.some(code => code === 'P1011' || tlsCodes.has(code))],
    ['authentication', codes.some(code => ['P1000', '28P01', '28000'].includes(code))],
    ['permissions', codes.some(code => ['P1010', '42501'].includes(code))],
    ['missing_table', codes.some(code => ['P2021', '42P01'].includes(code))],
    ['connection', codes.some(code => ['P1001', 'P1002', 'P1017', 'P2024', '57P01', '57P02', '57P03'].includes(code) ||
      /^08[A-Z0-9]{3}$/.test(code) || networkCodes.has(code))],
  ] as const;
  const uniqueCodes = [...new Set(codes)];
  return { codes: uniqueCodes, category: categories.find(([, match]) => match)?.[0] ?? 'unknown' };
}
