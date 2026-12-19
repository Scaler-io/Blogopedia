/**
 * Gateway authorization policy names. Mirrors `GatewayPolicyName` in Gateway.Api:
 * `anonymous`, `default`, or `tenant:<tenant>|perm:<permission>|perm:<permission>`.
 */
export type AuthPolicyMode = 'inherit' | 'anonymous' | 'default' | 'custom';

export interface AuthPolicySelection {
  mode: AuthPolicyMode;
  tenant: string | null;
  permissions: string[];
}

const TENANT_PREFIX = 'tenant:';
const PERMISSION_PREFIX = 'perm:';
const SEPARATOR = '|';

export function parsePolicyName(name: string | null | undefined): AuthPolicySelection {
  const value = name?.trim();
  if (!value) {
    return { mode: 'inherit', tenant: null, permissions: [] };
  }

  const lowered = value.toLowerCase();
  if (lowered === 'anonymous' || lowered === 'default') {
    return { mode: lowered, tenant: null, permissions: [] };
  }

  let tenant: string | null = null;
  const permissions: string[] = [];
  for (const segment of value.split(SEPARATOR).map(part => part.trim())) {
    if (segment.toLowerCase().startsWith(TENANT_PREFIX)) {
      tenant = segment.slice(TENANT_PREFIX.length);
    } else if (segment.toLowerCase().startsWith(PERMISSION_PREFIX)) {
      permissions.push(segment.slice(PERMISSION_PREFIX.length));
    }
  }
  return { mode: 'custom', tenant, permissions };
}

/** Returns `null` for "inherit" so the route has no policy of its own. */
export function buildPolicyName(selection: AuthPolicySelection): string | null {
  switch (selection.mode) {
    case 'inherit':
      return null;
    case 'anonymous':
    case 'default':
      return selection.mode;
    case 'custom': {
      const segments = [
        ...(selection.tenant ? [`${TENANT_PREFIX}${selection.tenant}`] : []),
        ...selection.permissions.map(permission => `${PERMISSION_PREFIX}${permission}`),
      ];
      return segments.length ? segments.join(SEPARATOR) : null;
    }
  }
}
