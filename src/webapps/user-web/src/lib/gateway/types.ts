export interface GatewayErrorDetail {
  field: string;
  issue: string;
}

export interface GatewayErrorEnvelope {
  traceId: string;
  code: string;
  message: string;
  details: GatewayErrorDetail[];
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export class GatewayClientError extends Error {
  public readonly status: number;
  public readonly envelope: GatewayErrorEnvelope;
  public readonly correlationId: string;

  public constructor(status: number, envelope: GatewayErrorEnvelope, correlationId: string) {
    super(envelope.message);
    this.name = 'GatewayClientError';
    this.status = status;
    this.envelope = envelope;
    this.correlationId = correlationId;
  }
}

export function isGatewayErrorEnvelope(payload: unknown): payload is GatewayErrorEnvelope {
  if (typeof payload !== 'object' || payload === null) {
    return false;
  }
  const candidate = payload as Record<string, unknown>;
  return (
    typeof candidate.code === 'string' &&
    typeof candidate.message === 'string' &&
    typeof candidate.traceId === 'string' &&
    Array.isArray(candidate.details)
  );
}
