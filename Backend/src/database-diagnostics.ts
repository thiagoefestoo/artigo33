const networkCodes = new Set([
  'ENOTFOUND', 'EAI_AGAIN', 'ECONNREFUSED', 'ECONNRESET', 'ETIMEDOUT',
  'CERT_HAS_EXPIRED', 'SELF_SIGNED_CERT_IN_CHAIN', 'DEPTH_ZERO_SELF_SIGNED_CERT',
  'UNABLE_TO_VERIFY_LEAF_SIGNATURE', 'ERR_TLS_CERT_ALTNAME_INVALID',
]);

type DatabaseError = {
  code?: unknown;
  errorCode?: unknown;
  meta?: { code?: unknown; driverAdapterError?: { cause?: { originalCode?: unknown } } };
  cause?: { code?: unknown; originalCode?: unknown };
};

export function databaseDiagnostics(error: unknown) {
  const failure = (error ?? {}) as DatabaseError;
  const codes = [
    failure.code, failure.errorCode, failure.meta?.code,
    failure.meta?.driverAdapterError?.cause?.originalCode,
    failure.cause?.code, failure.cause?.originalCode,
  ].filter((value): value is string =>
    typeof value === 'string' && (/^[A-Z0-9]{5}$/.test(value) || networkCodes.has(value)));

  return { codes: [...new Set(codes)] };
}
