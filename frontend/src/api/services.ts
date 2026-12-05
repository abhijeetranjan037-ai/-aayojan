import { apiClient } from './client';
import type {
  AdminDashboardDto,
  ApiResponse,
  AppRole,
  AuthResponse,
  BookingDto,
  BookingStatus,
  EventAttendanceReportDto,
  EventCategory,
  EventDto,
  EventQueryParams,
  NotificationDto,
  OrganiserDashboardDto,
  PagedResult,
  SaveEventPayload,
  UserProfile,
} from '../types/models';

export const authApi = {
  login: async (email: string, password: string) => {
    const { data } = await apiClient.post<ApiResponse<AuthResponse>>('/auth/login', { email, password });
    return data.data;
  },
  register: async (payload: {
    fullName: string;
    email: string;
    password: string;
    phoneNumber?: string;
    department?: string;
    jobTitle?: string;
  }) => {
    const { data } = await apiClient.post<ApiResponse<AuthResponse>>('/auth/register', payload);
    return data.data;
  },
  logout: async (refreshToken: string) => {
    await apiClient.post('/auth/logout', { refreshToken });
  },
  me: async () => {
    const { data } = await apiClient.get<ApiResponse<UserProfile>>('/auth/me');
    return data.data;
  },
  updateProfile: async (payload: {
    fullName: string;
    phoneNumber?: string;
    department?: string;
    jobTitle?: string;
  }) => {
    const { data } = await apiClient.put<ApiResponse<UserProfile>>('/auth/profile', payload);
    return data.data;
  },
  changePassword: async (currentPassword: string, newPassword: string) => {
    await apiClient.post('/auth/change-password', { currentPassword, newPassword });
  },
  forgotPassword: async (email: string) => {
    const { data } = await apiClient.post<ApiResponse<{ message: string; resetToken?: string }>>(
      '/auth/forgot-password',
      { email }
    );
    return data.data;
  },
  resetPassword: async (email: string, token: string, newPassword: string) => {
    const { data } = await apiClient.post<ApiResponse<unknown>>('/auth/reset-password', {
      email,
      token,
      newPassword,
    });
    return data.message;
  },
};

export const categoriesApi = {
  getAll: async (includeInactive = false) => {
    const { data } = await apiClient.get<ApiResponse<EventCategory[]>>('/categories', {
      params: { includeInactive },
    });
    return data.data;
  },
  create: async (payload: { name: string; slug: string; description?: string }) => {
    const { data } = await apiClient.post<ApiResponse<EventCategory>>('/categories', payload);
    return data.data;
  },
};

export const eventsApi = {
  getEvents: async (params: EventQueryParams = {}) => {
    const { data } = await apiClient.get<ApiResponse<PagedResult<EventDto>>>('/events', { params });
    return data.data;
  },
  getMyEvents: async (params: EventQueryParams = {}) => {
    const { data } = await apiClient.get<ApiResponse<PagedResult<EventDto>>>('/events/my', { params });
    return data.data;
  },
  getById: async (id: number) => {
    const { data } = await apiClient.get<ApiResponse<EventDto>>(`/events/${id}`);
    return data.data;
  },
  create: async (payload: SaveEventPayload) => {
    const { data } = await apiClient.post<ApiResponse<EventDto>>('/events', payload);
    return data.data;
  },
  update: async (id: number, payload: SaveEventPayload) => {
    const { data } = await apiClient.put<ApiResponse<EventDto>>(`/events/${id}`, payload);
    return data.data;
  },
  delete: async (id: number) => {
    await apiClient.delete(`/events/${id}`);
  },
  publish: async (id: number) => {
    const { data } = await apiClient.post<ApiResponse<EventDto>>(`/events/${id}/publish`);
    return data.data;
  },
  cancel: async (id: number) => {
    const { data } = await apiClient.post<ApiResponse<EventDto>>(`/events/${id}/cancel`);
    return data.data;
  },
  complete: async (id: number) => {
    const { data } = await apiClient.post<ApiResponse<EventDto>>(`/events/${id}/complete`);
    return data.data;
  },
  sendReminders: async (id: number) => {
    const { data } = await apiClient.post<ApiResponse<{ sentCount: number }>>(`/events/${id}/reminders`);
    return data.data;
  },
  getEventBookings: async (id: number, status?: BookingStatus, page = 1, pageSize = 50) => {
    const { data } = await apiClient.get<ApiResponse<PagedResult<BookingDto>>>(`/events/${id}/bookings`, {
      params: { status, page, pageSize },
    });
    return data.data;
  },
};

export const bookingsApi = {
  book: async (eventId: number) => {
    const { data } = await apiClient.post<ApiResponse<BookingDto>>('/bookings', { eventId });
    return data;
  },
  getMyBookings: async (status?: BookingStatus, page = 1, pageSize = 15) => {
    const { data } = await apiClient.get<ApiResponse<PagedResult<BookingDto>>>('/bookings/my', {
      params: { status, page, pageSize },
    });
    return data.data;
  },
  cancel: async (bookingId: number, reason?: string) => {
    const { data } = await apiClient.post<ApiResponse<BookingDto>>(`/bookings/${bookingId}/cancel`, { reason });
    return data.data;
  },
  markAttendance: async (bookingId: number, attended: boolean) => {
    const { data } = await apiClient.patch<ApiResponse<BookingDto>>(`/bookings/${bookingId}/attendance`, {
      attended,
    });
    return data.data;
  },
};

export const notificationsApi = {
  getMy: async (unreadOnly = false) => {
    const { data } = await apiClient.get<ApiResponse<NotificationDto[]>>('/notifications/my', {
      params: { unreadOnly },
    });
    return data.data;
  },
  markAsRead: async (id: number) => {
    await apiClient.patch(`/notifications/${id}/read`);
  },
};

export const reportsApi = {
  getAdminDashboard: async () => {
    const { data } = await apiClient.get<ApiResponse<AdminDashboardDto>>('/reports/admin/dashboard');
    return data.data;
  },
  getOrganiserDashboard: async () => {
    const { data } = await apiClient.get<ApiResponse<OrganiserDashboardDto>>('/reports/organiser/dashboard');
    return data.data;
  },
  getAttendanceReport: async (eventId?: number) => {
    const { data } = await apiClient.get<ApiResponse<EventAttendanceReportDto[]>>('/reports/attendance', {
      params: eventId ? { eventId } : undefined,
    });
    return data.data;
  },
};

export const usersApi = {
  getUsers: async (search?: string, page = 1, pageSize = 20) => {
    const { data } = await apiClient.get<ApiResponse<PagedResult<UserProfile>>>('/users', {
      params: { search, page, pageSize },
    });
    return data.data;
  },
  updateRole: async (userId: string, role: AppRole) => {
    const { data } = await apiClient.put<ApiResponse<UserProfile>>(`/users/${userId}/role`, { role });
    return data.data;
  },
  updateStatus: async (userId: string, isActive: boolean) => {
    const { data } = await apiClient.patch<ApiResponse<UserProfile>>(`/users/${userId}/status`, { isActive });
    return data.data;
  },
};
