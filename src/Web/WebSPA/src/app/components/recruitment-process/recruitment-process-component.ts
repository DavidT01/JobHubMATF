import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { RoundEditorDialogComponent } from '../round-editor-dialog/round-editor-dialog.component';
import { RecruitmentProcessService } from '../../core/services/recruitment-process/recruitment-process-service';
import { RecruitmentProcessDto } from '../../core/models/recruitment-process-dto';
import { CreateProcessCommandDto } from '../../core/models/create-process-command-dto';
import { PageHeaderComponent } from '../../shared/page-header/page-header.component';

@Component({
  selector: 'app-recruitment-process-component',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatCardModule, MatDialogModule, PageHeaderComponent],
  templateUrl: './recruitment-process-component.html',
  styleUrls: ['./recruitment-process-component.scss']
})
export class RecruitmentProcessComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private recruitmentService = inject(RecruitmentProcessService);
  private dialog = inject(MatDialog);

  jobId: string = '';
  process = signal<RecruitmentProcessDto | null>(null);
  loading = signal<boolean>(true);
  activating = signal<boolean>(false);
  error = signal<string | null>(null);

  ngOnInit(): void {
    this.jobId = this.route.snapshot.paramMap.get('jobId') || '';
    
    if (this.jobId) {
      this.loadProcess();
    } else {
      this.router.navigate(['/']);
    }
  }

  loadProcess(): void {
    this.loading.set(true);
    this.error.set(null);

    this.recruitmentService.getProcessByJobId(this.jobId).pipe(
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: process => this.process.set(process),
      error: (error: unknown) => {
        this.process.set(null);
        if (!(error instanceof HttpErrorResponse) || error.status !== 404) {
          this.error.set(this.resolveErrorMessage(error));
        }
      }
    });
  }

  initializeProcess(): void {
    this.loading.set(true);
    this.error.set(null);

    const command: CreateProcessCommandDto = { jobId: this.jobId };

    this.recruitmentService.createProcess(command).pipe(
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: () => this.loadProcess(),
      error: (error: unknown) => this.error.set(this.resolveErrorMessage(error))
    });
  }

  activateProcess(): void {
    const process = this.process();
    if (!process || process.isActive) return;

    this.activating.set(true);
    this.error.set(null);

    this.recruitmentService.activateProcess(process.id).pipe(
      finalize(() => this.activating.set(false))
    ).subscribe({
      next: activated => this.process.set(activated),
      error: (error: unknown) => this.error.set(this.resolveErrorMessage(error))
    });
  }

  private resolveErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      switch (error.status) {
        case 400: return 'The recruitment process request is invalid.';
        case 403: return 'You do not have permission to manage this recruitment process.';
        case 404: return 'The job or recruitment process could not be found.';
        case 409: return 'The recruitment process could not be changed because it is already in use.';
        case 503: return 'The recruitment service or a required service is temporarily unavailable.';
        case 0: return 'We could not reach the recruitment service. Please try again.';
      }
    }
    return 'Could not load the recruitment process. Please try again.';
  }

  editRounds(): void {
    const p = this.process();
    if (!p) return;

    const dialogRef = this.dialog.open(RoundEditorDialogComponent, {
      width: '600px',
      data: { processId: p.id, rounds: p.rounds, isActive: p.isActive }
    });

    dialogRef.afterClosed().subscribe(result => {
      if (result === true) {
        this.loadProcess();
      }
    });
  }

  viewRoundCandidates(selectionRoundId: string | undefined): void {
    if (!selectionRoundId) return;

    this.router.navigate(['recruitment-processes', this.jobId, 'rounds', selectionRoundId]);
  }
}
