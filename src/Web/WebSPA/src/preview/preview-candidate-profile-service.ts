import { Injectable } from '@angular/core';
import { defer, from, Observable } from 'rxjs';

/** Serves the marked sample CV asset instead of calling the Profile service. */
@Injectable()
export class PreviewCandidateProfileService {
  downloadCv(_id: string): Observable<Blob> {
    return defer(() => from(fetch('/preview-cv.txt').then(response => response.blob())));
  }
}
