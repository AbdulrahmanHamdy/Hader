export type UserRole = 'Employee' | 'Admin' | 'PlatformSuperAdmin';
export type CompanyStatus = 'Pending' | 'Active' | 'Suspended' | 'Deactivated';
export type AdminTier = 'Primary' | 'Secondary';
export type RegistrationRequestStatus = 'Pending' | 'Approved' | 'Rejected';
export type RequestStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';
export type LeaveType =
  | 'AnnualLeave'
  | 'SickLeave'
  | 'UnpaidLeave'
  | 'LateArrivalPermission'
  | 'EarlyExitPermission';
export type LateDeductionMode =
  | 'None'
  | 'PerMinuteProportional'
  | 'FixedPerMinute'
  | 'GraceExcludedProportional';
export type PayrollRunStatus = 'Draft' | 'Locked';

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CurrentUser {
  id: string;
  fullName: string;
  email: string;
  phone?: string | null;
  role: UserRole;
  jobTitle?: string | null;
  deviceId?: string | null;
  companyId?: string | null;
  companyName?: string | null;
  adminTier?: AdminTier | null;
  webSessionId?: string | null;
}

export interface AuthTokenResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: CurrentUser;
}

export interface WebLoginResponse {
  nextStep: 'AUTHENTICATED' | 'CHANGE_PASSWORD';
  onboardingToken?: string | null;
  session?: AuthTokenResponse | null;
}

export interface PublicRegistrationReceipt {
  id: string;
  companyName: string;
  status: RegistrationRequestStatus;
  createdAtUtc: string;
}

export interface CompanyRegistrationRequestDto {
  id: string;
  companyName: string;
  legalName?: string | null;
  companyEmail: string;
  companyPhone?: string | null;
  address?: string | null;
  industry?: string | null;
  notes?: string | null;
  primaryAdminName: string;
  primaryAdminEmail: string;
  primaryAdminPhone?: string | null;
  secondaryAdminName: string;
  secondaryAdminEmail: string;
  secondaryAdminPhone?: string | null;
  status: RegistrationRequestStatus;
  reviewedById?: string | null;
  reviewedAtUtc?: string | null;
  rejectionReason?: string | null;
  approvedCompanyId?: string | null;
  createdAtUtc: string;
}

export interface ProvisionedAdminCredential {
  userId: string;
  fullName: string;
  email: string;
  adminTier: AdminTier;
  temporaryPassword: string;
  emailDelivered: boolean;
}

export interface CompanySummaryDto {
  id: string;
  name: string;
  slug: string;
  legalName?: string | null;
  email: string;
  phone?: string | null;
  address?: string | null;
  industry?: string | null;
  status: CompanyStatus;
  activatedAtUtc?: string | null;
  createdAtUtc: string;
}

export interface CompanyProvisionResult {
  company: CompanySummaryDto;
  primaryAdmin: ProvisionedAdminCredential;
  secondaryAdmin: ProvisionedAdminCredential;
}

export interface PlatformActivityItem {
  id: string;
  companyId?: string | null;
  companyName?: string | null;
  actorId?: string | null;
  actorName?: string | null;
  action: string;
  entity: string;
  entityId?: string | null;
  oldValue?: string | null;
  newValue?: string | null;
  ipAddress?: string | null;
  createdAtUtc: string;
}

export interface CompanyOverviewItem {
  companyId: string;
  name: string;
  slug: string;
  status: CompanyStatus;
  totalEmployees: number;
  activeEmployees: number;
  presentToday: number;
  lateToday: number;
  absentToday: number;
  lastActivityAtUtc?: string | null;
}

export interface PlatformDashboardDto {
  totalCompanies: number;
  activeCompanies: number;
  suspendedCompanies: number;
  deactivatedCompanies: number;
  pendingRegistrationRequests: number;
  totalEmployees: number;
  activeEmployees: number;
  presentEmployeesToday: number;
  absentEmployeesToday: number;
  lateEmployeesToday: number;
  recentActivity: PlatformActivityItem[];
  companyOverview: CompanyOverviewItem[];
}

export interface PlatformCompanyListItem {
  id: string;
  name: string;
  slug: string;
  legalName?: string | null;
  email: string;
  phone?: string | null;
  industry?: string | null;
  status: CompanyStatus;
  adminCount: number;
  totalEmployees: number;
  activeEmployees: number;
  presentToday: number;
  lateToday: number;
  activatedAtUtc?: string | null;
  createdAtUtc: string;
}

export interface PlatformAdminSummary {
  id: string;
  companyId: string;
  companyName: string;
  companyStatus: CompanyStatus;
  fullName: string;
  email: string;
  phone?: string | null;
  adminTier?: AdminTier | null;
  isActive: boolean;
  mustChangePassword: boolean;
  hasActiveDevice: boolean;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
}

export interface DailyTrendPoint {
  date: string;
  presentCount: number;
  lateCount: number;
  absentCount: number;
}

export interface PlatformCompanyDetailDto {
  id: string;
  name: string;
  slug: string;
  legalName?: string | null;
  email: string;
  phone?: string | null;
  address?: string | null;
  industry?: string | null;
  status: CompanyStatus;
  subscriptionPlanCode?: string | null;
  suspensionReason?: string | null;
  activatedAtUtc?: string | null;
  suspendedAtUtc?: string | null;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
  administrators: PlatformAdminSummary[];
  totalEmployees: number;
  activeEmployees: number;
  presentToday: number;
  lateToday: number;
  absentToday: number;
  checkedOutToday: number;
  attendanceTrend: DailyTrendPoint[];
  recentActivity: PlatformActivityItem[];
}

export interface PlatformAnalyticsDto {
  days: number;
  fromDate: string;
  toDate: string;
  totalCompanies: number;
  activeCompanies: number;
  suspendedCompanies: number;
  deactivatedCompanies: number;
  registrationFunnel: {
    pending: number;
    approved: number;
    rejected: number;
  };
  dailyAttendanceTrend: DailyTrendPoint[];
  topCompanies: {
    companyId: string;
    companyName: string;
    activeEmployees: number;
    presentDaysInRange: number;
    lateDaysInRange: number;
  }[];
}

export interface PlatformSettingsOverviewDto {
  databaseHealthy: boolean;
  environmentName: string;
  smtpConfigured: boolean;
  pushConfigured: boolean;
  webPortalUrl?: string | null;
  totalCompanies: number;
  totalPlatformAdmins: number;
}

export interface CompanyDashboardDto {
  workDate: string;
  totalActiveEmployees: number;
  presentCount: number;
  lateCount: number;
  absentCount: number;
  checkedOutCount: number;
  missingCheckOutPreviousDaysCount: number;
}

export interface EmployeeListItem {
  id: string;
  fullName: string;
  email: string;
  phone?: string | null;
  role: UserRole;
  jobTitle?: string | null;
  isActive: boolean;
  mustChangePassword: boolean;
  hasActiveDevice: boolean;
  createdAtUtc: string;
}

export interface EmployeeDetailDto {
  id: string;
  fullName: string;
  email: string;
  phone?: string | null;
  role: UserRole;
  jobTitle?: string | null;
  isActive: boolean;
  mustChangePassword: boolean;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
  activeDevice?: {
    id: string;
    platform: string;
    model: string;
    registeredAtUtc: string;
  } | null;
}

export interface CompanySettingsDto {
  companyName: string;
  officeLatitude: number;
  officeLongitude: number;
  allowedRadiusMeters: number;
  maxAccuracyMeters: number;
  workStartTime: string;
  workEndTime: string;
  lateGraceMinutes: number;
  weekendDays: number[];
  timeZoneId: string;
  updatedAtUtc: string;
  correctionMaxDaysBack: number;
}

export interface HolidayDto {
  id: string;
  date: string;
  name: string;
}

export interface AttendanceAdminListDto {
  id: string;
  userId: string;
  employeeName: string;
  employeeEmail: string;
  workDate: string;
  checkInUtc?: string | null;
  checkOutUtc?: string | null;
  lateMinutes: number;
  workedMinutes?: number | null;
  isManuallyEdited: boolean;
  isMissingCheckOut: boolean;
}

export interface AttendanceDetailDto extends AttendanceAdminListDto {
  checkInLatitude?: number | null;
  checkInLongitude?: number | null;
  checkInAccuracyMeters?: number | null;
  checkInDistanceMeters?: number | null;
  checkOutLatitude?: number | null;
  checkOutLongitude?: number | null;
  checkOutAccuracyMeters?: number | null;
  checkOutDistanceMeters?: number | null;
  manualEditReason?: string | null;
  lastEditedById?: string | null;
  lastEditedAtUtc?: string | null;
}

export interface EmployeeMonthlyReportDto {
  employeeId: string;
  fullName: string;
  email: string;
  jobTitle?: string | null;
  expectedWorkingDays: number;
  presentDays: number;
  absentDays: number;
  lateMinutes: number;
  workedMinutes: number;
  missingCheckOutDays: number;
}

export interface CorrectionRequestDto {
  id: string;
  userId: string;
  employeeName: string;
  employeeEmail: string;
  attendanceId?: string | null;
  workDate: string;
  originalCheckInUtc?: string | null;
  originalCheckOutUtc?: string | null;
  proposedCheckInUtc?: string | null;
  proposedCheckOutUtc?: string | null;
  reason: string;
  status: RequestStatus;
  rejectionReason?: string | null;
  createdAtUtc: string;
  reviewedAtUtc?: string | null;
}

export interface LeaveRequestDto {
  id: string;
  userId: string;
  employeeName: string;
  employeeEmail: string;
  type: LeaveType;
  status: RequestStatus;
  startDate: string;
  endDate: string;
  permissionMinutes?: number | null;
  deductedDays: number;
  reason: string;
  hasAttachment: boolean;
  attachmentFileName?: string | null;
  rejectionReason?: string | null;
  createdAtUtc: string;
  reviewedAtUtc?: string | null;
}

export interface LeaveBalanceDto {
  userId: string;
  employeeName: string;
  employeeEmail: string;
  year: number;
  annualTotalDays: number;
  annualUsedDays: number;
  annualRemainingDays: number;
  sickTotalDays: number;
  sickUsedDays: number;
  sickRemainingDays: number;
}

export interface AnnouncementDto {
  id: string;
  title: string;
  body: string;
  isPinned: boolean;
  expiresAtUtc?: string | null;
  hasImage: boolean;
  imageFileName?: string | null;
  createdByName: string;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
  isRead: boolean;
  readAtUtc?: string | null;
  isExpired: boolean;
}

export interface AnnouncementsPageDto {
  items: AnnouncementDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  unreadCount: number;
}

export interface PayrollRuleDto {
  dailyDivisor: number;
  standardDailyHours: number;
  lateDeductionMode: LateDeductionMode;
  lateDeductionValue: number;
  absenceDeductionFactor: number;
  unpaidLeaveDeductionFactor: number;
  overtimeThresholdMinutes: number;
  overtimeRateMultiplier: number;
  updatedAtUtc: string;
}

export interface SalaryProfileDto {
  userId: string;
  employeeName: string;
  employeeEmail: string;
  jobTitle?: string | null;
  baseSalary: number;
  currency: string;
  effectiveFrom?: string | null;
  updatedAtUtc?: string | null;
}

export interface PayrollItemDto {
  id: string;
  userId: string;
  employeeName: string;
  employeeEmail: string;
  jobTitle?: string | null;
  year: number;
  month: number;
  runStatus: PayrollRunStatus;
  currency: string;
  baseSalary: number;
  expectedWorkingDays: number;
  presentDays: number;
  approvedPaidLeaveDays: number;
  unpaidLeaveDays: number;
  absentDays: number;
  effectiveLateMinutes: number;
  overtimeMinutes: number;
  lateDeduction: number;
  absenceDeduction: number;
  unpaidLeaveDeduction: number;
  overtimeAmount: number;
  manualBonus: number;
  manualDeduction: number;
  manualAdjustmentReason?: string | null;
  netSalary: number;
}

export interface PayrollRunDto {
  id: string;
  year: number;
  month: number;
  status: PayrollRunStatus;
  rulesSnapshot: PayrollRuleDto;
  generatedAtUtc: string;
  lockedAtUtc?: string | null;
  items: PayrollItemDto[];
}

export interface AuditLogDto {
  id: string;
  actorId?: string | null;
  actorName?: string | null;
  action: string;
  entity: string;
  entityId?: string | null;
  oldValue?: string | null;
  newValue?: string | null;
  ipAddress?: string | null;
  createdAtUtc: string;
}
