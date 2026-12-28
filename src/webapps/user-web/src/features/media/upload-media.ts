import { nextPollDelay, PROCESSING_POLL } from './processing-poll';
import type { ErrorEnvelope, MediaAsset, MediaKind, StartUploadResponse } from './types';

export class MediaUploadError extends Error {
  readonly envelope: ErrorEnvelope | null;

  constructor(message: string, envelope: ErrorEnvelope | null = null) {
    super(message);
    this.name = 'MediaUploadError';
    this.envelope = envelope;
  }
}

async function readEnvelope(response: Response): Promise<ErrorEnvelope | null> {
  try {
    return (await response.json()) as ErrorEnvelope;
  } catch {
    return null;
  }
}

async function assertOk(response: Response): Promise<void> {
  if (response.ok) {
    return;
  }

  const envelope = await readEnvelope(response);
  throw new MediaUploadError(envelope?.message ?? 'The media upload failed.', envelope);
}

export async function uploadMedia(file: File, kind: MediaKind): Promise<MediaAsset> {
  const start = await fetch('/media/uploads', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      kind,
      fileName: file.name,
      contentType: file.type,
      sizeBytes: file.size,
    }),
  });
  await assertOk(start);
  const ticket = (await start.json()) as StartUploadResponse;

  const put = await fetch(ticket.uploadUrl, {
    method: 'PUT',
    headers: ticket.requiredHeaders,
    body: file,
  });
  if (!put.ok) {
    throw new MediaUploadError('The file could not be stored.');
  }

  const complete = await fetch(`/media/${ticket.mediaId}/complete`, { method: 'POST' });
  await assertOk(complete);
  let asset = (await complete.json()) as MediaAsset;

  let waitedMs = 0;
  let delayMs: number = PROCESSING_POLL.initialDelayMs;
  while (asset.status !== 'Ready' && asset.status !== 'Failed' && waitedMs < PROCESSING_POLL.timeoutMs) {
    const waitMs = Math.min(delayMs, PROCESSING_POLL.timeoutMs - waitedMs);
    await new Promise((resolve) => setTimeout(resolve, waitMs));
    waitedMs += waitMs;
    delayMs = nextPollDelay(delayMs);
    const metadata = await fetch(`/media/${ticket.mediaId}`);
    await assertOk(metadata);
    asset = (await metadata.json()) as MediaAsset;
  }

  if (asset.status === 'Failed') {
    throw new MediaUploadError(asset.failureReason ?? 'Media processing failed.');
  }

  if (asset.status !== 'Ready') {
    throw new MediaUploadError('Media processing did not finish.');
  }

  return asset;
}
