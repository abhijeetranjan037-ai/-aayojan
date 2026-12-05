import { useCallback, useEffect, useState } from 'react';
import { bookingsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { BookingDto, BookingStatus } from '../types/models';
import { BookingStatusBadge, EventStatusBadge } from '../components/StatusBadge';
import { EmptyState, ErrorAlert, LoadingSpinner, SuccessAlert } from '../components/UiStates';

export function MyBookingsPage() {
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [statusFilter, setStatusFilter] = useState<BookingStatus | ''>('');
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const loadBookings = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await bookingsApi.getMyBookings(statusFilter || undefined, 1, 50);
      setBookings(res.items);
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to load bookings.'));
    } finally {
      setLoading(false);
    }
  }, [statusFilter]);

  useEffect(() => {
    void loadBookings();
  }, [loadBookings]);

  const handleCancel = async (bookingId: number) => {
    const reason = window.prompt('Optional cancellation reason:') ?? undefined;
    setBusyId(bookingId);
    setError('');
    setNotice('');
    try {
      await bookingsApi.cancel(bookingId, reason);
      setNotice('Booking cancelled. If a seat freed up, the next waitlisted participant was automatically promoted.');
      await loadBookings();
    } catch (err) {
      setError(extractErrorMessage(err, 'Could not cancel booking.'));
    } finally {
      setBusyId(null);
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>My Bookings</h1>
          <p className="muted">View your confirmed seats, waitlist positions, and cancellation history.</p>
        </div>
        <select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value as BookingStatus | '')}>
          <option value="">All Statuses</option>
          <option value="Confirmed">Confirmed</option>
          <option value="Waitlisted">Waitlisted</option>
          <option value="Cancelled">Cancelled</option>
        </select>
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />
      <SuccessAlert message={notice} onDismiss={() => setNotice('')} />

      {loading ? (
        <LoadingSpinner label="Loading booking history..." />
      ) : bookings.length === 0 ? (
        <EmptyState title="No bookings yet" description="Browse upcoming events to reserve your seat." />
      ) : (
        <div className="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Reference</th>
                <th>Event</th>
                <th>Schedule</th>
                <th>Booking Status</th>
                <th>Event Status</th>
                <th>Booked On</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.id}>
                  <td><code>{b.bookingReference}</code></td>
                  <td>
                    <strong>{b.eventTitle}</strong>
                    <div className="muted small">{b.eventLocation}</div>
                  </td>
                  <td>{new Date(b.eventStartDateUtc).toLocaleString()}</td>
                  <td>
                    <BookingStatusBadge status={b.status} waitlistPosition={b.waitlistPosition} />
                    {b.promotedAtUtc && <div className="muted small">Promoted from waitlist</div>}
                  </td>
                  <td><EventStatusBadge status={b.eventStatus} /></td>
                  <td>{new Date(b.bookedAtUtc).toLocaleDateString()}</td>
                  <td>
                    {(b.status === 'Confirmed' || b.status === 'Waitlisted') && b.eventStatus !== 'Completed' && (
                      <button
                        type="button"
                        className="btn btn-outline-danger btn-xs"
                        disabled={busyId === b.id}
                        onClick={() => handleCancel(b.id)}
                      >
                        {busyId === b.id ? 'Cancelling...' : 'Cancel'}
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
