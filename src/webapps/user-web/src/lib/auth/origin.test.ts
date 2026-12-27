import { describe, expect, it } from 'vitest';
import { isTrustedOrigin } from '@/lib/auth/origin';

describe('isTrustedOrigin', () => {
  it('allows same-origin mutating requests and anonymous GET traffic', () => {
    expect(
      isTrustedOrigin(
        new Request('http://localhost:4201/api/v1/content/posts', {
          method: 'POST',
          headers: { origin: 'http://localhost:4201' },
        }),
      ),
    ).toBe(true);

    expect(
      isTrustedOrigin(new Request('http://localhost:4201/api/v1/content/posts', { method: 'GET' })),
    ).toBe(true);
  });

  it('rejects a foreign origin', () => {
    expect(
      isTrustedOrigin(
        new Request('http://localhost:4201/api/v1/content/posts', {
          method: 'POST',
          headers: { origin: 'https://evil.example' },
        }),
      ),
    ).toBe(false);
  });
});
