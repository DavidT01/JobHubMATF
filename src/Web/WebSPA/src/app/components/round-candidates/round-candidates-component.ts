import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { finalize } from 'rxjs';

import { CandidateEvaluationDialogComponent } from '../candidate-evaluation-dialog/candidate-evaluation-dialog.component';
import { ScheduleInterviewDialogComponent } from '../schedule-interview-dialog/schedule-interview-dialog.component';
import { ConfirmDialogComponent } from '../confirm-dialog/confirm-dialog-component';
import { CandidateProgressDto } from '../../core/models/candidate-progress-dto';
import { InterviewScheduleDto } from '../../core/models/interview-schedule-dto';
import { RecruitmentProcessDto } from '../../core/models/recruitment-process-dto';
import { RecruitmentProcessService } from '../../core/services/recruitment-process/recruitment-process-service';
import { PageHeaderComponent } from '../../shared/page-header/page-header.component';

@Component({
  selector: 'app-round-candidates',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatCardModule, MatDialogModule, RouterLink, PageHeaderComponent],
  templateUrl: './round-candidates-component.html',
  styleUrl: './round-candidates-component.scss'
})
export class RoundCandidatesComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly recruitmentService = inject(RecruitmentProcessService);
  private readonly dialog = inject(MatDialog);

  readonly candidates = signal<CandidateProgressDto[]>([]);
  readonly schedules = signal<Record<string, InterviewScheduleDto>>({});
  readonly loading = signal(true);
  readonly advancing = signal<Record<string, boolean>>({});
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly process = signal<RecruitmentProcessDto | null>(null);
  private selectionRoundId = '';
  protected jobId = '';

  ngOnInit(): void {
    this.selectionRoundId = this.route.snapshot.paramMap.get('selectionRoundId') ?? '';
    this.jobId = this.route.snapshot.paramMap.get('jobId') ?? '';
    if (!this.selectionRoundId) {
      this.error.set('The selection round could not be identified.');
      this.loading.set(false);
      return;
    }

    this.loadProcess();
    this.loadCandidates();
  }

  openScheduleInterview(candidateProfileId: string): void {
    const dialogRef = this.dialog.open(ScheduleInterviewDialogComponent, {
      width: '600px',
      data: { selectionRoundId: this.selectionRoundId, candidateProfileId }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) this.loadInterviewSchedule(candidateProfileId);
    });
  }

  editInterview(candidateProfileId: string, schedule: InterviewScheduleDto): void {
    const dialogRef = this.dialog.open(ScheduleInterviewDialogComponent, {
      width: '600px',
      data: { selectionRoundId: this.selectionRoundId, candidateProfileId, schedule }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result) this.loadInterviewSchedule(candidateProfileId);
    });
  }

  cancelInterview(candidateProfileId: string, interviewScheduleId: string): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      data: { message: 'Cancel this interview and remove its Google Calendar event?' }
    });

    dialogRef.afterClosed().subscribe(confirmed => {
      if (!confirmed) return;

      this.recruitmentService.cancelInterviewSchedule(interviewScheduleId).subscribe({
        next: () => this.schedules.update(schedules => {
          const { [candidateProfileId]: _, ...remainingSchedules } = schedules;
          return remainingSchedules;
        }),
        error: () => this.error.set('Could not cancel the interview.')
      });
    });
  }

  openCandidateEvaluation(candidateProfileId: string): void {
    this.recruitmentService.getCandidateEvaluations(candidateProfileId, this.selectionRoundId).subscribe({
      next: evaluations => {
        const existingEvaluation = evaluations.find(evaluation => evaluation.selectionRoundId === this.selectionRoundId) ?? null;
        this.dialog.open(CandidateEvaluationDialogComponent, {
          width: '600px',
          data: { selectionRoundId: this.selectionRoundId, candidateProfileId, existingEvaluation }
        });
      },
      error: () => this.error.set('Could not load the candidate evaluation.')
    });
  }

  rejectCandidate(candidate: CandidateProgressDto): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      data: {
        message: 'Reject this candidate? This ends their participation in the recruitment process.',
        confirmLabel: 'Reject candidate'
      }
    });

    dialogRef.afterClosed().subscribe(confirmed => {
      if (!confirmed) return;

      this.recruitmentService.rejectCandidate({
        candidateProfileId: candidate.candidateProfileId,
        recruitmentProcessId: candidate.recruitmentProcessId
      }).subscribe({
        next: progress => {
          this.notice.set(`${this.candidateName(candidate)} was rejected.`);
          this.replaceTerminalCandidate(progress);
        },
        error: () => this.error.set('Could not reject the candidate.')
      });
    });
  }

  hireCandidate(candidate: CandidateProgressDto): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      data: {
        message: 'Mark this candidate as hired? This ends their recruitment process.',
        confirmLabel: 'Mark as hired'
      }
    });

    dialogRef.afterClosed().subscribe(confirmed => {
      if (!confirmed) return;

      this.recruitmentService.hireCandidate({
        candidateProfileId: candidate.candidateProfileId,
        recruitmentProcessId: candidate.recruitmentProcessId
      }).subscribe({
        next: progress => {
          this.notice.set(`${this.candidateName(candidate)} was marked as hired.`);
          this.replaceTerminalCandidate(progress);
        },
        error: () => this.error.set('Could not mark the candidate as hired.')
      });
    });
  }

  isInProgress(candidate: CandidateProgressDto): boolean {
    return candidate.status === 'InProgress';
  }

  advanceCandidate(candidate: CandidateProgressDto): void {
    this.performAdvance(candidate);
  }

  advancementLabel(): string {
    return this.isLastRound() ? 'Complete recruitment process' : 'Move to next round';
  }

  isLastRound(): boolean {
    const rounds = [...(this.process()?.rounds ?? [])].sort((a, b) => a.orderIndex - b.orderIndex);
    return rounds.length > 0 && rounds.at(-1)?.id === this.selectionRoundId;
  }

  private performAdvance(candidate: CandidateProgressDto): void {
    this.error.set(null);
    this.notice.set(null);
    this.advancing.update(states => ({ ...states, [candidate.candidateProfileId]: true }));

    this.recruitmentService.advanceCandidate({
      candidateProfileId: candidate.candidateProfileId,
      recruitmentProcessId: candidate.recruitmentProcessId
    }).pipe(
      finalize(() => this.advancing.update(states => ({
        ...states,
        [candidate.candidateProfileId]: false
      })))
    ).subscribe({
      next: progress => {
        const message = progress.status === 'Completed'
          ? `${this.candidateName(candidate)} completed the recruitment process.`
          : `${this.candidateName(candidate)} was moved to the next round.`;
        this.notice.set(message);
        this.loadCandidates();
      },
      error: (error: unknown) => {
        this.error.set(this.resolveAdvanceError(error));
      }
    });
  }

  private loadProcess(): void {
    if (!this.jobId) return;
    this.recruitmentService.getProcessByJobId(this.jobId).subscribe({
      next: process => this.process.set(process),
      error: () => this.process.set(null)
    });
  }

  candidateName(candidate: CandidateProgressDto): string {
    return candidate.candidateName?.trim() || 'Candidate';
  }

  private loadCandidates(): void {
    this.loading.set(true);
    this.error.set(null);

    this.recruitmentService.getCandidatesInRound(this.selectionRoundId).pipe(
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: candidates => {
        this.candidates.set(candidates);
        this.schedules.set({});
        candidates.forEach(candidate => this.loadInterviewSchedule(candidate.candidateProfileId));
      },
      error: () => this.error.set('Could not load candidates for this selection round.')
    });
  }

  private loadInterviewSchedule(candidateProfileId: string): void {
    this.recruitmentService.getInterviewSchedule({ candidateProfileId, selectionRoundId: this.selectionRoundId }).subscribe({
      next: schedule => this.schedules.update(schedules => ({ ...schedules, [candidateProfileId]: schedule })),
      error: (error: unknown) => {
        if (!(error instanceof HttpErrorResponse) || error.status !== 404) {
          this.error.set('Could not load the scheduled interview.');
        }
      }
    });
  }

  private replaceTerminalCandidate(progress: CandidateProgressDto): void {
    this.candidates.update(candidates => candidates.filter(candidate =>
      candidate.id !== progress.id));
  }

  private resolveAdvanceError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      switch (error.status) {
        case 400: return 'The candidate or recruitment process could not be found.';
        case 403: return 'You do not have permission to advance this candidate.';
        case 404: return 'The candidate or recruitment process could not be found.';
        case 409: return 'The recruitment process is inactive or the candidate is no longer in progress.';
        case 503: return 'The recruitment service is temporarily unavailable.';
        case 0: return 'We could not confirm whether the candidate moved to the next round.';
      }
    }
    return 'Could not advance the candidate. Please try again.';
  }
}
