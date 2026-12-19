const WORDS_PER_MINUTE = 200;

export function estimateReadingMinutes(markdown: string): number {
  const words = markdown
    .trim()
    .split(/\s+/)
    .filter((word) => word.length > 0).length;
  return Math.max(1, Math.round(words / WORDS_PER_MINUTE));
}

export function formatReadingTime(markdown: string): string {
  return `${estimateReadingMinutes(markdown)} min read`;
}
