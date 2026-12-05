import { useCallback, useEffect, useState } from 'react';
import { Calendar, Globe, MapPin, Search, Users } from 'lucide-react';
import { bookingsApi, categoriesApi, eventsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { EventCategory, EventDto } from '../types/models';
import { BookingStatusBadge, EventStatusBadge } from '../components/StatusBadge';
import { EmptyState, ErrorAlert, LoadingSpinner, SuccessAlert } from '../components/UiStates';

export function EventsPage() {
  const [events, setEvents] = useState<EventDto[]>([]);
  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [search, setSearch] = useState('');
  const [categoryId, setCategoryId] = useState<number | ''>('');
  const [virtualFilter, setVirtualFilter] = useState<'all' | 'virtual' | 'inperson'>('all');
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [loading, setLoading] = useState(true);
  const [busyEventId, setBusyEventId] = useState<number | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [cats, res] = await Promise.all([
        categoriesApi.getAll(),
        eventsApi.getEvents({
          search: search.trim() || undefined,
          categoryId: categoryId === '' ? undefined : categoryId,
          isVirtual: virtualFilter === 'all' ? undefined : virtualFilter === 'virtual',
          page,
          pageSize: 6,
          sortBy: 'startDate',
        }),
      ]);
      setCategories(cats);
      setEvents(res.items);
      setTotalPages(Math.max(1, res.totalPages));
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to load events.'));
    } finally {
      setLoading(false);
    }
  }, [search, categoryId, virtualFilter, page]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const handleBook = async (eventId: number) => {
    setBusyEventId(eventId);
    setError('');
    setNotice('');
    try {
      const res = await bookingsApi.book(eventId);
      setNotice(res.message);
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err, 'Could not complete booking.'));
    } finally {
      setBusyEventId(null);
    }
  };

  const handleCancelBooking = async (bookingId: number, eventId: number) => {
    setBusyEventId(eventId);
    setError('');
    setNotice('');
    try {
      await bookingsApi.cancel(bookingId, 'Cancelled from event catalog');
      setNotice('Booking cancelled successfully.');
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to cancel booking.'));
    } finally {
      setBusyEventId(null);
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>Explore Events</h1>
          <p className="muted">Browse XYZ Events conferences, workshops, trainings, webinars, hackathons, and cultural showcases.</p>
        </div>
      </div>

      <div className="card filter-bar">
        <div className="search-input">
          <Search size={16} />
          <input
            placeholder="Search title, description, or venue..."
            value={search}
            onChange={(e) => {
              setPage(1);
              setSearch(e.target.value);
            }}
          />
        </div>

        <select
          value={categoryId}
          onChange={(e) => {
            setPage(1);
            setCategoryId(e.target.value ? Number(e.target.value) : '');
          }}
        >
          <option value="">All Categories</option>
          {categories.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>

        <select
          value={virtualFilter}
          onChange={(e) => {
            setPage(1);
            setVirtualFilter(e.target.value as 'all' | 'virtual' | 'inperson');
          }}
        >
          <option value="all">All Formats</option>
          <option value="inperson">In-Person</option>
          <option value="virtual">Virtual</option>
        </select>
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />
      <SuccessAlert message={notice} onDismiss={() => setNotice('')} />

      {loading ? (
        <LoadingSpinner label="Loading events..." />
      ) : events.length === 0 ? (
        <EmptyState title="No events found" description="Try adjusting your search or category filter." />
      ) : (
        <>
          <div className="cards-grid">
            {events.map((ev) => {
              const occupancy = ev.capacity > 0 ? Math.min(100, Math.round((ev.confirmedCount / ev.capacity) * 100)) : 0;
              const isFull = ev.availableSeats <= 0;
              const activeBooking =
                ev.currentUserBookingStatus === 'Confirmed' || ev.currentUserBookingStatus === 'Waitlisted';

              return (
                <article key={ev.id} className="card event-card">
                  <div className="event-card-top">
                    <span className="category-tag">{ev.categoryName}</span>
                    <EventStatusBadge status={ev.status} />
                  </div>

                  <h3>{ev.title}</h3>
                  <p className="muted event-desc">{ev.description}</p>

                  <div className="event-meta">
                    <div>
                      <Calendar size={15} />
                      <span>{new Date(ev.startDateUtc).toLocaleString()}</span>
                    </div>
                    <div>
                      {ev.isVirtual ? <Globe size={15} /> : <MapPin size={15} />}
                      <span>{ev.location}</span>
                    </div>
                    <div>
                      <Users size={15} />
                      <span>
                        {ev.confirmedCount}/{ev.capacity} booked
                        {ev.waitlistCount > 0 ? ` (${ev.waitlistCount} waitlisted)` : ''}
                      </span>
                    </div>
                  </div>

                  <div className="progress-track" aria-label="Seat capacity">
                    <div className="progress-fill" style={{ width: `${occupancy}%` }} />
                  </div>

                  <div className="event-card-footer">
                    {ev.currentUserBookingStatus && (
                      <BookingStatusBadge status={ev.currentUserBookingStatus} />
                    )}

                    {ev.status === 'Published' && !activeBooking && (
                      <button
                        type="button"
                        className={`btn ${isFull ? 'btn-warning' : 'btn-primary'} btn-sm`}
                        disabled={busyEventId === ev.id}
                        onClick={() => handleBook(ev.id)}
                      >
                        {busyEventId === ev.id
                          ? 'Processing...'
                          : isFull
                          ? 'Join Waitlist'
                          : 'Book Seat'}
                      </button>
                    )}

                    {activeBooking && ev.currentUserBookingId && (
                      <button
                        type="button"
                        className="btn btn-outline-danger btn-sm"
                        disabled={busyEventId === ev.id}
                        onClick={() => handleCancelBooking(ev.currentUserBookingId!, ev.id)}
                      >
                        {busyEventId === ev.id ? 'Cancelling...' : 'Cancel Booking'}
                      </button>
                    )}
                  </div>
                </article>
              );
            })}
          </div>

          <div className="pagination">
            <button type="button" className="btn btn-outline btn-sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
              Previous
            </button>
            <span className="muted">
              Page {page} of {totalPages}
            </span>
            <button type="button" className="btn btn-outline btn-sm" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>
              Next
            </button>
          </div>
        </>
      )}
    </div>
  );
}
