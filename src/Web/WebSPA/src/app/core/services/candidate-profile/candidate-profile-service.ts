import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

import { CandidateProfileDto } from '../../models/candidate-profile-dto';
import { UrlResponseDto } from '../../models/url-response-dto';

@Injectable({
  providedIn: 'root',
})
export class CandidateProfileService {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.profileApiUrl}/candidate-profiles`;

  getProfile(id: string): Observable<CandidateProfileDto> {
    return this.http.get<CandidateProfileDto>(`${this.api}/${id}`);
  }

  updateProfile(id: string, data: CandidateProfileDto): Observable<void> {
    return this.http.put<void>(`${this.api}/${id}`, data);
  }

  deleteProfile(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/${id}`);
  }

  uploadCv(id: string, file: File): Observable<UrlResponseDto> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<UrlResponseDto>(`${this.api}/${id}/cv`, formData);
  }

  downloadCv(id: string): Observable<Blob> {
    return this.http.get(`${this.api}/${id}/cv`, { responseType: 'blob' });
  }

  deleteCv(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/${id}/cv`);
  }

  uploadPicture(id: string, file: File): Observable<UrlResponseDto> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<UrlResponseDto>(`${this.api}/${id}/picture`, formData);
  }

  deletePicture(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api}/${id}/picture`);
  }
}
