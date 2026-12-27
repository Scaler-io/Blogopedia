import { NextRequest } from 'next/server';
import { describe, expect, it } from 'vitest';
import { SESSION_COOKIE } from '@/lib/auth/constants';
import { proxy } from '../../src/proxy';

describe('User web proxy', () => {
  it('sends anonymous account visits to login with a return URL', () => {
    const response = proxy(new NextRequest('http://localhost:4201/me/bookmarks?tab=saved'));
    expect(response.status).toBe(307);
    expect(response.headers.get('location')).toBe(
      'http://localhost:4201/auth/login?returnUrl=%2Fme%2Fbookmarks%3Ftab%3Dsaved',
    );
    expect(response.headers.get('content-security-policy')).toContain("frame-ancestors 'none'");
  });

  it('lets a session cookie through protected studio routes and sets a CSP nonce', () => {
    const request = new NextRequest('http://localhost:4201/studio', {
      headers: { cookie: `${SESSION_COOKIE}=session-1` },
    });
    const response = proxy(request);
    expect(response.status).toBe(200);
    expect(response.headers.get('content-security-policy')).toMatch(/nonce-/);
    expect(response.headers.get('content-security-policy')).toContain(
      "'sha256-7mu4H06fwDCjmnxxr/xNHyuQC6pLTHr4M2E4jXw5WZs='",
    );
    expect(response.headers.get('content-security-policy')).toContain("form-action 'self'");
  });

  it('leaves public pages open without a session', () => {
    const response = proxy(new NextRequest('http://localhost:4201/posts/hello'));
    expect(response.status).toBe(200);
  });
});
