import { HttpErrorResponse } from '@angular/common/http';
import { ApiErrorResponse } from '../../core/model/common.model';

function isApiError(value: unknown): value is ApiErrorResponse {
  return !!value && typeof value === 'object' && typeof (value as ApiErrorResponse).message === 'string';
}

/** Readable message from the Blogopedia error envelope, including field issues. */
export function toErrorMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse) || !isApiError(error.error)) {
    return fallback;
  }

  const { message, details } = error.error;
  const issues = (details ?? []).map(detail => (detail.field ? `${detail.field}: ${detail.issue}` : detail.issue));
  return issues.length ? `${message} ${issues.join(' ')}` : message;
}
