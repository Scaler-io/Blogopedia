import { StringMap } from '../../core/model/common.model';

/** Header transforms the route editor shows as rows. Anything else stays in the JSON list. */
export type HeaderTransformKind = 'request-set' | 'request-append' | 'request-remove' | 'response-set' | 'response-remove';

export interface HeaderTransformRow {
  kind: HeaderTransformKind;
  name: string;
  value: string;
}

export const HEADER_TRANSFORM_KINDS: readonly { kind: HeaderTransformKind; label: string; hasValue: boolean }[] = [
  { kind: 'request-set', label: 'Set request header', hasValue: true },
  { kind: 'request-append', label: 'Append request header', hasValue: true },
  { kind: 'request-remove', label: 'Remove request header', hasValue: false },
  { kind: 'response-set', label: 'Set response header', hasValue: true },
  { kind: 'response-remove', label: 'Remove response header', hasValue: false },
];

function sameKeys(transform: StringMap, keys: string[]): boolean {
  const actual = Object.keys(transform).sort();
  return actual.length === keys.length && [...keys].sort().every((key, index) => key === actual[index]);
}

function toRow(transform: StringMap): HeaderTransformRow | null {
  if (sameKeys(transform, ['RequestHeader', 'Set'])) {
    return { kind: 'request-set', name: transform['RequestHeader'], value: transform['Set'] };
  }
  if (sameKeys(transform, ['RequestHeader', 'Append'])) {
    return { kind: 'request-append', name: transform['RequestHeader'], value: transform['Append'] };
  }
  if (sameKeys(transform, ['RequestHeaderRemove'])) {
    return { kind: 'request-remove', name: transform['RequestHeaderRemove'], value: '' };
  }
  if (sameKeys(transform, ['ResponseHeader', 'Set'])) {
    return { kind: 'response-set', name: transform['ResponseHeader'], value: transform['Set'] };
  }
  if (sameKeys(transform, ['ResponseHeaderRemove'])) {
    return { kind: 'response-remove', name: transform['ResponseHeaderRemove'], value: '' };
  }
  return null;
}

export function fromRow(row: HeaderTransformRow): StringMap {
  switch (row.kind) {
    case 'request-set':
      return { RequestHeader: row.name, Set: row.value };
    case 'request-append':
      return { RequestHeader: row.name, Append: row.value };
    case 'request-remove':
      return { RequestHeaderRemove: row.name };
    case 'response-set':
      return { ResponseHeader: row.name, Set: row.value };
    case 'response-remove':
      return { ResponseHeaderRemove: row.name };
  }
}

/** Splits stored transforms into editable header rows and the remaining YARP transforms, keeping order within each list. */
export function splitTransforms(transforms: StringMap[] | null | undefined): { headers: HeaderTransformRow[]; other: StringMap[] } {
  const headers: HeaderTransformRow[] = [];
  const other: StringMap[] = [];
  for (const transform of transforms ?? []) {
    const row = toRow(transform);
    if (row) {
      headers.push(row);
    } else {
      other.push(transform);
    }
  }
  return { headers, other };
}

/** Other transforms run first so path rewrites apply before header changes, matching the import defaults. */
export function joinTransforms(headers: HeaderTransformRow[], other: StringMap[] | null): StringMap[] | null {
  const all = [...(other ?? []), ...headers.filter(row => row.name.trim()).map(fromRow)];
  return all.length ? all : null;
}
