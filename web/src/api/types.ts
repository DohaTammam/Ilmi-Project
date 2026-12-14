// TypeScript mirrors of the backend DTOs and commands (ASP.NET Core serializes camelCase; enums as strings; DateOnly as
// "YYYY-MM-DD"; DateTime as ISO-8601). Keep these in sync with src/Modules/*/Application/Dtos and the command records.

export type Language = 'ar' | 'en'
export type Gender = 'Male' | 'Female'
export type OtpPurpose = 'Registration' | 'Login' | 'PasswordReset'

export interface LocalizedText {
  ar: string | null
  en: string | null
}

// ---- Users & Identity -----------------------------------------------------------------------------------------------

export interface OtpRequestedDto {
  expiresAt: string
  resendsRemaining: number
}
export interface SessionDto {
  sessionId: string
  userId: string
  token: string
  issuedAt: string
  expiresAt: string
}
export interface RegisteredDto {
  userId: string
  email: string
  passwordEmailed: boolean
}
export interface RuleDto {
  id: number
  code: string
  nameEn: string
  nameAr: string | null
}
export interface DisabilityTypeDto {
  id: number
  code: string
  nameEn: string
  nameAr: string
  sortOrder: number
}
export interface UserSettingsDto {
  language: Language
  marketingEmailsOptIn: boolean
  newsletterOptIn: boolean
}
export interface UserProfileDto {
  id: string
  userType: string
  firstName: string
  lastName: string
  email: string
  mobileE164: string | null
  dateOfBirth: string | null
  gender: Gender | null
  lifeStage: string | null
  accountStatus: string
  isActive: boolean
  qrCode: string | null
  avatarId: number | null
  marketingEmailsOptIn: boolean
  newsletterOptIn: boolean
  activationExpiresAt: string | null
  rules: RuleDto[]
}

/** Shared by self-registration (RequestRegistrationCommand) and Add Dependent (RequestAddDependentCommand). */
export interface PersonDetails {
  firstName: string
  lastName: string
  email: string
  mobileCountryId: number
  mobileNationalNumber: string
  dateOfBirth: string
  gender: Gender | null
  newsletterOptIn: boolean
  disabilityTypeIds: number[] | null
  language: Language
  acceptedTerms: boolean
}
export type RequestRegistrationCommand = PersonDetails
export interface UpdateMyProfileCommand {
  firstName: string
  lastName: string
  gender: Gender | null
  avatarId: number | null
}

// ---- Platform -------------------------------------------------------------------------------------------------------

export interface CountryDto {
  id: number
  nameEn: string
  nameAr: string
  callingCode: string
  minLength: number
  maxLength: number
  example: string | null
  isDefault: boolean
}

// ---- Family ---------------------------------------------------------------------------------------------------------

export interface DependentDto {
  userId: string
  firstName: string
  lastName: string
  lifeStage: string | null
  accountStatus: string
  linkMethod: string
  linkedAt: string
}
export interface FamilyDto {
  dependents: DependentDto[]
}
export interface AddDependentCodeSentDto {
  expiresAt: string
  resendsRemaining: number
}
export interface DependentAddedDto {
  messageCode: string
  dependentUserId: string
  passwordEmailed: boolean
  family: FamilyDto
}

// ---- Notifications --------------------------------------------------------------------------------------------------

export interface NotificationDto {
  id: number
  templateCode: string
  category: string
  parameters: Record<string, string> | null
  isRead: boolean
  readAt: string | null
  createdAt: string
}
export interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}
export interface UnreadCountDto {
  count: number
}

// ---- Support --------------------------------------------------------------------------------------------------------

export interface TicketTypeDto {
  id: number
  code: string
  nameEn: string
  nameAr: string
}
export interface SubmitSupportTicketCommand {
  ticketTypeId: number
  firstName: string
  lastName: string
  email: string
  mobileCountryId: number
  mobileNationalNumber: string
  description: string
}
export interface TicketSubmittedDto {
  ticketId: string
  ticketNumber: number
  submittedAt: string
}

// ---- Cms ------------------------------------------------------------------------------------------------------------

export interface ContentPageDto {
  pageKey: string
  ar: unknown
  en: unknown
  fetchedAt: string
}
export interface ExhibitionNodeDto {
  id: string
  parentId: string | null
  nodeType: string
  sortOrder: number
  name: LocalizedText
}
export interface ExhibitionSummaryDto {
  id: string
  nodeId: string | null
  category: string | null
  imageUrl: string | null
  availabilityFrom: string | null
  availabilityTo: string | null
  isTrending: boolean
  trendingOrder: number | null
  targetAgeMin: number | null
  targetAgeMax: number | null
  name: LocalizedText
}
export interface ExhibitionDetailDto {
  id: string
  nodeId: string | null
  category: string | null
  imageUrl: string | null
  videoUrl: string | null
  availabilityFrom: string | null
  availabilityTo: string | null
  isTrending: boolean
  targetAgeMin: number | null
  targetAgeMax: number | null
  name: LocalizedText
  description: LocalizedText
  location: LocalizedText
  price: LocalizedText
  targetAudience: LocalizedText
  duration: LocalizedText
  disclaimer: LocalizedText
}
export interface UpdateCategoryDto {
  id: number
  name: LocalizedText
}
export type UpdateType = 'News' | 'Announcement'
export interface UpdateSummaryDto {
  id: string
  updateType: UpdateType
  categoryId: number
  imageUrl: string | null
  publishedAt: string
  title: LocalizedText
  brief: LocalizedText
}
export interface UpdateDetailDto extends UpdateSummaryDto {
  body: LocalizedText
}
export interface EventDto {
  id: string
  startsAt: string
  endsAt: string | null
  imageUrl: string | null
  title: LocalizedText
  description: LocalizedText
}
export interface OnboardingStatusDto {
  deviceId: string
  completed: boolean
  completedAt: string | null
}
