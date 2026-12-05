import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { reportsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { AdminDashboardDto } from '../types/models';
import { EventStatusBadge } from '../components/StatusBadge';
import { ErrorAlert, LoadingSpinner } from '../components/UiStates';

export function AdminDashboardPage() {
  const [data, setData] = useState<AdminDashboardDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    reportsApi
      .getAdminDashboard()
      .then(setData)
      .catch((err) => setError(extractErrorMessage(err, 'Failed to load admin dashboard.')))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner label="Loading platform analytics..." />;
  if (error) return <ErrorAlert message={error} />;
  if (!data) return null;

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>Super Admin Dashboard</h1>
          <p className="muted">Organization-wide overview across users, event categories, bookings, and attendance.</p>
        </div>
        <Link to="/admin/users" className="btn btn-primary btn-sm">
          Manage Users &amp; Roles
        </Link>
      </div>

      <div className="kpi-grid">
        <div className="card kpi">
          <span className="kpi-label">Registered Users</span>
          <strong className="kpi-val">{data.totalUsers}</strong>
          <span className="muted small">{data.activeUsers} Active accounts</span>
        </div>
        <div className="card kpi">
          <span className="kpi-label">Total Events</span>
          <strong className="kpi-val">{data.totalEvents}</strong>
          <span className="muted small">
            {data.publishedEvents} Pub · {data.draftEvents} Draft · {data.cancelledEvents} Canc
          </span>
        </div>
        <div className="card kpi">
          <span className="kpi-label">Bookings Breakdown</span>
          <strong className="kpi-val">{data.totalConfirmedBookings}</strong>
          <span className="muted small">
            {data.totalWaitlistedBookings} Waitlisted · {data.totalCancelledBookings} Cancelled
          </span>
        </div>
        <div className="card kpi">
          <span className="kpi-label">Overall Attendance</span>
          <strong className="kpi-val">{data.overallAttendanceRatePercent}%</strong>
          <span className="muted small">Confirmed check-ins</span>
        </div>
      </div>

      <div className="grid-2">
        <div className="card">
          <h3>Events by Category</h3>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Category</th>
                  <th>Events</th>
                  <th>Confirmed Bookings</th>
                </tr>
              </thead>
              <tbody>
                {data.eventsByCategory.map((c) => (
                  <tr key={c.categoryId}>
                    <td><strong>{c.categoryName}</strong></td>
                    <td>{c.eventCount}</td>
                    <td>{c.confirmedBookings}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        <div className="card">
          <h3>Top Events by Registrations</h3>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Event</th>
                  <th>Status</th>
                  <th>Booked</th>
                  <th>Occupancy</th>
                </tr>
              </thead>
              <tbody>
                {data.topEvents.map((ev) => (
                  <tr key={ev.eventId}>
                    <td><strong>{ev.title}</strong></td>
                    <td><EventStatusBadge status={ev.status} /></td>
                    <td>{ev.confirmedCount}/{ev.capacity}</td>
                    <td>{ev.occupancyRatePercent}%</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>
  );
}
