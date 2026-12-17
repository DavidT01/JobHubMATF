import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';

import { CompanyProfileDto } from '../../models/company-profile-dto';
import { CompanyProfileService } from './company-profile-service';

describe('CompanyProfileService', () => {
  let service: CompanyProfileService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(CompanyProfileService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('loads a company profile by profile ID', () => {
    const profileId = 'company-profile-id';
    const expected: CompanyProfileDto = {
      id: profileId,
      userId: 'company-user-id',
      companyName: 'Example Company',
      description: null,
      location: null,
      contactEmail: 'contact@example.com',
      contactPhone: '',
      websiteUrl: null,
      linkedInUrl: null,
      logoUrl: null
    };

    service.getProfileById(profileId).subscribe(profile => {
      expect(profile).toEqual(expected);
    });

    const request = http.expectOne(`/api/company-profiles/by-id/${profileId}`);
    expect(request.request.method).toBe('GET');
    request.flush(expected);
  });

  it('deletes the logo through its endpoint', () => {
    service.deleteLogo('company-profile-id').subscribe();

    const request = http.expectOne('/api/company-profiles/company-profile-id/logo');
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
