import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';

import { RoundEditorDialogComponent } from './round-editor-dialog.component';
import { environment } from '../../../environments/environment';

describe('RoundEditorDialogComponent', () => {
  let fixture: ComponentFixture<RoundEditorDialogComponent>;
  let component: RoundEditorDialogComponent;
  let http: HttpTestingController;
  const processId = '00000000-0000-0000-0000-000000000001';

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RoundEditorDialogComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            processId,
            isActive: false,
            rounds: [{ id: 'round-1', title: 'Screening', orderIndex: 1 }]
          }
        },
        {
          provide: MatDialogRef,
          useValue: { close: vi.fn() }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(RoundEditorDialogComponent);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('saves round titles and order indexes', () => {
    fixture.detectChanges();
    component.save();

    const request = http.expectOne(
      `${environment.recruitmentApiUrl}/Recruitment/${processId}/rounds`
    );
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual([
      { id: 'round-1', title: 'Screening', description: undefined, orderIndex: 1 }
    ]);
    request.flush(null);
  });

  it('prevents structural changes for an active process', () => {
    component.data.isActive = true;
    fixture.detectChanges();

    component.addRound();
    component.removeRound(0);

    expect(component.rounds.length).toBe(1);
  });
});
