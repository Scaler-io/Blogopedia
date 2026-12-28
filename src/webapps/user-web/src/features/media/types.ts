export type MediaKind = 'Cover' | 'Attachment' | 'Avatar';

export interface MediaAsset {
  mediaId: string;
  ownerId: string;
  ownerTenant: string;
  kind: MediaKind;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: string;
  originalUrl: string;
  thumbnailUrl: string | null;
  coverUrl: string | null;
  width: number | null;
  height: number | null;
  createdAt: string;
  processedAt: string | null;
  failureReason: string | null;
}

export interface StartUploadResponse {
  mediaId: string;
  uploadUrl: string;
  requiredHeaders: Record<string, string>;
  expiresAt: string;
}

export interface ErrorEnvelope {
  traceId: string;
  code: string;
  message: string;
  details: Array<{ field: string; issue: string }>;
}
