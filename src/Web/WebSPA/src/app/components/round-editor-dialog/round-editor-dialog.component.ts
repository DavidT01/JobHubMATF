import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatDialogRef, MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { FormBuilder, FormGroup, FormArray, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';
import { DragDropModule, CdkDragDrop } from '@angular/cdk/drag-drop';
import { HttpErrorResponse } from '@angular/common/http';
import { RecruitmentProcessService } from '../../core/services/recruitment-process/recruitment-process-service';
import { SelectionRoundDto } from '../../core/models/selection-round-dto';

@Component({
  selector: 'app-round-editor-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatIconModule, DragDropModule],
  templateUrl: './round-editor-dialog.component.html',
  styleUrls: ['./round-editor-dialog.component.scss']
})
export class RoundEditorDialogComponent {
  private fb = inject(FormBuilder);
  private dialogRef = inject(MatDialogRef<RoundEditorDialogComponent>);
  private recruitmentService = inject(RecruitmentProcessService);
  public data: { processId: string, rounds: SelectionRoundDto[]; isActive: boolean } =
    inject(MAT_DIALOG_DATA);

  form!: FormGroup;
  loading = signal<boolean>(false);
  error = signal<string | null>(null);
  processId: string = '';

  constructor() {
    this.processId = this.data.processId;
    this.form = this.fb.group({
      rounds: this.fb.array([])
    });

    if (this.data.rounds && this.data.rounds.length > 0) {
      this.data.rounds.forEach(r => this.addRound(r));
    } else {
      this.addRound(); // add one empty by default
    }
  }

  get rounds() {
    return this.form.get('rounds') as FormArray;
  }

  addRound(round?: SelectionRoundDto) {
    if (this.data.isActive) return;

    const roundGroup = this.fb.group({
      id: [round?.id || null],
      title: [round?.title || '', Validators.required],
      description: [round?.description || '']
    });
    this.rounds.push(roundGroup);
  }

  removeRound(index: number) {
    if (this.data.isActive) return;
    this.rounds.removeAt(index);
  }

  drop(event: CdkDragDrop<any[]>) {
    if (this.data.isActive) return;

    const current = this.rounds.at(event.previousIndex);
    this.rounds.removeAt(event.previousIndex);
    this.rounds.insert(event.currentIndex, current);
  }

  save() {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set(null);
    
    // Map with order index
    const mappedRounds: SelectionRoundDto[] = this.rounds.value.map((r: {
      id: string | null;
      title: string;
      description: string | null;
    }, index: number) => ({
        id: r.id,
        title: r.title,
        description: r.description || undefined,
        orderIndex: index + 1
    }));

    this.recruitmentService.updateRounds(this.processId, mappedRounds).subscribe({
      next: () => {
         this.loading.set(false);
         this.dialogRef.close(true); // Return true means success
      },
      error: (err) => {
         this.loading.set(false);
         this.error.set(this.resolveErrorMessage(err));
      }
    });
  }

  private resolveErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      switch (error.status) {
        case 403: return 'You do not have permission to edit these rounds.';
        case 409: return 'The round structure cannot be changed after the process starts.';
        case 404: return 'The recruitment process could not be found.';
        case 503: return 'The recruitment service is temporarily unavailable.';
        case 0: return 'We could not confirm whether the rounds were saved. Please check before retrying.';
      }
    }
    return 'Could not save the selection rounds. Please try again.';
  }
}