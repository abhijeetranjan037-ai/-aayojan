import { useEffect, useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import {
  BarChart3,
  Bell,
  CalendarDays,
  FolderKanban,
  LayoutDashboard,
  LogOut,
  Menu,
  ShieldCheck,
  Ticket,
  UserCircle,
  Users,
  X,
} from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { notificationsApi } from '../api/services';

export function Layout() {
  const { user, logout, hasRole } = useAuth();
  const navigate = useNavigate();
  const [menuOpen, setMenuOpen] = useState(false);
  const [unreadCount, setUnreadCount] = useState(0);

  useEffect(() => {
    let mounted = true;
    notificationsApi
      .getMy(true)
      .then((list) => {
        if (mounted) setUnreadCount(list.length);
      })
      .catch(() => {
        // Ignore badge load error
      });
    return () => {
      mounted = false;
    };
  }, []);

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  const primaryRole = user?.roles[0] ?? 'Participant';

  const closeMenu = () => setMenuOpen(false);

  return (
    <div className="app-shell">
      <aside className={`sidebar ${menuOpen ? 'open' : ''}`}>
        <div className="sidebar-brand">
          <div>
            <span className="brand-mark">Aayojan</span>
            <small className="brand-sub">XYZ Events Pvt Ltd</small>
          </div>
          <button
            type="button"
            className="icon-btn mobile-only"
            onClick={closeMenu}
            aria-label="Close navigation"
          >
            <X size={20} />
          </button>
        </div>

        <nav className="sidebar-nav">
          <div className="nav-section">Participant</div>
          <NavLink to="/events" className="nav-item" onClick={closeMenu}>
            <CalendarDays size={18} />
            <span>Browse Events</span>
          </NavLink>
          <NavLink to="/my-bookings" className="nav-item" onClick={closeMenu}>
            <Ticket size={18} />
            <span>My Bookings</span>
          </NavLink>
          <NavLink to="/notifications" className="nav-item" onClick={closeMenu}>
            <Bell size={18} />
            <span>Notifications</span>
            {unreadCount > 0 && <span className="pill-count">{unreadCount}</span>}
          </NavLink>

          {hasRole('Organiser', 'Admin') && (
            <>
              <div className="nav-section">Organiser</div>
              <NavLink to="/organiser/dashboard" className="nav-item" onClick={closeMenu}>
                <LayoutDashboard size={18} />
                <span>Organiser Dashboard</span>
              </NavLink>
              <NavLink to="/organiser/events" className="nav-item" onClick={closeMenu}>
                <FolderKanban size={18} />
                <span>Manage Events</span>
              </NavLink>
              <NavLink to="/reports/attendance" className="nav-item" onClick={closeMenu}>
                <BarChart3 size={18} />
                <span>Attendance Reports</span>
              </NavLink>
            </>
          )}

          {hasRole('Admin') && (
            <>
              <div className="nav-section">Super Admin</div>
              <NavLink to="/admin/dashboard" className="nav-item" onClick={closeMenu}>
                <ShieldCheck size={18} />
                <span>Admin Dashboard</span>
              </NavLink>
              <NavLink to="/admin/users" className="nav-item" onClick={closeMenu}>
                <Users size={18} />
                <span>Users &amp; Roles</span>
              </NavLink>
            </>
          )}

          <div className="nav-section">Account</div>
          <NavLink to="/profile" className="nav-item" onClick={closeMenu}>
            <UserCircle size={18} />
            <span>My Profile</span>
          </NavLink>
        </nav>

        <div className="sidebar-footer">
          <div className="user-chip">
            <div className="user-avatar">{user?.fullName?.charAt(0).toUpperCase() ?? 'U'}</div>
            <div className="user-meta">
              <div className="user-name">{user?.fullName}</div>
              <span className="role-pill">{primaryRole}</span>
            </div>
          </div>
          <button type="button" className="btn btn-outline btn-sm" onClick={handleLogout}>
            <LogOut size={16} />
            <span>Sign out</span>
          </button>
        </div>
      </aside>

      <div className="main-wrapper">
        <header className="topbar">
          <button
            type="button"
            className="icon-btn mobile-only"
            onClick={() => setMenuOpen(true)}
            aria-label="Open navigation"
          >
            <Menu size={22} />
          </button>
          <div className="topbar-title">Aayojan Event Management</div>
          <div className="topbar-right">
            <span className="role-pill">{primaryRole}</span>
            <span className="muted hide-sm">{user?.email}</span>
          </div>
        </header>

        <main className="main-content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
