export type Role = 'SuperUser' | 'ProviderUser'
export type Language = 'es' | 'en'

export interface User {
  id: string
  email: string
  fullName: string
  role: Role
  providerId: string | null
  preferredLanguage: Language
  mustChangePassword: boolean
  isActive: boolean
  lastLoginUtc: string | null
}

export interface LoginResponse {
  accessToken: string
  expiresAtUtc: string
  user: User
}

export interface CreatedUserResponse {
  user: User
  temporaryPassword: string
}

export type ProviderStatus = 'Pending' | 'Active' | 'Suspended' | 'Inactive'
export const providerStatuses: ProviderStatus[] = ['Pending', 'Active', 'Suspended', 'Inactive']

export interface Provider {
  id: string
  legalName: string
  tradeName: string | null
  taxId: string
  country: string
  category: string | null
  address: string | null
  city: string | null
  contactName: string
  contactEmail: string
  contactPhone: string | null
  website: string | null
  bankName: string | null
  bankAccountNumber: string | null
  bankInterbankCode: string | null
  bankAccountCurrency: string | null
  status: ProviderStatus
  internalNotes: string | null
  createdUtc: string
  updatedUtc: string
}

export interface ProviderSummary {
  id: string
  legalName: string
  tradeName: string | null
  taxId: string
  country: string
  status: ProviderStatus
  createdUtc: string
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface CreateProviderRequest {
  legalName: string
  tradeName: string | null
  taxId: string
  country: string
  category: string | null
  contactName: string
  contactEmail: string
  contactPhone: string | null
  internalNotes: string | null
}

export interface AdminUpdateProviderRequest {
  legalName: string
  tradeName: string | null
  taxId: string
  country: string
  category: string | null
  internalNotes: string | null
}

export interface UpdateProfileRequest {
  tradeName: string | null
  address: string | null
  city: string | null
  contactName: string
  contactEmail: string
  contactPhone: string | null
  website: string | null
  bankName: string | null
  bankAccountNumber: string | null
  bankInterbankCode: string | null
  bankAccountCurrency: string | null
}

export type DocumentType =
  | 'TaxRegistration'
  | 'BankCertificate'
  | 'LegalRepresentativeId'
  | 'PowerOfAttorney'
  | 'InsurancePolicy'
  | 'Contract'
  | 'Other'

export const documentTypes: DocumentType[] = [
  'TaxRegistration',
  'BankCertificate',
  'LegalRepresentativeId',
  'PowerOfAttorney',
  'InsurancePolicy',
  'Contract',
  'Other',
]

export type DocumentStatus = 'PendingReview' | 'Approved' | 'Rejected'

export interface ProviderDocument {
  id: string
  providerId: string
  documentType: DocumentType
  fileName: string
  contentType: string
  sizeBytes: number
  expiresOn: string | null
  status: DocumentStatus
  reviewComment: string | null
  reviewedUtc: string | null
  uploadedUtc: string
}
