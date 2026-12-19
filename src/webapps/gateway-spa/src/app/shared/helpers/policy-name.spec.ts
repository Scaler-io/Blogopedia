import { buildPolicyName, parsePolicyName } from './policy-name';

describe('policy names', () => {
  it('treats an empty name as inherit', () => {
    expect(parsePolicyName(null)).toEqual({ mode: 'inherit', tenant: null, permissions: [] });
    expect(buildPolicyName({ mode: 'inherit', tenant: 'admin', permissions: ['x'] })).toBeNull();
  });

  it('keeps the built-in names', () => {
    expect(parsePolicyName('Anonymous').mode).toBe('anonymous');
    expect(buildPolicyName({ mode: 'default', tenant: null, permissions: [] })).toBe('default');
  });

  it('round-trips tenant and permission segments', () => {
    const name = 'tenant:admin|perm:gateway-config:read|perm:gateway-api:manage';
    const selection = parsePolicyName(name);

    expect(selection).toEqual({ mode: 'custom', tenant: 'admin', permissions: ['gateway-config:read', 'gateway-api:manage'] });
    expect(buildPolicyName(selection)).toBe(name);
  });

  it('returns null for a custom policy with nothing selected', () => {
    expect(buildPolicyName({ mode: 'custom', tenant: null, permissions: [] })).toBeNull();
  });
});
