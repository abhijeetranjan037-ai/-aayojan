import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { categoriesApi, usersApi } from '../api/services';
import { extractErrorMessage } from '../api/client';
import type { AppRole, EventCategory, UserProfile } from '../types/models';
import { ErrorAlert, LoadingSpinner, SuccessAlert } from '../components/UiStates';

export function AdminUsersPage() {
  const [users, setUsers] = useState<UserProfile[]>([]);
  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [catName, setCatName] = useState('');
  const [catSlug, setCatSlug] = useState('');
  const [catDesc, setCatDesc] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [userRes, cats] = await Promise.all([
        usersApi.getUsers(search.trim() || undefined, 1, 50),
        categoriesApi.getAll(true),
      ]);
      setUsers(userRes.items);
      setCategories(cats);
    } catch (err) {
      setError(extractErrorMessage(err, 'Failed to load users and categories.'));
    } finally {
      setLoading(false);
    }
  }, [search]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const handleRoleChange = async (userId: string, role: AppRole) => {
    setError('');
    setNotice('');
    try {
      await usersApi.updateRole(userId, role);
      setNotice(`Role updated to ${role}.`);
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleStatusToggle = async (u: UserProfile) => {
    setError('');
    setNotice('');
    try {
      await usersApi.updateStatus(u.id, !u.isActive);
      setNotice(`Account ${!u.isActive ? 'activated' : 'deactivated'}.`);
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleAddCategory = async (e: FormEvent) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await categoriesApi.create({ name: catName, slug: catSlug, description: catDesc || undefined });
      setCatName('');
      setCatSlug('');
      setCatDesc('');
      setNotice('Category added.');
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <div className="page-header">
        <div>
          <h1>Users, Roles &amp; Categories</h1>
          <p className="muted">Assign Admin, Organiser, or Participant roles and configure event categories.</p>
        </div>
        <input
          placeholder="Search users..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          style={{ maxWidth: 260 }}
        />
      </div>

      <ErrorAlert message={error} onDismiss={() => setError('')} />
      <SuccessAlert message={notice} onDismiss={() => setNotice('')} />

      {loading ? (
        <LoadingSpinner label="Loading users..." />
      ) : (
        <div className="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Department</th>
                <th>Role</th>
                <th>Status</th>
                <th>Toggle Active</th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => {
                const role = u.roles[0] ?? 'Participant';
                return (
                  <tr key={u.id}>
                    <td><strong>{u.fullName}</strong></td>
                    <td>{u.email}</td>
                    <td>{u.department || '—'}</td>
                    <td>
                      <select
                        value={role}
                        onChange={(e) => handleRoleChange(u.id, e.target.value as AppRole)}
                      >
                        <option value="Participant">Participant</option>
                        <option value="Organiser">Organiser</option>
                        <option value="Admin">Admin</option>
                      </select>
                    </td>
                    <td>
                      <span className={`badge ${u.isActive ? 'badge-success' : 'badge-danger'}`}>
                        {u.isActive ? 'Active' : 'Inactive'}
                      </span>
                    </td>
                    <td>
                      <button
                        type="button"
                        className="btn btn-outline btn-xs"
                        onClick={() => handleStatusToggle(u)}
                      >
                        {u.isActive ? 'Deactivate' : 'Activate'}
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      <div className="grid-2">
        <div className="card">
          <h3>Configured Categories</h3>
          <ul className="simple-list">
            {categories.map((c) => (
              <li key={c.id}>
                <strong>{c.name}</strong> (<code>{c.slug}</code>)
              </li>
            ))}
          </ul>
        </div>

        <form className="card form-stack" onSubmit={handleAddCategory}>
          <h3>Add Event Category</h3>
          <label className="field">
            <span>Name</span>
            <input required value={catName} onChange={(e) => setCatName(e.target.value)} placeholder="Townhall" />
          </label>
          <label className="field">
            <span>Slug (lowercase-hyphens)</span>
            <input required value={catSlug} onChange={(e) => setCatSlug(e.target.value)} placeholder="townhall" />
          </label>
          <label className="field">
            <span>Description</span>
            <input value={catDesc} onChange={(e) => setCatDesc(e.target.value)} placeholder="Quarterly leadership townhalls" />
          </label>
          <button type="submit" className="btn btn-primary btn-sm">Add Category</button>
        </form>
      </div>
    </div>
  );
}
