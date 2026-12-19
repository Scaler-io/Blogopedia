import { AuthUser } from '../model/auth.model';

type Claims = Record<string, unknown>;

/** Role and permission claims are repeated claims: one value arrives as a string, several as an array. */
function toStringArray(value: unknown): string[] {
  if (Array.isArray(value)) {
    return value.filter((item): item is string => typeof item === 'string');
  }
  return typeof value === 'string' && value.length ? [value] : [];
}

function toText(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

/** Maps OIDC claims to the SPA account model. Returns null when no subject is present. */
export function mapAuthUser(claims: Claims | null | undefined): AuthUser | null {
  const sub = toText(claims?.['sub']);
  if (!claims || !sub) {
    return null;
  }

  const email = toText(claims['email']);
  return {
    sub,
    name: toText(claims['name']) || email || sub,
    email,
    tenant: toText(claims['tenant']),
    roles: toStringArray(claims['role']),
    permissions: toStringArray(claims['permission']),
  };
}
