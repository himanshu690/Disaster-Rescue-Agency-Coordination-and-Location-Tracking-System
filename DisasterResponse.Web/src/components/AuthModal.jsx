import { useState } from 'react';

export default function AuthModal({ open, onClose, onLogin, onRegisterAuthority, onRegisterAgency }) {
  const [mode, setMode] = useState('login');
  const [error, setError] = useState('');

  const [loginForm, setLoginForm] = useState({ email: '', password: '' });
  const [authForm, setAuthForm] = useState({ fullName: '', email: '', password: '' });
  const [agForm, setAgForm] = useState({
    fullName: '',
    organizationName: '',
    email: '',
    password: '',
    registrationNumber: '',
    contactPerson: '',
    phone: '',
    address: '',
    latitude: 28.6139,
    longitude: 77.2090,
    servicesCsv: '',
    disasterTypesCsv: '',
    resourcesSummary: '',
    teamSize: 12
  });

  if (!open) return null;

  const runAction = async (fn) => {
    setError('');
    try {
      await fn();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div className="modal-backdrop">
      <div className="modal">
        <div className="modal-header">
          <h2>Account Access</h2>
          <button className="btn-icon" onClick={onClose}>
            &times;
          </button>
        </div>

        <div className="demo-box">
          <div className="demo-title">Quick Demo Sign-In</div>
          <div className="demo-buttons">
            <button
              className="btn btn-sm"
              onClick={() => runAction(() => onLogin('admin@disasterresponse.gov', 'Admin@123'))}
            >
              Administrator
            </button>
            <button
              className="btn btn-sm"
              onClick={() =>
                runAction(() => onLogin('authority@disasterresponse.gov', 'Authority@123'))
              }
            >
              Authorized Authority
            </button>
            <button
              className="btn btn-sm"
              onClick={() => runAction(() => onLogin('medical@rescue.org', 'Agency@123'))}
            >
              Rescue Agency (Medical)
            </button>
          </div>
        </div>

        <div className="auth-switch">
          <button
            className={`tab-sm ${mode === 'login' ? 'active' : ''}`}
            onClick={() => {
              setMode('login');
              setError('');
            }}
          >
            Sign In
          </button>
          <button
            className={`tab-sm ${mode === 'regAuthority' ? 'active' : ''}`}
            onClick={() => {
              setMode('regAuthority');
              setError('');
            }}
          >
            Register Authority
          </button>
          <button
            className={`tab-sm ${mode === 'regAgency' ? 'active' : ''}`}
            onClick={() => {
              setMode('regAgency');
              setError('');
            }}
          >
            Register Rescue Agency
          </button>
        </div>

        {mode === 'login' && (
          <form
            onSubmit={(e) => {
              e.preventDefault();
              runAction(() => onLogin(loginForm.email, loginForm.password));
            }}
          >
            <label>Email</label>
            <input
              type="email"
              required
              value={loginForm.email}
              onChange={(e) => setLoginForm((p) => ({ ...p, email: e.target.value }))}
            />
            <label>Password</label>
            <input
              type="password"
              required
              value={loginForm.password}
              onChange={(e) => setLoginForm((p) => ({ ...p, password: e.target.value }))}
            />
            <button type="submit" className="btn btn-primary full">
              Sign In
            </button>
          </form>
        )}

        {mode === 'regAuthority' && (
          <form
            onSubmit={(e) => {
              e.preventDefault();
              runAction(() => onRegisterAuthority(authForm));
            }}
          >
            <label>Full Name</label>
            <input
              type="text"
              required
              value={authForm.fullName}
              onChange={(e) => setAuthForm((p) => ({ ...p, fullName: e.target.value }))}
            />
            <label>Email</label>
            <input
              type="email"
              required
              value={authForm.email}
              onChange={(e) => setAuthForm((p) => ({ ...p, email: e.target.value }))}
            />
            <label>Password</label>
            <input
              type="password"
              required
              minLength={6}
              value={authForm.password}
              onChange={(e) => setAuthForm((p) => ({ ...p, password: e.target.value }))}
            />
            <button type="submit" className="btn btn-primary full">
              Create Authority Account
            </button>
          </form>
        )}

        {mode === 'regAgency' && (
          <form
            onSubmit={(e) => {
              e.preventDefault();
              runAction(() =>
                onRegisterAgency({
                  ...agForm,
                  latitude: Number(agForm.latitude),
                  longitude: Number(agForm.longitude),
                  teamSize: Number(agForm.teamSize)
                })
              );
            }}
          >
            <div className="grid-2">
              <div>
                <label>Account Name</label>
                <input
                  type="text"
                  required
                  value={agForm.fullName}
                  onChange={(e) => setAgForm((p) => ({ ...p, fullName: e.target.value }))}
                />
              </div>
              <div>
                <label>Organization Name</label>
                <input
                  type="text"
                  required
                  value={agForm.organizationName}
                  onChange={(e) => setAgForm((p) => ({ ...p, organizationName: e.target.value }))}
                />
              </div>
            </div>
            <div className="grid-2">
              <div>
                <label>Email</label>
                <input
                  type="email"
                  required
                  value={agForm.email}
                  onChange={(e) => setAgForm((p) => ({ ...p, email: e.target.value }))}
                />
              </div>
              <div>
                <label>Password</label>
                <input
                  type="password"
                  required
                  minLength={6}
                  value={agForm.password}
                  onChange={(e) => setAgForm((p) => ({ ...p, password: e.target.value }))}
                />
              </div>
            </div>
            <div className="grid-2">
              <div>
                <label>Registration #</label>
                <input
                  type="text"
                  required
                  placeholder="REG-2026-01"
                  value={agForm.registrationNumber}
                  onChange={(e) =>
                    setAgForm((p) => ({ ...p, registrationNumber: e.target.value }))
                  }
                />
              </div>
              <div>
                <label>Contact Person</label>
                <input
                  type="text"
                  required
                  value={agForm.contactPerson}
                  onChange={(e) => setAgForm((p) => ({ ...p, contactPerson: e.target.value }))}
                />
              </div>
            </div>
            <div className="grid-2">
              <div>
                <label>Phone</label>
                <input
                  type="text"
                  required
                  value={agForm.phone}
                  onChange={(e) => setAgForm((p) => ({ ...p, phone: e.target.value }))}
                />
              </div>
              <div>
                <label>Team Size</label>
                <input
                  type="number"
                  min={1}
                  required
                  value={agForm.teamSize}
                  onChange={(e) => setAgForm((p) => ({ ...p, teamSize: e.target.value }))}
                />
              </div>
            </div>
            <label>Address</label>
            <input
              type="text"
              required
              value={agForm.address}
              onChange={(e) => setAgForm((p) => ({ ...p, address: e.target.value }))}
            />
            <div className="grid-2">
              <div>
                <label>Latitude</label>
                <input
                  type="number"
                  step="0.0001"
                  required
                  value={agForm.latitude}
                  onChange={(e) => setAgForm((p) => ({ ...p, latitude: e.target.value }))}
                />
              </div>
              <div>
                <label>Longitude</label>
                <input
                  type="number"
                  step="0.0001"
                  required
                  value={agForm.longitude}
                  onChange={(e) => setAgForm((p) => ({ ...p, longitude: e.target.value }))}
                />
              </div>
            </div>
            <label>Services (comma-separated)</label>
            <input
              type="text"
              required
              placeholder="Medical, Search & Rescue"
              value={agForm.servicesCsv}
              onChange={(e) => setAgForm((p) => ({ ...p, servicesCsv: e.target.value }))}
            />
            <label>Disaster Types (comma-separated)</label>
            <input
              type="text"
              required
              placeholder="Flood, Earthquake"
              value={agForm.disasterTypesCsv}
              onChange={(e) => setAgForm((p) => ({ ...p, disasterTypesCsv: e.target.value }))}
            />
            <label>Resources Summary</label>
            <input
              type="text"
              required
              placeholder="2 Ambulances, 1 Rescue Boat"
              value={agForm.resourcesSummary}
              onChange={(e) => setAgForm((p) => ({ ...p, resourcesSummary: e.target.value }))}
            />
            <button type="submit" className="btn btn-primary full">
              Register Agency (Pending Verification)
            </button>
          </form>
        )}

        {error && <div className="form-msg">{error}</div>}
      </div>
    </div>
  );
}
