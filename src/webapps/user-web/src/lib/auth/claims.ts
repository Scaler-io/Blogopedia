export interface AccessTokenClaims {
  sub?: string;
  name?: string;
  email?: string;
  tenant?: string;
  role?: string | string[];
  permission?: string | string[];
}

function asList(value: string | string[] | undefined): string[] {
  if (!value) {
    return [];
  }
  return Array.isArray(value) ? value.filter(Boolean) : [value];
}

export function decodeJwtPayload(token: string): AccessTokenClaims {
  const parts = token.split('.');
  if (parts.length < 2 || !parts[1]) {
    return {};
  }

  try {
    const json = Buffer.from(parts[1], 'base64url').toString('utf8');
    return JSON.parse(json) as AccessTokenClaims;
  } catch {
    return {};
  }
}

export function rolesFromClaims(claims: AccessTokenClaims): string[] {
  return asList(claims.role);
}

export function permissionsFromClaims(claims: AccessTokenClaims): string[] {
  return asList(claims.permission);
}
