import { describe, expect, it } from 'vitest';
import {
  identityAccountCenterUrl,
  identityRegisterUrl,
  userWebAbsoluteUrl,
  withIdentityReturnUrl,
} from '@/lib/auth/identity-links';

describe('identity return links', () => {
  it('builds an absolute User web return URL from the current path', () => {
    expect(userWebAbsoluteUrl('http://localhost:4301/', '/studio?tab=drafts')).toBe(
      'http://localhost:4301/studio?tab=drafts',
    );
    expect(userWebAbsoluteUrl('http://localhost:4301', 'https://evil.example/phish')).toBe(
      'http://localhost:4301/',
    );
  });

  it('appends the return URL to Identity register and account center links', () => {
    expect(identityRegisterUrl('http://localhost:5100/', 'http://localhost:4301/')).toBe(
      'http://localhost:5100/user/account/register?returnUrl=http%3A%2F%2Flocalhost%3A4301%2F',
    );
    expect(
      identityAccountCenterUrl('http://localhost:5100', 'http://localhost:4301/me/bookmarks'),
    ).toBe(
      'http://localhost:5100/user/account/manage?returnUrl=http%3A%2F%2Flocalhost%3A4301%2Fme%2Fbookmarks',
    );
    expect(withIdentityReturnUrl('http://localhost:5100/user/account/register', '/')).toContain(
      'returnUrl=%2F',
    );
  });
});
