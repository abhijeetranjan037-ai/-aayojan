import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { reportsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { OrganiserDashboardDto } from '../types/models';
import { EventStatusBadge } from '../components/StatusBadge';
import { EmptyState, ErrorAlert, LoadingSpinner } from '../components/UiStates';

export function OrganiserDashboardPage() {
  const [data, setData] = useState<OrganiserDashboardDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    reportsApi
      .getOrganiserDashboard()
      .then(setData)
      .catch((err) => setError(extractErrorMessage(err, 'Failed to load organiser dashboard.')))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner label="Loading organiser metrics..." />;
  if (error) return <ErrorAlert message={error} />;
  if (!data) return null;

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>Organiser Dashboard</h1>
          <p className="muted">Track your events, capacity utilisation, waitlists, and attendance.</p>
        </div>
        <Link to="/organiser/events" className="btn btn-primary btn-sm">
          Manage My Events
        </Link>
      </div>

      <div className="kpi-grid">
        <div className="card kpi">
          <span className="kpi-label">Total Events</span>
          <strong className="kpi-val">{data.totalMyEvents}</strong>
          <span className="muted small">
            {data.publishedEvents} Published · {data.draftEvents} Draft
          </span>
        </div>
        <div className="card kpi">
          <span className="kpi-label">Total Capacity</span>
          <strong className="kpi-val">{data.totalCapacity}</strong>
          <span className="muted small">{data.completedEvents} Completed</span>
        </div>
        <div className="card kpi">
          <span className="kpi-label">Confirmed Seats</span>
          <strong className="kpi-val">{data.totalConfirmedBookings}</strong>
          <span className="muted small">{data.totalWaitlistedBookings} Waitlisted</span>
        </div>
        <div className="card kpi">
          <span className="kpi-label">Total Attended</span>
          <strong className="kpi-val">{data.totalAttended}</strong>
          <span className="muted small">{data.cancelledEvents} Cancelled events</span>
        </div>
      </div>

      <div className="card">
        <h3>Upcoming Published Events</h3>
        {data.upcomingEvents.length === 0 ? (
          <EmptyState title="No upcoming published events" description="Create and publish an event to start accepting registrations." />
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Event</th>
                  <th>Category</th>
                  <th>Start (UTC)</th>
                  <th>Status</th>
                  <th>Confirmed / Cap</th>
                  <th>Waitlist</th>
                  <th>Occupancy</th>
                  <th>Roster</th>
                </tr>
              </thead>
              <tbody>
                {data.upcomingEvents.map((ev) => (
                  <tr key={ev.eventId}>
                    <td><strong>{ev.title}</strong></td>
                    <td>{ev.categoryName}</td>
                    <td>{new Date(ev.startDateUtc).toLocaleString()}</td>
                    <td><EventStatusBadge status={ev.status} /></td>
                    <td>{ev.confirmedCount} / {ev.capacity}</td>
                    <td>{ev.waitlistCount}</td>
                    <td>{ev.occupancyRatePercent}%</td>
                    <td>
                      <Link to={`/organiser/events/${ev.eventId}/participants`} className="btn btn-outline btn-xs">
                        Participants
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
