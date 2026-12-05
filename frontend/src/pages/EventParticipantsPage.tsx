import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { bookingsApi, eventsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { BookingDto, EventDto } from '../types/models';
import { BookingStatusBadge, EventStatusBadge } from '../components/StatusBadge';
import { EmptyState, ErrorAlert, LoadingSpinner, SuccessAlert } from '../components/UiStates';

export function EventParticipantsPage() {
  const { eventId } = useParams();
  const numericEventId = Number(eventId);
  const [eventInfo, setEventInfo] = useState<EventDto | null>(null);
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [ev, roster] = await Promise.all([
        eventsApi.getById(numericEventId),
        eventsApi.getEventBookings(numericEventId),
      ]);
      setEventInfo(ev);
      setBookings(roster.items);
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to load participant roster.'));
    } finally {
      setLoading(false);
    }
  }, [numericEventId]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const toggleAttendance = async (booking: BookingDto) => {
    setError('');
    setNotice('');
    try {
      await bookingsApi.markAttendance(booking.id, !booking.attended);
      setNotice(`Updated attendance for ${booking.participantName}.`);
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const cancelBooking = async (booking: BookingDto) => {
    setError('');
    setNotice('');
    try {
      await bookingsApi.cancel(booking.id, 'Cancelled by organiser');
      setNotice(`Cancelled booking for ${booking.participantName}.`);
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <Link to="/organiser/events" className="muted small">← Back to Manage Events</Link>
          <h1>{eventInfo ? eventInfo.title : 'Event Participants'}</h1>
          {eventInfo && (
            <div className="row-actions" style={{ marginTop: 6 }}>
              <EventStatusBadge status={eventInfo.status} />
              <span className="muted small">
                Confirmed: {eventInfo.confirmedCount}/{eventInfo.capacity} · Waitlist: {eventInfo.waitlistCount}
              </span>
            </div>
          )}
        </div>
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />
      <SuccessAlert message={notice} onDismiss={() => setNotice('')} />

      {loading ? (
        <LoadingSpinner label="Loading participants..." />
      ) : bookings.length === 0 ? (
        <EmptyState title="No registrations yet" description="Participants who book this event will appear here." />
      ) : (
        <div className="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Ref</th>
                <th>Participant</th>
                <th>Status</th>
                <th>Attendance</th>
                <th>Booked At</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.id}>
                  <td><code>{b.bookingReference}</code></td>
                  <td>
                    <strong>{b.participantName}</strong>
                    <div className="muted small">{b.participantEmail}</div>
                  </td>
                  <td><BookingStatusBadge status={b.status} waitlistPosition={b.waitlistPosition} /></td>
                  <td>
                    {b.status === 'Confirmed' ? (
                      <span className={`badge ${b.attended ? 'badge-success' : 'badge-neutral'}`}>
                        {b.attended ? 'Present' : 'Not Checked In'}
                      </span>
                    ) : (
                      <span className="muted small">—</span>
                    )}
                  </td>
                  <td>{new Date(b.bookedAtUtc).toLocaleString()}</td>
                  <td>
                    <div className="row-actions">
                      {b.status === 'Confirmed' && (
                        <button
                          type="button"
                          className="btn btn-outline btn-xs"
                          onClick={() => toggleAttendance(b)}
                        >
                          {b.attended ? 'Unmark' : 'Mark Present'}
                        </button>
                      )}
                      {(b.status === 'Confirmed' || b.status === 'Waitlisted') && (
                        <button
                          type="button"
                          className="btn btn-outline-danger btn-xs"
                          onClick={() => cancelBooking(b)}
                        >
                          Remove
                        </button>
                      )}
                    </div>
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
