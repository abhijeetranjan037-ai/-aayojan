import { useEffect, useState } from 'react';
import { reportsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { EventAttendanceReportDto } from '../types/models';
import { EventStatusBadge } from '../components/StatusBadge';
import { EmptyState, ErrorAlert, LoadingSpinner } from '../components/UiStates';

export function AttendanceReportsPage() {
  const [rows, setRows] = useState<EventAttendanceReportDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    reportsApi
      .getAttendanceReport()
      .then(setRows)
      .catch((err) => setError(extractErrorMessage(err, 'Failed to load attendance reports.')))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner label="Generating attendance report..." />;

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>Attendance &amp; Capacity Reports</h1>
          <p className="muted">Occupancy, waitlist demand, cancellations, and check-in attendance percentages.</p>
        </div>
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />

      {rows.length === 0 ? (
        <EmptyState title="No report data" description="Create and publish events to view attendance reports." />
      ) : (
        <div className="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Event</th>
                <th>Category</th>
                <th>Organiser</th>
                <th>Status</th>
                <th>Capacity</th>
                <th>Confirmed</th>
                <th>Waitlisted</th>
                <th>Cancelled</th>
                <th>Attended</th>
                <th>Occupancy %</th>
                <th>Attendance %</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((r) => (
                <tr key={r.eventId}>
                  <td><strong>{r.title}</strong></td>
                  <td>{r.categoryName}</td>
                  <td>{r.organiserName}</td>
                  <td><EventStatusBadge status={r.status} /></td>
                  <td>{r.capacity}</td>
                  <td>{r.confirmedCount}</td>
                  <td>{r.waitlistCount}</td>
                  <td>{r.cancelledCount}</td>
                  <td>{r.attendedCount}</td>
                  <td>{r.occupancyRatePercent}%</td>
                  <td>{r.attendanceRatePercent}%</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
