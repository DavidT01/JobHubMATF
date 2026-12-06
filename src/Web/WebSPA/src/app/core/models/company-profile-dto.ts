export interface CompanyProfileDto {
  id: string,
  userId: string,
  companyName: string,
  description: string | null,
  location: string | null,
  contactEmail: string,
  contactPhone: string,
  websiteUrl?: string | null;
  linkedInUrl?: string | null;
  logoUrl?: string | null;
}
