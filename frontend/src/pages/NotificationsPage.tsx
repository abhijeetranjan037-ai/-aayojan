import { useCallback, useEffect, useState } from 'react';
import { Bell, Check } from 'lucide-react';
import { notificationsApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { NotificationDto } from '../types/models';
import { EmptyState, ErrorAlert, LoadingSpinner } from '../components/UiStates';

export function NotificationsPage() {
  const [items, setItems] = useState<NotificationDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadNotifications = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const list = await notificationsApi.getMy(false);
      setItems(list);
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to load notifications.'));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadNotifications();
  }, [loadNotifications]);

  const markRead = async (id: number) => {
    try {
      await notificationsApi.markAsRead(id);
      setItems((prev) => prev.map((n) => (n.id === id ? { ...n, isRead: true } : n)));
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>Notifications</h1>
          <p className="muted">Booking confirmations, waitlist promotions, event reminders, and cancellation alerts.</p>
        </div>
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />

      {loading ? (
        <LoadingSpinner label="Loading notifications..." />
      ) : items.length === 0 ? (
        <EmptyState title="No notifications" description="Activity updates will appear here." />
      ) : (
        <div className="list-stack">
          {items.map((n) => (
            <div key={n.id} className={`card notif-item ${n.isRead ? '' : 'unread'}`}>
              <div className="notif-icon">
                <Bell size={18} />
              </div>
              <div className="notif-body">
                <div className="notif-top">
                  <strong>{n.subject}</strong>
                  <span className="muted small">{new Date(n.createdAtUtc).toLocaleString()}</span>
                </div>
                <p>{n.message}</p>
                <span className="badge badge-neutral">{n.type}</span>
              </div>
              {!n.isRead && (
                <button type="button" className="btn btn-outline btn-xs" onClick={() => markRead(n.id)}>
                  <Check size={14} /> Mark Read
                </button>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
