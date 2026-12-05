import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import type { AppRole } from '../types/models';
import { LoadingSpinner } from './UiStates';

interface ProtectedRouteProps {
  allowedRoles?: AppRole[];
}

export function ProtectedRoute({ allowedRoles }: ProtectedRouteProps) {
  const { isAuthenticated, isLoading, hasRole } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="page-center">
        <LoadingSpinner label="Verifying your session..." />
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (allowedRoles && !hasRole(...allowedRoles)) {
    return (
      <div className="card" style={{ maxWidth: 520, margin: '3rem auto', textAlign: 'center' }}>
        <h2>Access Denied</h2>
        <p className="muted">You do not have the required role to view this page.</p>
      </div>
    );
  }

  return <Outlet />;
}
