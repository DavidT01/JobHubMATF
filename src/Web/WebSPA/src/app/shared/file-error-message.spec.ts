import { HttpErrorResponse } from '@angular/common/http';

import { FILE_TOO_LARGE_MESSAGE, getFileErrorMessage } from './file-error-message';

describe('getFileErrorMessage', () => {
  const fallback = 'Something went wrong.';

  it('returns the validation messages from a 400 response', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { File: ['File cannot be empty.', 'Only PNG and JPEG images are allowed.'] } }
    });

    expect(getFileErrorMessage(error, fallback)).toBe('File cannot be empty. Only PNG and JPEG images are allowed.');
  });

  it('returns the size message for a 413 response', () => {
    expect(getFileErrorMessage(new HttpErrorResponse({ status: 413 }), fallback)).toBe(FILE_TOO_LARGE_MESSAGE);
  });

  it('returns the fallback for other errors', () => {
    expect(getFileErrorMessage(new HttpErrorResponse({ status: 403 }), fallback)).toBe(fallback);
    expect(getFileErrorMessage(new Error('network'), fallback)).toBe(fallback);
  });
});
