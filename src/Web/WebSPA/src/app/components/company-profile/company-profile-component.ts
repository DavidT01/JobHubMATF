import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { environment } from '../../../environments/environment';

import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';

import { CompanyProfileDto } from '../../core/models/company-profile-dto';
import { CompanyProfileService } from '../../core/services/company-profile/company-profile-service';
import { AuthService } from '../../core/services/auth.service';
import { ConfirmDialogComponent } from '../confirm-dialog/confirm-dialog-component';
import { FILE_TOO_LARGE_MESSAGE, getFileErrorMessage, MAX_UPLOAD_SIZE_BYTES } from '../../shared/file-error-message';

@Component({
  selector: 'app-company-profile-component',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatDialogModule,
    MatIconModule
  ],
  templateUrl: './company-profile-component.html',
  styleUrl: './company-profile-component.scss',
})
export class CompanyProfileComponent implements OnInit {
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private fb = inject(FormBuilder);
  private profileService = inject(CompanyProfileService);
  private authService = inject(AuthService);
  private dialog = inject(MatDialog);
  private currentUserId = '';
  public filesUrl = environment.profileFilesUrl;

  profileData = signal<CompanyProfileDto | null>(null);
  isLoading = signal<boolean>(true);
  isSaving = signal<boolean>(false);
  isEditMode = signal<boolean>(false);

  /** Only the owner sees the edit and delete actions. */
  isOwner = signal<boolean>(false);
  loadError = signal<string | null>(null);

  userId: string = '';
  form!: FormGroup;

  ngOnInit(): void {
    this.initForm();
    this.authService.me().subscribe({
      next: user => {
        // "me" (or the user's own id) opens the editable profile; any other id is read-only.
        this.currentUserId = user.id;
        const profileId = this.route.snapshot.paramMap.get('profileId');
        const requested = this.route.snapshot.paramMap.get('userId');
        if (profileId) {
          this.loadProfile(profileId);
          return;
        }

        this.userId = !requested || requested === 'me' ? user.id : requested;
        this.isOwner.set(this.userId === user.id);
        this.loadProfile();
      },
      error: () => this.router.navigate(['/login'])
    });
  }

  initForm(): void {
    this.form = this.fb.group({
      companyName: ['', Validators.required],
      description: [''],
      location: [''],
      contactEmail: ['', [Validators.required, Validators.email]],
      contactPhone: [''],
      websiteUrl: [''],
      linkedInUrl: ['']
    })
  }

  loadProfile(profileId?: string): void {
    const request = profileId
      ? this.profileService.getProfileById(profileId)
      : this.profileService.getProfile(this.userId);

    request.subscribe({
      next: (data) => {
        this.profileData.set(data);
        this.userId = data.userId;
        this.isOwner.set(data.userId === this.currentUserId);
        this.form.patchValue(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error(err);
        this.isLoading.set(false);
        if (err.status === 404 && this.isOwner()) {
          this.router.navigate(['/']);
        } else if (err.status === 404) {
          this.loadError.set('This profile does not exist.');
        } else if (err.status === 403) {
          this.loadError.set('This profile is only visible to its owner.');
        } else {
          this.loadError.set('The profile could not be loaded. Please try again.');
        }
      }
    });
  }

  onLogoSelected(event: any): void {
    const file = event.target.files[0];
    event.target.value = '';
    const id = this.profileData()?.id;
    if (!file || !id)
      return;

    if (file.size > MAX_UPLOAD_SIZE_BYTES) {
      this.showFileError(FILE_TOO_LARGE_MESSAGE);
      return;
    }

    this.profileService.uploadLogo(id, file).subscribe({
      next: (res) => {
        this.profileData.update(current => current ? { ...current, logoUrl: res.url } : null);
      },
      error: (err) => this.showFileError(getFileErrorMessage(err, 'The logo could not be uploaded. Please try again.'))
    });
  }

  deleteLogo(): void {
    const id = this.profileData()?.id;
    if (!id)
      return;

    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '400px',
      data: { message: 'Are you sure you want to remove your company logo?' }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result === true) {
        this.profileService.deleteLogo(id).subscribe({
          next: () => {
            this.profileData.update(current => current ? { ...current, logoUrl: '' } : null);
          },
          error: (err) => this.showFileError(getFileErrorMessage(err, 'The logo could not be removed. Please try again.'))
        });
      }
    });
  }

  toggleEditMode(): void {
    if (this.isEditMode() && this.profileData()?.id) {
      this.loadProfile();
    }
    this.isEditMode.update(v => !v);
  }

  saveProfile(): void {
    if (this.form.invalid || !this.profileData()?.id || this.isSaving()) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSaving.set(true);
    const formValue = this.form.value;
    const data = {
      ...this.profileData()!,
      ...formValue,
      description: formValue.description || null,
      location: formValue.location || null,
      userId: this.userId
    };
    this.profileService.updateProfile(this.profileData()!.id, data).pipe(
      finalize(() => this.isSaving.set(false)),
    ).subscribe({
      next: () => {
        this.profileData.set(data);
        this.form.patchValue(data);
        this.isEditMode.set(false);
        this.dialog.open(ConfirmDialogComponent, {
          width: '420px',
          data: { message: 'Your profile was updated successfully.', confirmLabel: 'OK', showCancel: false }
        });
      },
      error: () => {
        this.form.markAllAsTouched();
        this.dialog.open(ConfirmDialogComponent, {
          width: '420px',
          data: { message: 'Profile update failed. Please try again.', confirmLabel: 'OK', showCancel: false }
        });
      }
    });
  }

  deleteProfile(): void {
    const id = this.profileData()?.id;
    if (!id)
      return;

    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '400px',
      data: { message: 'Are you sure you want to delete your company profile?\nThis action is permanent.' }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result === true) {
        this.profileService.deleteProfile(id).subscribe({
          next: () => {
            this.router.navigate(['/']);
          }
        });
      }
    });
  }

  private showFileError(message: string): void {
    this.dialog.open(ConfirmDialogComponent, {
      width: '420px',
      data: { message, confirmLabel: 'OK', showCancel: false }
    });
  }
}
