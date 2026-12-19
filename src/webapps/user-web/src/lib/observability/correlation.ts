export const CORRELATION_HEADER = 'X-Correlation-Id';

const CORRELATION_ID_PATTERN = /^[a-zA-Z0-9._:-]{1,128}$/;

export function resolveCorrelationId(incomingHeaders?: Headers | null): string {
  const existing = incomingHeaders?.get(CORRELATION_HEADER)?.trim();
  if (existing && CORRELATION_ID_PATTERN.test(existing)) {
    return existing;
  }
  return crypto.randomUUID();
}
