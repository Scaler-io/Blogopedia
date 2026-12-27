import { describe, expect, it } from 'vitest';
import { isProtectedPath, sanitizeReturnUrl } from '@/lib/auth/return-url';

describe('sanitizeReturnUrl', () => {
  it('keeps relative paths and rejects open redirects', () => {
    expect(sanitizeReturnUrl('/me/bookmarks')).toBe('/me/bookmarks');
    expect(sanitizeReturnUrl('/studio?tab=drafts')).toBe('/studio?tab=drafts');
    expect(sanitizeReturnUrl('https://evil.example/phish')).toBe('/');
    expect(sanitizeReturnUrl('//evil.example')).toBe('/');
    expect(sanitizeReturnUrl('\\windows')).toBe('/');
  });
});

describe('isProtectedPath', () => {
  it('covers account and studio routes only', () => {
    expect(isProtectedPath('/me/bookmarks')).toBe(true);
    expect(isProtectedPath('/notifications')).toBe(true);
    expect(isProtectedPath('/studio/posts')).toBe(true);
    expect(isProtectedPath('/')).toBe(false);
    expect(isProtectedPath('/posts/hello')).toBe(false);
  });
});
