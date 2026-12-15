import { bootstrapApplication } from '@angular/platform-browser';
import { ApplicationsService } from './app/core/services/applications/applications-service';
import { CandidateProfileService } from './app/core/services/candidate-profile/candidate-profile-service';
import { ApplicationsPreview } from './preview/applications-preview';
import { PreviewApplicationsService } from './preview/preview-applications-service';
import { PreviewCandidateProfileService } from './preview/preview-candidate-profile-service';

// This entry point is selected only by the explicit preview build configuration.
bootstrapApplication(ApplicationsPreview, {
  providers: [
    { provide: ApplicationsService, useClass: PreviewApplicationsService },
    { provide: CandidateProfileService, useClass: PreviewCandidateProfileService },
  ],
}).catch(error => console.error(error));
