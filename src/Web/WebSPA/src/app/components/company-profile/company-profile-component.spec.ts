import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';

import { CompanyProfileComponent } from './company-profile-component';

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
});
