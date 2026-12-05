import type { BookingStatus, EventStatus } from '../types/models';

export function EventStatusBadge({ status }: { status: EventStatus }) {
  const map: Record<EventStatus, string> = {
    Draft: 'badge badge-neutral',
    Published: 'badge badge-success',
    Cancelled: 'badge badge-danger',
    Completed: 'badge badge-info',
  };
  return <span className={map[status]}>{status}</span>;
}

export function BookingStatusBadge({ status, waitlistPosition }: { status: BookingStatus; waitlistPosition?: number | null }) {
  const map: Record<BookingStatus, string> = {
    Confirmed: 'badge badge-success',
    Waitlisted: 'badge badge-warning',
    Cancelled: 'badge badge-danger',
  };
  return (
    <span className={map[status]}>
      {status === 'Waitlisted' && waitlistPosition ? `Waitlisted #${waitlistPosition}` : status}
    </span>
  );
}
