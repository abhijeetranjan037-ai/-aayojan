import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { authApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import { ErrorAlert, SuccessAlert } from '../components/UiStates';

export function ForgotPasswordPage() {
  const [step, setStep] = useState<'request' | 'reset'>('request');
  const [email, setEmail] = useState('');
  const [token, setToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const handleRequest = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    setSuccess('');
    setSubmitting(true);
    try {
      const res = await authApi.forgotPassword(email);
      setSuccess(res.message);
      if (res.resetToken) {
        setToken(res.resetToken);
      }
      setStep('reset');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleReset = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    setSuccess('');
    setSubmitting(true);
    try {
      const msg = await authApi.resetPassword(email, token, newPassword);
      setSuccess(`${msg} You can now sign in with your new password.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="auth-wrapper">
      <div className="auth-card card">
        <div className="auth-header">
          <span className="brand-mark">Reset Password</span>
          <p className="muted">Recover access to your Aayojan account</p>
        </div>

        <ErrorAlert message={error} onDismiss={() => setError('')} />
        <SuccessAlert message={success} />

        {step === 'request' ? (
          <form onSubmit={handleRequest} className="form-stack">
            <label className="field">
              <span>Account Email</span>
              <input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
            </label>
            <button type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? 'Sending...' : 'Send Reset Token'}
            </button>
          </form>
        ) : (
          <form onSubmit={handleReset} className="form-stack">
            <label className="field">
              <span>Reset Token</span>
              <input required value={token} onChange={(e) => setToken(e.target.value)} />
            </label>
            <label className="field">
              <span>New Password</span>
              <input type="password" required value={newPassword} onChange={(e) => setNewPassword(e.target.value)} />
            </label>
            <button type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? 'Resetting...' : 'Reset Password'}
            </button>
          </form>
        )}

        <div className="auth-links">
          <Link to="/login">Back to Sign In</Link>
        </div>
      </div>
    </div>
  );
}
