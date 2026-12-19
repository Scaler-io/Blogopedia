import { describe, expect, it } from 'vitest';
import { estimateReadingMinutes, formatReadingTime } from '@/lib/format/reading-time';

describe('reading time', () => {
  it('rounds to whole minutes at 200 words per minute and never drops below one', () => {
    expect(estimateReadingMinutes('')).toBe(1);
    expect(estimateReadingMinutes(Array.from({ length: 1000 }, () => 'word').join(' '))).toBe(5);
    expect(formatReadingTime('short body')).toBe('1 min read');
  });
});
