import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { BellRing, Plus, Users } from 'lucide-react';
import { categoriesApi, eventsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { EventCategory, EventDto, SaveEventPayload } from '../types/models';
import { EventStatusBadge } from '../components/StatusBadge';
import { EmptyState, ErrorAlert, LoadingSpinner, SuccessAlert } from '../components/UiStates';

const defaultStart = () => {
  const d = new Date(Date.now() + 7 * 86400_000);
  d.setMinutes(0, 0, 0);
  return d.toISOString().slice(0, 16);
};

const defaultEnd = () => {
  const d = new Date(Date.now() + 7 * 86400_000 + 3 * 3600_000);
  d.setMinutes(0, 0, 0);
  return d.toISOString().slice(0, 16);
};

export function ManageEventsPage() {
  const [events, setEvents] = useState<EventDto[]>([]);
  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [loading, setLoading] = useState(true);
  const [showForm, setShowForm] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [location, setLocation] = useState('');
  const [isVirtual, setIsVirtual] = useState(false);
  const [startLocal, setStartLocal] = useState(defaultStart());
  const [endLocal, setEndLocal] = useState(defaultEnd());
  const [capacity, setCapacity] = useState(50);
  const [categoryId, setCategoryId] = useState<number>(1);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [cats, res] = await Promise.all([
        categoriesApi.getAll(),
        eventsApi.getMyEvents({ page: 1, pageSize: 50, sortBy: 'created', sortDesc: true }),
      ]);
      setCategories(cats);
      if (cats.length > 0 && !cats.some((c) => c.id === categoryId)) {
        setCategoryId(cats[0].id);
      }
      setEvents(res.items);
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to load events.'));
    } finally {
      setLoading(false);
    }
  }, [categoryId]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const openCreate = () => {
    setEditingId(null);
    setTitle('');
    setDescription('');
    setLocation('');
    setIsVirtual(false);
    setStartLocal(defaultStart());
    setEndLocal(defaultEnd());
    setCapacity(50);
    setCategoryId(categories[0]?.id ?? 1);
    setShowForm(true);
  };

  const openEdit = (ev: EventDto) => {
    setEditingId(ev.id);
    setTitle(ev.title);
    setDescription(ev.description);
    setLocation(ev.location);
    setIsVirtual(ev.isVirtual);
    setStartLocal(new Date(ev.startDateUtc).toISOString().slice(0, 16));
    setEndLocal(new Date(ev.endDateUtc).toISOString().slice(0, 16));
    setCapacity(ev.capacity);
    setCategoryId(ev.categoryId);
    setShowForm(true);
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError('');
    setNotice('');

    const payload: SaveEventPayload = {
      title,
      description,
      location,
      isVirtual,
      startDateUtc: new Date(startLocal).toISOString(),
      endDateUtc: new Date(endLocal).toISOString(),
      capacity: Number(capacity),
      categoryId: Number(categoryId),
    };

    try {
      if (editingId) {
        await eventsApi.update(editingId, payload);
        setNotice('Event updated successfully.');
      } else {
        await eventsApi.create(payload);
        setNotice('Draft event created. Publish it when ready for participants.');
      }
      setShowForm(false);
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  const runAction = async (fn: () => Promise<unknown>, successMessage: string) => {
    setError('');
    setNotice('');
    try {
      await fn();
      setNotice(successMessage);
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>Manage Events</h1>
          <p className="muted">Create drafts, publish events, control capacity, send reminders, or cancel.</p>
        </div>
        <button type="button" className="btn btn-primary btn-sm" onClick={openCreate}>
          <Plus size={16} /> New Event
        </button>
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />
      <SuccessAlert message={notice} onDismiss={() => setNotice('')} />

      {showForm && (
        <form className="card form-stack" onSubmit={handleSubmit}>
          <h3>{editingId ? 'Edit Event' : 'Create Draft Event'}</h3>
          <div className="grid-2">
            <label className="field">
              <span>Title *</span>
              <input required value={title} onChange={(e) => setTitle(e.target.value)} />
            </label>
            <label className="field">
              <span>Category *</span>
              <select value={categoryId} onChange={(e) => setCategoryId(Number(e.target.value))}>
                {categories.map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </select>
            </label>
          </div>

          <label className="field">
            <span>Description *</span>
            <textarea rows={3} required value={description} onChange={(e) => setDescription(e.target.value)} />
          </label>

          <div className="grid-2">
            <label className="field">
              <span>Location / Meeting Link *</span>
              <input required value={location} onChange={(e) => setLocation(e.target.value)} />
            </label>
            <label className="field">
              <span>Capacity *</span>
              <input type="number" min={1} max={50000} required value={capacity} onChange={(e) => setCapacity(Number(e.target.value))} />
            </label>
          </div>

          <div className="grid-2">
            <label className="field">
              <span>Start Date &amp; Time</span>
              <input type="datetime-local" required value={startLocal} onChange={(e) => setStartLocal(e.target.value)} />
            </label>
            <label className="field">
              <span>End Date &amp; Time</span>
              <input type="datetime-local" required value={endLocal} onChange={(e) => setEndLocal(e.target.value)} />
            </label>
          </div>

          <label className="checkbox-row">
            <input type="checkbox" checked={isVirtual} onChange={(e) => setIsVirtual(e.target.checked)} />
            <span>Virtual event (online webinar / Teams)</span>
          </label>

          <div className="row-actions">
            <button type="submit" className="btn btn-primary btn-sm" disabled={saving}>
              {saving ? 'Saving...' : editingId ? 'Update Event' : 'Create Draft'}
            </button>
            <button type="button" className="btn btn-outline btn-sm" onClick={() => setShowForm(false)}>
              Cancel
            </button>
          </div>
        </form>
      )}

      {loading ? (
        <LoadingSpinner label="Loading managed events..." />
      ) : events.length === 0 ? (
        <EmptyState title="No events created yet" description="Click 'New Event' to draft your first event." />
      ) : (
        <div className="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Title</th>
                <th>Category</th>
                <th>Schedule</th>
                <th>Status</th>
                <th>Bookings / Cap</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {events.map((ev) => (
                <tr key={ev.id}>
                  <td>
                    <strong>{ev.title}</strong>
                    <div className="muted small">{ev.location}</div>
                  </td>
                  <td>{ev.categoryName}</td>
                  <td>{new Date(ev.startDateUtc).toLocaleString()}</td>
                  <td><EventStatusBadge status={ev.status} /></td>
                  <td>
                    {ev.confirmedCount} / {ev.capacity}
                    {ev.waitlistCount > 0 && <div className="muted small">+{ev.waitlistCount} waitlisted</div>}
                  </td>
                  <td>
                    <div className="row-actions">
                      <Link to={`/organiser/events/${ev.id}/participants`} className="btn btn-outline btn-xs">
                        <Users size={13} /> Roster
                      </Link>
                      {ev.status !== 'Cancelled' && ev.status !== 'Completed' && (
                        <button type="button" className="btn btn-outline btn-xs" onClick={() => openEdit(ev)}>
                          Edit
                        </button>
                      )}
                      {ev.status === 'Draft' && (
                        <>
                          <button
                            type="button"
                            className="btn btn-primary btn-xs"
                            onClick={() => runAction(() => eventsApi.publish(ev.id), 'Event published!')}
                          >
                            Publish
                          </button>
                          <button
                            type="button"
                            className="btn btn-outline-danger btn-xs"
                            onClick={() => runAction(() => eventsApi.delete(ev.id), 'Draft deleted.')}
                          >
                            Delete
                          </button>
                        </>
                      )}
                      {ev.status === 'Published' && (
                        <>
                          <button
                            type="button"
                            className="btn btn-outline btn-xs"
                            onClick={() =>
                              runAction(
                                async () => {
                                  const res = await eventsApi.sendReminders(ev.id);
                                  setNotice(`Sent ${res.sentCount} reminder(s).`);
                                },
                                'Reminders dispatched.'
                              )
                            }
                          >
                            <BellRing size={13} /> Remind
                          </button>
                          <button
                            type="button"
                            className="btn btn-outline btn-xs"
                            onClick={() => runAction(() => eventsApi.complete(ev.id), 'Event marked Completed.')}
                          >
                            Complete
                          </button>
                          <button
                            type="button"
                            className="btn btn-outline-danger btn-xs"
                            onClick={() => runAction(() => eventsApi.cancel(ev.id), 'Event cancelled and participants notified.')}
                          >
                            Cancel Event
                          </button>
                        </>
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
