import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { server } from '../../../tests/msw/server';
import { MediaUpload } from './media-upload';
import { PROCESSING_POLL } from './processing-poll';
import type { MediaAsset } from './types';
import { uploadMedia } from './upload-media';

const previous: MediaAsset = {
  mediaId: '11111111-1111-1111-1111-111111111111',
  ownerId: 'user-1',
  ownerTenant: 'user',
  kind: 'Cover',
  fileName: 'previous.jpg',
  contentType: 'image/jpeg',
  sizeBytes: 12,
  status: 'Ready',
  originalUrl: '/media/11111111-1111-1111-1111-111111111111/file',
  thumbnailUrl: null,
  coverUrl: null,
  width: 10,
  height: 10,
  createdAt: '2026-12-28T00:00:00Z',
  processedAt: '2026-12-28T00:00:01Z',
  failureReason: null,
};

describe('MediaUpload', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('runs start, SAS PUT, and complete, then keeps the ready asset', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url === '/media/uploads') {
        return Response.json({
          mediaId: '22222222-2222-2222-2222-222222222222',
          uploadUrl: 'http://127.0.0.1:10000/devstoreaccount1/media/original/222',
          requiredHeaders: { 'x-ms-blob-type': 'BlockBlob', 'Content-Type': 'image/jpeg' },
          expiresAt: '2026-12-28T00:10:00Z',
        });
      }
      if (url.startsWith('http://127.0.0.1:10000/') && init?.method === 'PUT') {
        return new Response(null, { status: 201 });
      }
      if (url.endsWith('/complete')) {
        return Response.json({
          ...previous,
          mediaId: '22222222-2222-2222-2222-222222222222',
          fileName: 'cover.jpg',
          status: 'Ready',
        });
      }
      throw new Error(`Unexpected fetch ${url}`);
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<MediaUpload kind="Cover" accept="image/jpeg" label="Cover image" value={previous} />);
    const file = new File([new Uint8Array([0xff, 0xd8, 0xff])], 'cover.jpg', { type: 'image/jpeg' });
    await userEvent.upload(screen.getByLabelText('Cover image'), file);

    expect(await screen.findByText(/Ready:\s*cover\.jpg/)).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalled();
  });

  it('shows the envelope message and keeps the previous ready asset', async () => {
    server.use(
      http.post('*/media/uploads', () =>
        HttpResponse.json(
          {
            traceId: 'trace-1',
            code: 'media_type_not_allowed',
            message: 'The file type is not allowed for this media kind.',
            details: [],
          },
          { status: 422 },
        ),
      ),
    );

    render(<MediaUpload kind="Cover" accept="image/jpeg" label="Cover image" value={previous} />);
    const file = new File(['nope'], 'cover.jpg', { type: 'image/jpeg' });
    await userEvent.upload(screen.getByLabelText('Cover image'), file);

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'The file type is not allowed for this media kind.',
    );
    expect(screen.getByText(/Ready:\s*previous\.jpg/)).toBeInTheDocument();
  });

  it.each<[string, FlowOverrides, string]>([
    ['the SAS PUT', { put: () => new Response(null, { status: 403 }) }, 'The file could not be stored.'],
    [
      'complete',
      { complete: () => envelope(409, 'media_blob_missing', 'The uploaded file was not found.') },
      'The uploaded file was not found.',
    ],
    [
      'processing',
      { metadata: () => Response.json({ ...uploaded, status: 'Failed', failureReason: 'Image could not be read.' }) },
      'Image could not be read.',
    ],
    [
      'the processing status check',
      { metadata: () => envelope(503, 'unavailable', 'Media is unavailable.') },
      'Media is unavailable.',
    ],
  ])('keeps the previous ready asset when %s fails', async (_step, overrides, message) => {
    stubFlow(overrides);
    render(<MediaUpload kind="Cover" accept="image/jpeg" label="Cover image" value={previous} />);
    await userEvent.upload(screen.getByLabelText('Cover image'), coverFile());

    expect(await screen.findByRole('alert')).toHaveTextContent(message);
    expect(screen.getByText(/Ready:\s*previous\.jpg/)).toBeInTheDocument();
  });

  it('waits for processing to finish', async () => {
    stubFlow({ metadata: () => Response.json({ ...uploaded, status: 'Ready' }) });
    render(<MediaUpload kind="Cover" accept="image/jpeg" label="Cover image" />);
    await userEvent.upload(screen.getByLabelText('Cover image'), coverFile());

    expect(await screen.findByText(/Ready:\s*cover\.jpg/)).toBeInTheDocument();
  });
});

describe('uploadMedia processing wait', () => {
  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  it('backs off between checks and gives up after the timeout', async () => {
    vi.useFakeTimers();
    const checks: number[] = [];
    const startedAt = Date.now();
    stubFlow({
      metadata: () => {
        checks.push(Date.now() - startedAt);
        return Response.json(uploaded);
      },
    });

    const result = expect(uploadMedia(coverFile(), 'Cover')).rejects.toThrow(
      'Media processing did not finish.',
    );
    await vi.advanceTimersByTimeAsync(PROCESSING_POLL.timeoutMs);
    await result;

    const [first = 0, second = 0, third = 0] = checks;
    expect(first).toBe(PROCESSING_POLL.initialDelayMs);
    expect(third - second).toBeGreaterThan(second - first);
    expect(checks.at(-1)).toBe(PROCESSING_POLL.timeoutMs);
  });
});

const uploaded: MediaAsset = {
  ...previous,
  mediaId: '33333333-3333-3333-3333-333333333333',
  fileName: 'cover.jpg',
  status: 'Processing',
};

interface FlowOverrides {
  put?: () => Response;
  complete?: () => Response;
  metadata?: () => Response;
}

function coverFile() {
  return new File([new Uint8Array([0xff, 0xd8, 0xff])], 'cover.jpg', { type: 'image/jpeg' });
}

function envelope(status: number, code: string, message: string) {
  return Response.json({ traceId: 'trace-1', code, message, details: [] }, { status });
}

function stubFlow(overrides: FlowOverrides) {
  const uploadUrl = 'https://storage.test/original';
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url === '/media/uploads') {
        return Response.json({
          mediaId: uploaded.mediaId,
          uploadUrl,
          requiredHeaders: { 'x-ms-blob-type': 'BlockBlob' },
          expiresAt: '2026-12-28T00:10:00Z',
        });
      }
      if (url === uploadUrl) {
        return overrides.put?.() ?? new Response(null, { status: 201 });
      }
      if (url === `/media/${uploaded.mediaId}/complete`) {
        return overrides.complete?.() ?? Response.json(uploaded);
      }
      if (url === `/media/${uploaded.mediaId}`) {
        return overrides.metadata?.() ?? Response.json(uploaded);
      }
      throw new Error(`Unexpected fetch ${url}`);
    }),
  );
}
