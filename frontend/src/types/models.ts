export type AppRole = 'Admin' | 'Organiser' | 'Participant';

export type EventStatus = 'Draft' | 'Published' | 'Cancelled' | 'Completed';

export type BookingStatus = 'Confirmed' | 'Waitlisted' | 'Cancelled';

export type NotificationType =
  | 'BookingConfirmation'
  | 'WaitlistAdded'
  | 'WaitlistPromoted'
  | 'BookingCancelled'
  | 'EventReminder'
  | 'EventCancelled'
  | 'PasswordReset';

export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
  errors?: Record<string, string[]>;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  phoneNumber?: string | null;
  department?: string | null;
  jobTitle?: string | null;
  roles: AppRole[];
  isActive: boolean;
  createdAtUtc: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface EventCategory {
  id: number;
  name: string;
  slug: string;
  description?: string | null;
  isActive: boolean;
}

export interface EventDto {
  id: number;
  title: string;
  description: string;
  location: string;
  isVirtual: boolean;
  startDateUtc: string;
  endDateUtc: string;
  capacity: number;
  confirmedCount: number;
  waitlistCount: number;
  availableSeats: number;
  status: EventStatus;
  categoryId: number;
  categoryName: string;
  categorySlug: string;
  organiserId: string;
  organiserName: string;
  currentUserBookingStatus?: BookingStatus | null;
  currentUserBookingId?: number | null;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
}

export interface EventQueryParams {
  search?: string;
  categoryId?: number;
  status?: EventStatus;
  isVirtual?: boolean;
  sortBy?: string;
  sortDesc?: boolean;
  page?: number;
  pageSize?: number;
}

export interface SaveEventPayload {
  title: string;
  description: string;
  location: string;
  isVirtual: boolean;
  startDateUtc: string;
  endDateUtc: string;
  capacity: number;
  categoryId: number;
}

export interface BookingDto {
  id: number;
  bookingReference: string;
  eventId: number;
  eventTitle: string;
  eventLocation: string;
  eventIsVirtual: boolean;
  eventStartDateUtc: string;
  eventEndDateUtc: string;
  eventStatus: EventStatus;
  userId: string;
  participantName: string;
  participantEmail: string;
  status: BookingStatus;
  waitlistPosition?: number | null;
  attended: boolean;
  bookedAtUtc: string;
  promotedAtUtc?: string | null;
  cancelledAtUtc?: string | null;
  cancellationReason?: string | null;
}

export interface NotificationDto {
  id: number;
  eventId?: number | null;
  type: NotificationType;
  subject: string;
  message: string;
  isSent: boolean;
  sentAtUtc?: string | null;
  isRead: boolean;
  createdAtUtc: string;
}

export interface CategoryMetricDto {
  categoryId: number;
  categoryName: string;
  eventCount: number;
  confirmedBookings: number;
}

export interface EventAttendanceReportDto {
  eventId: number;
  title: string;
  categoryName: string;
  organiserName: string;
  status: EventStatus;
  startDateUtc: string;
  capacity: number;
  confirmedCount: number;
  waitlistCount: number;
  cancelledCount: number;
  attendedCount: number;
  occupancyRatePercent: number;
  attendanceRatePercent: number;
}

export interface AdminDashboardDto {
  totalUsers: number;
  activeUsers: number;
  totalEvents: number;
  draftEvents: number;
  publishedEvents: number;
  cancelledEvents: number;
  completedEvents: number;
  totalConfirmedBookings: number;
  totalWaitlistedBookings: number;
  totalCancelledBookings: number;
  overallAttendanceRatePercent: number;
  eventsByCategory: CategoryMetricDto[];
  topEvents: EventAttendanceReportDto[];
}

export interface OrganiserDashboardDto {
  totalMyEvents: number;
  draftEvents: number;
  publishedEvents: number;
  cancelledEvents: number;
  completedEvents: number;
  totalCapacity: number;
  totalConfirmedBookings: number;
  totalWaitlistedBookings: number;
  totalAttended: number;
  upcomingEvents: EventAttendanceReportDto[];
}
