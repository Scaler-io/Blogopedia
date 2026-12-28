export const PROCESSING_POLL = {
  initialDelayMs: 250,
  maxDelayMs: 4_000,
  backoffFactor: 1.5,
  timeoutMs: 60_000,
} as const;

export function nextPollDelay(delayMs: number): number {
  return Math.min(Math.round(delayMs * PROCESSING_POLL.backoffFactor), PROCESSING_POLL.maxDelayMs);
}
