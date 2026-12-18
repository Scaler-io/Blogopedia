import { mapAuthUser } from './auth-user.mapper';

describe('mapAuthUser', () => {
  it('returns null without a subject', () => {
    expect(mapAuthUser(null)).toBeNull();
    expect(mapAuthUser({ email: 'a@b.c' })).toBeNull();
  });

  it('wraps single role and permission claims in arrays', () => {
    const user = mapAuthUser({ sub: '1', name: 'Ada', email: 'ada@blogopedia.test', tenant: 'admin', role: 'ADMIN', permission: 'post:review' });

    expect(user).toEqual({
      sub: '1',
      name: 'Ada',
      email: 'ada@blogopedia.test',
      tenant: 'admin',
      roles: ['ADMIN'],
      permissions: ['post:review'],
    });
  });

  it('keeps repeated claims and falls back to the email for the name', () => {
    const user = mapAuthUser({ sub: '1', email: 'ada@blogopedia.test', role: ['ADMIN', 'Content-Manager'], permission: ['a', 'b'] });

    expect(user?.name).toBe('ada@blogopedia.test');
    expect(user?.roles).toEqual(['ADMIN', 'Content-Manager']);
    expect(user?.permissions).toEqual(['a', 'b']);
  });
});
