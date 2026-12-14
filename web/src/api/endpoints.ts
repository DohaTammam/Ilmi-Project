import { http } from './client'
import type {
  AddDependentCodeSentDto,
  ContentPageDto,
  CountryDto,
  DependentAddedDto,
  DisabilityTypeDto,
  EventDto,
  ExhibitionDetailDto,
  ExhibitionNodeDto,
  ExhibitionSummaryDto,
  FamilyDto,
  NotificationDto,
  OnboardingStatusDto,
  OtpPurpose,
  OtpRequestedDto,
  Page,
  PersonDetails,
  RegisteredDto,
  RequestRegistrationCommand,
  RuleDto,
  SessionDto,
  SubmitSupportTicketCommand,
  TicketSubmittedDto,
  TicketTypeDto,
  UnreadCountDto,
  UpdateCategoryDto,
  UpdateDetailDto,
  UpdateMyProfileCommand,
  UpdateSummaryDto,
  UpdateType,
  UserProfileDto,
  UserSettingsDto,
} from './types'

// One function per backend endpoint, grouped by backend module. No endpoint exists here that the backend does not expose.

const get = <T>(url: string, params?: object) => http.get<T>(url, { params }).then((r) => r.data)
const post = <T>(url: string, body?: unknown) => http.post<T>(url, body).then((r) => r.data)
const put = <T>(url: string, body?: unknown) => http.put<T>(url, body).then((r) => r.data)
const del = (url: string) => http.delete(url).then(() => undefined)

/** Users & Identity: AuthController (api/auth). */
export const authApi = {
  requestRegistration: (body: RequestRegistrationCommand) => post<OtpRequestedDto>('/api/auth/register/request', body),
  verifyRegistration: (email: string, code: string) => post<RegisteredDto>('/api/auth/register/verify', { email, code }),
  login: (email: string, password: string) => post<OtpRequestedDto>('/api/auth/login', { email, password }),
  verifyLoginOtp: (email: string, code: string) => post<SessionDto>('/api/auth/login/verify-otp', { email, code }),
  resendOtp: (purpose: OtpPurpose, email: string) => post<OtpRequestedDto>('/api/auth/otp/resend', { purpose, email }),
  forgotPassword: (email: string) => post<void>('/api/auth/password/forgot', { email }),
  resetPassword: (email: string, code: string, newPassword: string) =>
    post<void>('/api/auth/password/reset', { email, code, newPassword }),
  changePassword: (currentPassword: string, newPassword: string) =>
    post<void>('/api/auth/password/change', { currentPassword, newPassword }),
  logout: () => post<void>('/api/auth/logout'),
}

/** Users & Identity: MeController (api/me) and LookupsController. */
export const meApi = {
  getProfile: () => get<UserProfileDto>('/api/me'),
  updateProfile: (body: UpdateMyProfileCommand) => put<UserProfileDto>('/api/me', body),
  getSettings: () => get<UserSettingsDto>('/api/me/settings'),
  updateSettings: (body: UserSettingsDto) => put<UserSettingsDto>('/api/me/settings', body),
  getAccessibilityNeeds: () => get<DisabilityTypeDto[]>('/api/me/accessibility-needs'),
  replaceAccessibilityNeeds: (disabilityTypeIds: number[]) =>
    put<DisabilityTypeDto[]>('/api/me/accessibility-needs', { disabilityTypeIds }),
  getRules: () => get<RuleDto[]>('/api/me/rules'),
}

export const lookupsApi = {
  countries: () => get<CountryDto[]>('/api/lookups/countries'),
  disabilityTypes: () => get<DisabilityTypeDto[]>('/api/lookups/disability-types'),
}

/** Family: FamilyController (api/family). Gender is a plain string in this command. */
export const familyApi = {
  get: () => get<FamilyDto>('/api/family'),
  requestAddDependent: (body: PersonDetails) => post<AddDependentCodeSentDto>('/api/family/dependents', body),
  verifyAddDependent: (email: string, code: string) =>
    post<DependentAddedDto>('/api/family/dependents/verify', { email, code }),
}

/** Notifications: NotificationsController (api/notifications). */
export const notificationsApi = {
  list: (page: number, pageSize = 20) => get<Page<NotificationDto>>('/api/notifications', { page, pageSize }),
  unreadCount: () => get<UnreadCountDto>('/api/notifications/unread-count'),
  markRead: (id: number) => post<void>(`/api/notifications/${id}/read`),
  remove: (id: number) => del(`/api/notifications/${id}`),
  clearAll: () => del('/api/notifications'),
}

/** Support: SupportController (api/support). Public; a session token links the ticket to the user. */
export const supportApi = {
  ticketTypes: () => get<TicketTypeDto[]>('/api/support/ticket-types'),
  submitTicket: (body: SubmitSupportTicketCommand) => post<TicketSubmittedDto>('/api/support/tickets', body),
}

/** Cms: Pages, Explore, Updates, Events, Onboarding controllers. All public. */
export const cmsApi = {
  page: (pageKey: string) => get<ContentPageDto>(`/api/pages/${encodeURIComponent(pageKey)}`),
  nodes: () => get<ExhibitionNodeDto[]>('/api/explore/nodes'),
  exhibitions: (nodeId?: string) => get<ExhibitionSummaryDto[]>('/api/explore/exhibitions', nodeId ? { nodeId } : undefined),
  trending: () => get<ExhibitionSummaryDto[]>('/api/explore/exhibitions/trending'),
  exhibition: (id: string) => get<ExhibitionDetailDto>(`/api/explore/exhibitions/${id}`),
  updateCategories: () => get<UpdateCategoryDto[]>('/api/updates/categories'),
  updates: (params: { categoryId?: number; type?: UpdateType; page?: number; pageSize?: number }) =>
    get<Page<UpdateSummaryDto>>('/api/updates', params),
  update: (id: string) => get<UpdateDetailDto>(`/api/updates/${id}`),
  upcomingEvents: (limit = 20) => get<EventDto[]>('/api/events/upcoming', { limit }),
  onboardingStatus: (deviceId: string) => get<OnboardingStatusDto>(`/api/onboarding/${encodeURIComponent(deviceId)}`),
  // Platform is iOS/Android only on the backend; a web browser sends none.
  completeOnboarding: (deviceId: string) => post<OnboardingStatusDto>('/api/onboarding', { deviceId, platform: null }),
}
