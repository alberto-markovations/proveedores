import { http } from './http'
import type {
  AdminUpdateProviderRequest,
  CreatedUserResponse,
  CreateProviderRequest,
  DocumentStatus,
  DocumentType,
  Language,
  LoginResponse,
  PagedResult,
  Provider,
  ProviderDocument,
  ProviderStatus,
  ProviderSummary,
  UpdateProfileRequest,
  User,
} from './types'

export const identityApi = {
  login: (email: string, password: string) =>
    http.post<LoginResponse>('/api/identity/auth/login', { email, password }),
  me: () => http.get<User>('/api/identity/me'),
  changePassword: (currentPassword: string, newPassword: string) =>
    http.post<LoginResponse>('/api/identity/me/password', { currentPassword, newPassword }),
  changeLanguage: (language: Language) => http.put<void>('/api/identity/me/language', { language }),

  // Super user
  listUsers: (providerId?: string) =>
    http.get<User[]>(`/api/identity/admin/users${providerId ? `?providerId=${providerId}` : ''}`),
  createProviderUser: (body: { email: string; fullName: string; providerId: string; language: Language }) =>
    http.post<CreatedUserResponse>('/api/identity/admin/users', body),
  resetPassword: (userId: string) =>
    http.post<CreatedUserResponse>(`/api/identity/admin/users/${userId}/reset-password`),
  setUserActive: (userId: string, active: boolean) =>
    http.post<User>(`/api/identity/admin/users/${userId}/${active ? 'activate' : 'deactivate'}`),
}

export const providersApi = {
  mine: () => http.get<Provider>('/api/providers/me'),
  updateMine: (body: UpdateProfileRequest) => http.put<Provider>('/api/providers/me', body),
  get: (id: string) => http.get<Provider>(`/api/providers/${id}`),

  // Super user
  list: (params: { search?: string; status?: ProviderStatus | ''; page?: number; pageSize?: number }) => {
    const query = new URLSearchParams()
    if (params.search) query.set('search', params.search)
    if (params.status) query.set('status', params.status)
    query.set('page', String(params.page ?? 1))
    query.set('pageSize', String(params.pageSize ?? 20))
    return http.get<PagedResult<ProviderSummary>>(`/api/providers/admin?${query}`)
  },
  create: (body: CreateProviderRequest) => http.post<Provider>('/api/providers/admin', body),
  update: (id: string, body: AdminUpdateProviderRequest) =>
    http.put<Provider>(`/api/providers/admin/${id}`, body),
  changeStatus: (id: string, status: ProviderStatus) =>
    http.post<Provider>(`/api/providers/admin/${id}/status`, { status }),
}

export const documentsApi = {
  list: (providerId: string) => http.get<ProviderDocument[]>(`/api/documents/providers/${providerId}`),
  upload: (providerId: string, file: File, documentType: DocumentType, expiresOn: string | null) => {
    const form = new FormData()
    form.append('file', file)
    form.append('documentType', documentType)
    if (expiresOn) form.append('expiresOn', expiresOn)
    return http.post<ProviderDocument>(`/api/documents/providers/${providerId}`, form)
  },
  download: (id: string) => http.blob(`/api/documents/${id}/content`),
  remove: (id: string) => http.delete(`/api/documents/${id}`),

  // Super user
  pending: () => http.get<ProviderDocument[]>('/api/documents/admin/pending'),
  review: (id: string, status: Exclude<DocumentStatus, 'PendingReview'>, comment: string | null) =>
    http.post<ProviderDocument>(`/api/documents/admin/${id}/review`, { status, comment }),
}
