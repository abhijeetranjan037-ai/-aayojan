import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider, useAuth } from './context/AuthContext';
import { ProtectedRoute } from './components/ProtectedRoute';
import { Layout } from './components/Layout';
import { LoginPage } from './pages/LoginPage';
import { RegisterPage } from './pages/RegisterPage';
import { ForgotPasswordPage } from './pages/ForgotPasswordPage';
import { EventsPage } from './pages/EventsPage';
import { MyBookingsPage } from './pages/MyBookingsPage';
import { NotificationsPage } from './pages/NotificationsPage';
import { ProfilePage } from './pages/ProfilePage';
import { OrganiserDashboardPage } from './pages/OrganiserDashboardPage';
import { ManageEventsPage } from './pages/ManageEventsPage';
import { EventParticipantsPage } from './pages/EventParticipantsPage';
import { AttendanceReportsPage } from './pages/AttendanceReportsPage';
import { AdminDashboardPage } from './pages/AdminDashboardPage';
import { AdminUsersPage } from './pages/AdminUsersPage';

function HomeRedirect() {
  const { user, isAuthenticated, isLoading } = useAuth();
  if (isLoading) return null;
  if (!isAuthenticated) return <Navigate to="/login" replace />;
  if (user?.roles.includes('Admin')) return <Navigate to="/admin/dashboard" replace />;
  if (user?.roles.includes('Organiser')) return <Navigate to="/organiser/dashboard" replace />;
  return <Navigate to="/events" replace />;
}

export function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />

          <Route element={<ProtectedRoute />}>
            <Route element={<Layout />}>
              <Route path="/" element={<HomeRedirect />} />
              <Route path="/events" element={<EventsPage />} />
              <Route path="/my-bookings" element={<MyBookingsPage />} />
              <Route path="/notifications" element={<NotificationsPage />} />
              <Route path="/profile" element={<ProfilePage />} />

              <Route element={<ProtectedRoute allowedRoles={['Organiser', 'Admin']} />}>
                <Route path="/organiser/dashboard" element={<OrganiserDashboardPage />} />
                <Route path="/organiser/events" element={<ManageEventsPage />} />
                <Route path="/organiser/events/:eventId/participants" element={<EventParticipantsPage />} />
                <Route path="/reports/attendance" element={<AttendanceReportsPage />} />
              </Route>

              <Route element={<ProtectedRoute allowedRoles={['Admin']} />}>
                <Route path="/admin/dashboard" element={<AdminDashboardPage />} />
                <Route path="/admin/users" element={<AdminUsersPage />} />
              </Route>
            </Route>
          </Route>

          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  );
}

export default App;
