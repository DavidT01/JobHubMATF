import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { throwError } from 'rxjs';

import { CandidateProfileComponent } from './candidate-profile-component';
import { ConfirmDialogComponent } from '../confirm-dialog/confirm-dialog-component';
import { CandidateProfileDto } from '../../core/models/candidate-profile-dto';
import { CandidateProfileService } from '../../core/services/candidate-profile/candidate-profile-service';
import { FILE_TOO_LARGE_MESSAGE } from '../../shared/file-error-message';

describe('CandidateProfile', () => {
  let component: CandidateProfileComponent;
  let fixture: ComponentFixture<CandidateProfileComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CandidateProfileComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CandidateProfileComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('requires a description for each project', () => {
    component.initForm();
    component.addProject();

    const description = component.projectsForms.at(0).get('description');
    expect(description?.hasError('required')).toBe(true);

    description?.setValue('A portfolio project');
    expect(description?.valid).toBe(true);
  });

  it('shows an error and skips the upload when the picture is larger than 5 MB', () => {
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({} as MatDialogRef<unknown>);
    const upload = vi.spyOn(TestBed.inject(CandidateProfileService), 'uploadPicture');
    component.profileData.set({ id: 'profile-1' } as CandidateProfileDto);
    const input = { files: [new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'big.png')], value: 'big.png' };

    component.onPictureSelected({ target: input });

    expect(upload).not.toHaveBeenCalled();
    expect(input.value).toBe('');
    expect(open).toHaveBeenCalledWith(ConfirmDialogComponent,
      expect.objectContaining({ data: expect.objectContaining({ message: FILE_TOO_LARGE_MESSAGE }) }));
  });

  it('shows the server validation message when the CV upload fails', () => {
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({} as MatDialogRef<unknown>);
    vi.spyOn(TestBed.inject(CandidateProfileService), 'uploadCv').mockReturnValue(throwError(() =>
      new HttpErrorResponse({ status: 400, error: { errors: { File: ['File must be a PDF.'] } } })));
    component.profileData.set({ id: 'profile-1' } as CandidateProfileDto);

    component.onCvSelected({ target: { files: [new File(['content'], 'file')], value: 'file' } });

    expect(open).toHaveBeenCalledWith(ConfirmDialogComponent,
      expect.objectContaining({ data: expect.objectContaining({ message: 'File must be a PDF.' }) }));
  });
});
