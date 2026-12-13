export interface CandidateProgressDto {
    id: string;
    candidateProfileId: string;
    candidateName?: string;
    candidateUserId?: string;
    recruitmentProcessId: string;
    currentSelectionRoundId?: string;
    status: string | number;
}
