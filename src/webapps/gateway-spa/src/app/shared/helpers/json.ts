export type JsonParseResult<T> = { ok: true; value: T } | { ok: false; error: string };

export function formatJson(value: unknown): string {
  return value === null || value === undefined ? '' : JSON.stringify(value, null, 2);
}

/** Parses an optional JSON object. Empty text means `null`. Arrays and primitives are rejected. */
export function parseJsonObject<T>(text: string | null | undefined, label: string): JsonParseResult<T | null> {
  if (!text?.trim()) {
    return { ok: true, value: null };
  }

  try {
    const value: unknown = JSON.parse(text);
    if (!value || typeof value !== 'object' || Array.isArray(value)) {
      return { ok: false, error: `${label} must be a JSON object.` };
    }
    return { ok: true, value: value as T };
  } catch {
    return { ok: false, error: `${label} is not valid JSON.` };
  }
}

/** Parses an optional JSON array. Empty text means `null`. */
export function parseJsonArray<T>(text: string | null | undefined, label: string): JsonParseResult<T[] | null> {
  if (!text?.trim()) {
    return { ok: true, value: null };
  }

  try {
    const value: unknown = JSON.parse(text);
    return Array.isArray(value) ? { ok: true, value: value as T[] } : { ok: false, error: `${label} must be a JSON array.` };
  } catch {
    return { ok: false, error: `${label} is not valid JSON.` };
  }
}

/** `key=value` lines to a map. Blank lines are skipped. */
export function linesToMap(text: string | null | undefined): Record<string, string> | null {
  const entries = (text ?? '')
    .split('\n')
    .map(line => line.trim())
    .filter(line => line.length > 0)
    .map(line => {
      const separator = line.indexOf('=');
      return separator < 0 ? [line, ''] : [line.slice(0, separator).trim(), line.slice(separator + 1).trim()];
    })
    .filter(([key]) => key.length > 0);
  return entries.length ? Object.fromEntries(entries) : null;
}

export function mapToLines(map: Record<string, string> | null | undefined): string {
  return Object.entries(map ?? {})
    .map(([key, value]) => `${key}=${value}`)
    .join('\n');
}

/** Comma or newline separated text to a trimmed list, or `null` when empty. */
export function splitList(text: string | null | undefined): string[] | null {
  const items = (text ?? '')
    .split(/[,\n]/)
    .map(item => item.trim())
    .filter(item => item.length > 0);
  return items.length ? items : null;
}

/** Empty strings become `null` so optional API fields are omitted rather than blank. */
export function emptyToNull(value: string | null | undefined): string | null {
  const trimmed = value?.trim();
  return trimmed ? trimmed : null;
}
