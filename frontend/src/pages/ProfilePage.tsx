import { useState, type FormEvent } from 'react';
import { authApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { ErrorAlert, SuccessAlert } from '../components/UiStates';

export function ProfilePage() {
  const { user, refreshProfile } = useAuth();
  const [fullName, setFullName] = useState(user?.fullName ?? '');
  const [phoneNumber, setPhoneNumber] = useState(user?.phoneNumber ?? '');
  const [department, setDepartment] = useState(user?.department ?? '');
  const [jobTitle, setJobTitle] = useState(user?.jobTitle ?? '');

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');

  const [savingProfile, setSavingProfile] = useState(false);
  const [savingPass, setSavingPass] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const handleProfileSave = async (e: FormEvent) => {
    e.preventDefault();
    setSavingProfile(true);
    setError('');
    setNotice('');
    try {
      await authApi.updateProfile({ fullName, phoneNumber, department, jobTitle });
      await refreshProfile();
      setNotice('Profile updated successfully.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setSavingProfile(false);
    }
  };

  const handlePasswordChange = async (e: FormEvent) => {
    e.preventDefault();
    setSavingPass(true);
    setError('');
    setNotice('');
    try {
      await authApi.changePassword(currentPassword, newPassword);
      setCurrentPassword('');
      setNewPassword('');
      setNotice('Password changed successfully.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setSavingPass(false);
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>My Profile</h1>
          <p className="muted">Update your contact details or rotate your account password.</p>
        </div>
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />
      <SuccessAlert message={notice} onDismiss={() => setNotice('')} />

      <div className="grid-2">
        <form className="card form-stack" onSubmit={handleProfileSave}>
          <h3>Personal Details</h3>
          <label className="field">
            <span>Email</span>
            <input disabled value={user?.email ?? ''} />
          </label>
          <label className="field">
            <span>Full Name</span>
            <input required value={fullName} onChange={(e) => setFullName(e.target.value)} />
          </label>
          <label className="field">
            <span>Phone Number</span>
            <input value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} />
          </label>
          <label className="field">
            <span>Department</span>
            <input value={department} onChange={(e) => setDepartment(e.target.value)} />
          </label>
          <label className="field">
            <span>Job Title</span>
            <input value={jobTitle} onChange={(e) => setJobTitle(e.target.value)} />
          </label>
          <button type="submit" className="btn btn-primary" disabled={savingProfile}>
            {savingProfile ? 'Saving...' : 'Save Profile'}
          </button>
        </form>

        <form className="card form-stack" onSubmit={handlePasswordChange}>
          <h3>Change Password</h3>
          <label className="field">
            <span>Current Password</span>
            <input type="password" required value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} />
          </label>
          <label className="field">
            <span>New Password</span>
            <input type="password" required value={newPassword} onChange={(e) => setNewPassword(e.target.value)} />
          </label>
          <button type="submit" className="btn btn-outline" disabled={savingPass}>
            {savingPass ? 'Updating...' : 'Update Password'}
          </button>
        </form>
      </div>
    </div>
  );
}
