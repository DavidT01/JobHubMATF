import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { throwError } from 'rxjs';

import { CompanyProfileComponent } from './company-profile-component';
import { ConfirmDialogComponent } from '../confirm-dialog/confirm-dialog-component';
import { CompanyProfileDto } from '../../core/models/company-profile-dto';
import { CompanyProfileService } from '../../core/services/company-profile/company-profile-service';
import { FILE_TOO_LARGE_MESSAGE } from '../../shared/file-error-message';

describe('CompanyProfileComponent', () => {
  let component: CompanyProfileComponent;
  let fixture: ComponentFixture<CompanyProfileComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CompanyProfileComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CompanyProfileComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('allows an empty description and location when saving a company profile', () => {
    component.form.patchValue({
      companyName: 'Company',
      contactEmail: 'contact@company.example',
      description: '',
      location: ''
    });

    expect(component.form.valid).toBe(true);
    expect(component.form.get('description')?.hasError('required')).toBe(false);
    expect(component.form.get('location')?.hasError('required')).toBe(false);
  });

  it('shows an error and skips the upload when the logo is larger than 5 MB', () => {
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({} as MatDialogRef<unknown>);
    const upload = vi.spyOn(TestBed.inject(CompanyProfileService), 'uploadLogo');
    component.profileData.set({ id: 'profile-1' } as CompanyProfileDto);
    const input = { files: [new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'big.png')], value: 'big.png' };

    component.onLogoSelected({ target: input });

    expect(upload).not.toHaveBeenCalled();
    expect(input.value).toBe('');
    expect(open).toHaveBeenCalledWith(ConfirmDialogComponent,
      expect.objectContaining({ data: expect.objectContaining({ message: FILE_TOO_LARGE_MESSAGE }) }));
  });

  it('shows the server validation message when the logo upload fails', () => {
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({} as MatDialogRef<unknown>);
    vi.spyOn(TestBed.inject(CompanyProfileService), 'uploadLogo').mockReturnValue(throwError(() =>
      new HttpErrorResponse({ status: 400, error: { errors: { File: ['File must be a PNG or JPEG image.'] } } })));
    component.profileData.set({ id: 'profile-1' } as CompanyProfileDto);

    component.onLogoSelected({ target: { files: [new File(['content'], 'file')], value: 'file' } });

    expect(open).toHaveBeenCalledWith(ConfirmDialogComponent,
      expect.objectContaining({ data: expect.objectContaining({ message: 'File must be a PNG or JPEG image.' }) }));
  });
});
