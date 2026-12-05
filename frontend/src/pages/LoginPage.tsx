import { useState, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { extractErrorMessage } from '../api/client';
import { ErrorAlert } from '../components/UiStates';

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  const from = (location.state as { from?: { pathname?: string } } | null)?.from?.pathname;

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      const user = await login(email, password);
      if (from) {
        navigate(from, { replace: true });
      } else if (user.roles.includes('Admin')) {
        navigate('/admin/dashboard', { replace: true });
      } else if (user.roles.includes('Organiser')) {
        navigate('/organiser/dashboard', { replace: true });
      } else {
        navigate('/events', { replace: true });
      }
    } catch (err) {
      setError(extractErrorMessage(err, 'Invalid email or password.'));
    } finally {
      setSubmitting(false);
    }
  };

  const fillDemo = (demoEmail: string, demoPassword: string) => {
    setEmail(demoEmail);
    setPassword(demoPassword);
  };

  return (
    <div className="auth-wrapper">
      <div className="auth-card card">
        <div className="auth-header">
          <span className="brand-mark">Aayojan</span>
          <p className="muted">XYZ Events Pvt Ltd — Event Management Portal</p>
        </div>

        <ErrorAlert message={error} onDismiss={() => setError('')} />

        <form onSubmit={handleSubmit} className="form-stack">
          <label className="field">
            <span>Email</span>
            <input
              type="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="you@xyzevents.com"
            />
          </label>

          <label className="field">
            <span>Password</span>
            <input
              type="password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Enter password"
            />
          </label>

          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Signing in...' : 'Sign In'}
          </button>
        </form>

        <div className="demo-box">
          <div className="demo-title">Quick Demo Credentials</div>
          <div className="demo-actions">
            <button type="button" className="btn btn-outline btn-xs" onClick={() => fillDemo('admin@xyzevents.com', 'Admin@123!')}>
              Admin
            </button>
            <button type="button" className="btn btn-outline btn-xs" onClick={() => fillDemo('organiser@xyzevents.com', 'Organiser@123!')}>
              Organiser
            </button>
            <button type="button" className="btn btn-outline btn-xs" onClick={() => fillDemo('participant@xyzevents.com', 'Participant@123!')}>
              Participant
            </button>
          </div>
        </div>

        <div className="auth-links">
          <Link to="/register">Create Participant account</Link>
          <Link to="/forgot-password">Forgot password?</Link>
        </div>
      </div>
    </div>
  );
}
