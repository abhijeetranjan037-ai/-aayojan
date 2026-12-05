import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { extractErrorMessage } from '../api/client';
import { ErrorAlert } from '../components/UiStates';

export function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();

  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [department, setDepartment] = useState('');
  const [jobTitle, setJobTitle] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      await register({
        fullName,
        email,
        password,
        phoneNumber: phoneNumber || undefined,
        department: department || undefined,
        jobTitle: jobTitle || undefined,
      });
      navigate('/events', { replace: true });
    } catch (err) {
      setError(extractErrorMessage(err, 'Registration failed.'));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="auth-wrapper">
      <div className="auth-card card">
        <div className="auth-header">
          <span className="brand-mark">Aayojan</span>
          <p className="muted">Create your participant account</p>
        </div>

        <ErrorAlert message={error} onDismiss={() => setError('')} />

        <form onSubmit={handleSubmit} className="form-stack">
          <label className="field">
            <span>Full Name *</span>
            <input required value={fullName} onChange={(e) => setFullName(e.target.value)} placeholder="Ananya Iyer" />
          </label>

          <label className="field">
            <span>Work Email *</span>
            <input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} placeholder="ananya@xyzevents.com" />
          </label>

          <label className="field">
            <span>Password * (8+ chars, upper/lower/digit/symbol)</span>
            <input type="password" required value={password} onChange={(e) => setPassword(e.target.value)} placeholder="Password@123!" />
          </label>

          <div className="grid-2">
            <label className="field">
              <span>Department</span>
              <input value={department} onChange={(e) => setDepartment(e.target.value)} placeholder="Engineering" />
            </label>
            <label className="field">
              <span>Job Title</span>
              <input value={jobTitle} onChange={(e) => setJobTitle(e.target.value)} placeholder="Software Engineer" />
            </label>
          </div>

          <label className="field">
            <span>Phone Number</span>
            <input value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} placeholder="+919876543210" />
          </label>

          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Creating account...' : 'Register'}
          </button>
        </form>

        <div className="auth-links">
          <Link to="/login">Already have an account? Sign in</Link>
        </div>
      </div>
    </div>
  );
}
