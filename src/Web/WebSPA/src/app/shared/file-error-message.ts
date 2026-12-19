import { HttpErrorResponse } from '@angular/common/http';

/** Same limit as the Profile API upload validators. */
export const MAX_UPLOAD_SIZE_BYTES = 5 * 1024 * 1024;
export const FILE_TOO_LARGE_MESSAGE = 'The file is too large. The maximum size is 5 MB.';

/** Turns a failed upload or delete request into a message the user can read. */
export function getFileErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 413) {
      return FILE_TOO_LARGE_MESSAGE;
    }

    const errors = error.error?.errors as Record<string, string[]> | undefined;
    if (error.status === 400 && errors) {
      const messages = Object.values(errors).flat();
      if (messages.length > 0) {
        return messages.join(' ');
      }
    }
  }

  return fallback;
}
