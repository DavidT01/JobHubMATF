import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../../environments/environment';
import { CandidateProfileService } from './candidate-profile-service';

describe('CandidateProfileService', () => {
  let service: CandidateProfileService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CandidateProfileService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('downloads the CV from the authorized endpoint as a blob', () => {
    const file = new Blob(['cv'], { type: 'application/pdf' });
    let actual: Blob | undefined;

    service.downloadCv('profile-1').subscribe(result => actual = result);

    const request = http.expectOne(`${environment.profileApiUrl}/candidate-profiles/profile-1/cv`);
    expect(request.request.method).toBe('GET');
    expect(request.request.responseType).toBe('blob');
    request.flush(file);
    expect(actual).toBe(file);
  });

  it('deletes the CV through its endpoint', () => {
    service.deleteCv('profile-1').subscribe();

    const request = http.expectOne(`${environment.profileApiUrl}/candidate-profiles/profile-1/cv`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });

  it('deletes the picture through its endpoint', () => {
    service.deletePicture('profile-1').subscribe();

    const request = http.expectOne(`${environment.profileApiUrl}/candidate-profiles/profile-1/picture`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
