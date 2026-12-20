import { HttpErrorResponse, HttpParams } from '@angular/common/http';

/** Builds query-string parameters and skips empty values. */
export function toParams(values: Record<string, string | number | boolean | null | undefined>): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(values)) {
    if (value !== null && value !== undefined && value !== '') {
      params = params.set(key, String(value));
    }
  }
  return params;
}

/** Turns any API error into a sentence that can be shown to the user. */
export function errorMessage(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) return 'Cannot reach the PayFlow API. Check that the backend is running.';
    const body = err.error;
    if (body && typeof body === 'object') {
      if (body.errors) return (Object.values(body.errors) as string[][]).flat().join(' ');
      if (body.detail) return body.detail as string;
      if (body.title) return body.title as string;
    }
    return `The request failed (${err.status}).`;
  }
  return 'Something went wrong.';
}
