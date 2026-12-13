import { DatePipe, TitleCasePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { catchError, forkJoin, map, of, switchMap } from 'rxjs';

import { ApplicationStatus } from '../../core/models/application-list-item-dto';
import { CandidateApplicationDetailsDto } from '../../core/models/candidate-application-details-dto';
import { CandidateApplicationProgressDto } from '../../core/models/candidate-application-progress-dto';
import { CandidateProfileDto } from '../../core/models/candidate-profile-dto';
import { InterviewScheduleDto } from '../../core/models/interview-schedule-dto';
import { Job } from '../../models/job.model';
import { ApplicationsService } from '../../core/services/applications/applications-service';
import { CandidateProfileService } from '../../core/services/candidate-profile/candidate-profile-service';
import { RecruitmentProcessService } from '../../core/services/recruitment-process/recruitment-process-service';
import { JobService } from '../../services/job.service';
import { StatusChipComponent } from '../../shared/status-chip/status-chip.component';

interface ApplicationViewData {
  application: CandidateApplicationDetailsDto;
  job: Job;
  profile: CandidateProfileDto;
  recruitment: CandidateApplicationProgressDto;
}

type ViewState =
  | { kind: 'loading' }
  | { kind: 'loaded'; data: ApplicationViewData }
  | { kind: 'error'; message: string };

@Component({
  selector: 'app-candidate-application-view',
  imports: [DatePipe, MatButtonModule, MatCardModule, MatDividerModule, MatProgressBarModule, RouterLink, TitleCasePipe,
    StatusChipComponent],
  templateUrl: './candidate-application-view.html',
  styleUrls: ['./candidate-application-view.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CandidateApplicationViewComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly applications = inject(ApplicationsService);
  private readonly profiles = inject(CandidateProfileService);
  private readonly recruitment = inject(RecruitmentProcessService);
  private readonly catalog = inject(JobService);

  protected readonly state = signal<ViewState>({ kind: 'loading' });

  ngOnInit(): void {
    this.route.paramMap.pipe(
      map(params => params.get('applicationId')),
      switchMap(applicationId => applicationId
        ? this.loadApplication(applicationId)
        : of<ViewState>({ kind: 'error', message: 'The application identifier is missing.' })),
      catchError((error: unknown) => of<ViewState>({ kind: 'error', message: this.errorMessage(error) })),
    ).subscribe(state => this.state.set(state));
  }

  protected statusLabel(status: ApplicationStatus): string {
    return {
      Submitted: 'Submitted', InReview: 'In review', Interview: 'Interview',
      Rejected: 'Rejected', Accepted: 'Accepted',
    }[status] ?? 'Unknown status';
  }

  protected roundState(
    roundIndex: number,
    currentRoundId: string | undefined,
    roundId: string | undefined,
  ): 'completed' | 'current' | 'upcoming' {
    const data = this.state();
    if (data.kind !== 'loaded' || !roundId || !currentRoundId) return 'upcoming';

    const currentIndex = data.data.recruitment.process.rounds.findIndex(round => round.id === currentRoundId);
    if (roundId === currentRoundId) return 'current';
    return roundIndex < currentIndex ? 'completed' : 'upcoming';
  }

  protected interviewFor(roundId: string | undefined): InterviewScheduleDto | undefined {
    if (!roundId) return undefined;
    const data = this.state();
    return data.kind === 'loaded'
      ? data.data.recruitment.interviews.find(interview => interview.selectionRoundId === roundId)
      : undefined;
  }

  protected profileName(profile: CandidateProfileDto): string {
    return [profile.firstName, profile.lastName].filter(Boolean).join(' ') || 'Candidate';
  }

  private loadApplication(applicationId: string) {
    return this.applications.getCandidateApplication(applicationId).pipe(
      switchMap(application => forkJoin({
        application: of(application),
        job: this.catalog.getById(application.jobId),
        profile: this.profiles.getProfile(application.candidateUserId),
        recruitment: this.recruitment.getCandidateApplicationProgress(application.id),
      })),
      map(data => ({ kind: 'loaded', data } as ViewState)),
    );
  }

  private errorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      switch (error.status) {
        case 401: return 'Please sign in again to view this application.';
        case 403: return 'You are not allowed to view this application.';
        case 404: return 'The application or its recruitment progress could not be found.';
        case 0: return 'Unable to connect. Check your connection and try again.';
      }
    }
    return 'The application details could not be loaded.';
  }
}

