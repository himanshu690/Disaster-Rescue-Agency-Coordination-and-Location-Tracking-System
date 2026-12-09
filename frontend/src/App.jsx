import { useCallback, useEffect, useState } from 'react';
import { apiRequest } from './api';
import MapSearchTab from './components/MapSearchTab';
import IncidentsTab from './components/IncidentsTab';
import AgencyPortalTab from './components/AgencyPortalTab';
import AdminConsoleTab from './components/AdminConsoleTab';
import AuthModal from './components/AuthModal';
import CoordinateModal from './components/CoordinateModal';

export default function App() {
  const [token, setToken] = useState(() => localStorage.getItem('dr_token'));
  const [user, setUser] = useState(() => {
    const raw = localStorage.getItem('dr_user');
    return raw ? JSON.parse(raw) : null;
  });

  const [activeTab, setActiveTab] = useState('map');
  const [authOpen, setAuthOpen] = useState(false);
  const [coordAgency, setCoordAgency] = useState(null);
  const [toast, setToast] = useState('');
  const [syncingLive, setSyncingLive] = useState(false);

  const [stats, setStats] = useState({
    verifiedAgencies: '-',
    availableAgencies: '-',
    activeIncidents: '-',
    pendingVerifications: '-'
  });
  const [incidents, setIncidents] = useState([]);
  const [agencies, setAgencies] = useState([]);
  const [myAgency, setMyAgency] = useState(null);
  const [myCoordinations, setMyCoordinations] = useState([]);
  const [adminAgencies, setAdminAgencies] = useState([]);
  const [adminUsers, setAdminUsers] = useState([]);

  const [filters, setFilters] = useState({
    incidentId: '',
    lat: 28.6139,
    lng: 77.2090,
    maxDistanceKm: 25,
    service: '',
    disasterType: '',
    availability: ''
  });

  const notify = (msg) => {
    setToast(msg);
    setTimeout(() => setToast(''), 3200);
  };

  const searchAgencies = useCallback(async () => {
    const params = new URLSearchParams();
    if (filters.lat !== '' && filters.lng !== '') {
      params.set('lat', filters.lat);
      params.set('lng', filters.lng);
    }
    if (filters.maxDistanceKm) params.set('maxDistanceKm', filters.maxDistanceKm);
    if (filters.service) params.set('service', filters.service);
    if (filters.disasterType) params.set('disasterType', filters.disasterType);
    if (filters.availability) params.set('availability', filters.availability);

    const data = await apiRequest(`/api/agencies/search?${params.toString()}`, token);
    setAgencies(data);
  }, [filters, token]);

  const refreshAll = useCallback(async () => {
    const [statsData, incidentsData] = await Promise.all([
      apiRequest('/api/admin/stats', token),
      apiRequest('/api/incidents', token)
    ]);
    setStats(statsData);
    setIncidents(incidentsData);
    await searchAgencies();

    if (user?.role === 'RescueAgency') {
      const me = await apiRequest('/api/agencies/me', token);
      setMyAgency(me);
      const coords = await apiRequest(`/api/coordinations?agencyId=${me.id}`, token);
      setMyCoordinations(coords);
    } else {
      setMyAgency(null);
      setMyCoordinations([]);
    }

    if (user?.role === 'Administrator') {
      const [allAg, allUsers] = await Promise.all([
        apiRequest('/api/agencies/search?includeUnverified=true', token),
        apiRequest('/api/admin/users', token)
      ]);
      setAdminAgencies(allAg);
      setAdminUsers(allUsers);
    } else {
      setAdminAgencies([]);
      setAdminUsers([]);
    }
  }, [token, user, searchAgencies]);

  useEffect(() => {
    refreshAll().catch((err) => notify(err.message));
  }, [refreshAll]);

  const saveAuth = (auth) => {
    const u = {
      userId: auth.userId,
      fullName: auth.fullName,
      email: auth.email,
      role: auth.role,
      agencyId: auth.agencyId
    };
    localStorage.setItem('dr_token', auth.token);
    localStorage.setItem('dr_user', JSON.stringify(u));
    setToken(auth.token);
    setUser(u);
    setAuthOpen(false);
    notify(`Signed in as ${auth.fullName}`);
  };

  const handleLogout = () => {
    localStorage.removeItem('dr_token');
    localStorage.removeItem('dr_user');
    setToken(null);
    setUser(null);
    notify('Signed out');
  };

  const handleLogin = async (email, password) => {
    const res = await apiRequest('/api/auth/login', null, {
      method: 'POST',
      body: JSON.stringify({ email, password })
    });
    saveAuth(res);
  };

  const handleRegisterAuthority = async (payload) => {
    const res = await apiRequest('/api/auth/register-authority', null, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
    saveAuth(res);
  };

  const handleRegisterAgency = async (payload) => {
    const res = await apiRequest('/api/auth/register-agency', null, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
    saveAuth(res);
  };

  const handleCreateIncident = async (payload) => {
    try {
      await apiRequest('/api/incidents', token, {
        method: 'POST',
        body: JSON.stringify(payload)
      });
      notify('Disaster incident reported');
      await refreshAll();
    } catch (err) {
      notify(err.message);
    }
  };

  const handleUpdateIncidentStatus = async (id, status) => {
    try {
      await apiRequest(`/api/incidents/${id}/status`, token, {
        method: 'PATCH',
        body: JSON.stringify({ status })
      });
      notify(`Incident marked ${status}`);
      await refreshAll();
    } catch (err) {
      notify(err.message);
    }
  };

  const handleSyncLiveDisasters = async () => {
    if (!user || (user.role !== 'AuthorizedAuthority' && user.role !== 'Administrator')) {
      notify('Sign in as Authorized Authority or Administrator to sync live feeds');
      setAuthOpen(true);
      return;
    }
    setSyncingLive(true);
    try {
      const res = await apiRequest('/api/incidents/sync-live', token, { method: 'POST' });
      notify(
        `Synced ${res.addedCount} new live disasters (NASA EONET: ${res.eonetAdded}, USGS: ${res.usgsAdded})`
      );
      await refreshAll();
    } catch (err) {
      notify(err.message);
    } finally {
      setSyncingLive(false);
    }
  };

  const handleCoordinateSubmit = async (payload) => {
    try {
      await apiRequest('/api/coordinations', token, {
        method: 'POST',
        body: JSON.stringify(payload)
      });
      setCoordAgency(null);
      notify('Coordination request dispatched');
      await refreshAll();
    } catch (err) {
      notify(err.message);
    }
  };

  const handleChangeAvailability = async (availabilityStatus) => {
    try {
      await apiRequest('/api/agencies/me/availability', token, {
        method: 'PATCH',
        body: JSON.stringify({ availabilityStatus })
      });
      notify(`Availability updated to ${availabilityStatus}`);
      await refreshAll();
    } catch (err) {
      notify(err.message);
    }
  };

  const handleUpdateCoordStatus = async (id, status) => {
    try {
      await apiRequest(`/api/coordinations/${id}/status`, token, {
        method: 'PATCH',
        body: JSON.stringify({ status })
      });
      notify(`Mission marked ${status}`);
      await refreshAll();
    } catch (err) {
      notify(err.message);
    }
  };

  const handleVerifyAgency = async (id, verificationStatus) => {
    try {
      await apiRequest(`/api/agencies/${id}/verify`, token, {
        method: 'PATCH',
        body: JSON.stringify({ verificationStatus })
      });
      notify(`Agency ${verificationStatus}`);
      await refreshAll();
    } catch (err) {
      notify(err.message);
    }
  };

  const handleToggleUser = async (id) => {
    try {
      await apiRequest(`/api/admin/users/${id}/toggle-active`, token, {
        method: 'PATCH'
      });
      notify('User status updated');
      await refreshAll();
    } catch (err) {
      notify(err.message);
    }
  };

  return (
    <>
      <header className="topbar">
        <div className="brand">
          <div className="brand-badge">DR</div>
          <div>
            <div className="brand-kicker">DISASTER RESPONSE · REACT + ASP.NET CORE</div>
            <h1>Rescue Agency Coordination &amp; Location Tracking</h1>
          </div>
        </div>

        <div className="kpi-strip">
          <div className="kpi">
            <span className="kpi-val">{stats.verifiedAgencies}</span>
            <span className="kpi-lbl">Verified Agencies</span>
          </div>
          <div className="kpi">
            <span className="kpi-val accent">{stats.availableAgencies}</span>
            <span className="kpi-lbl">Available Now</span>
          </div>
          <div className="kpi">
            <span className="kpi-val warn">{stats.activeIncidents}</span>
            <span className="kpi-lbl">Active Incidents</span>
          </div>
          <div className="kpi">
            <span className="kpi-val">{stats.pendingVerifications}</span>
            <span className="kpi-lbl">Pending Verify</span>
          </div>
        </div>

        <div className="auth-bar">
          {!user ? (
            <button className="btn btn-primary" onClick={() => setAuthOpen(true)}>
              Sign In / Register
            </button>
          ) : (
            <>
              <span className="user-pill">
                {user.fullName} · <strong>{user.role}</strong>
              </span>
              <button className="btn btn-sm" onClick={handleLogout}>
                Sign Out
              </button>
            </>
          )}
        </div>
      </header>

      <nav className="tabs">
        <button
          className={`tab ${activeTab === 'map' ? 'active' : ''}`}
          onClick={() => setActiveTab('map')}
        >
          Map &amp; Agency Search
        </button>
        <button
          className={`tab ${activeTab === 'incidents' ? 'active' : ''}`}
          onClick={() => setActiveTab('incidents')}
        >
          Incidents &amp; Dispatch
        </button>
        <button
          className={`tab ${activeTab === 'agency' ? 'active' : ''}`}
          onClick={() => setActiveTab('agency')}
        >
          Agency Portal
        </button>
        <button
          className={`tab ${activeTab === 'admin' ? 'active' : ''}`}
          onClick={() => setActiveTab('admin')}
        >
          Admin Console
        </button>
      </nav>

      <main className="container">
        {activeTab === 'map' && (
          <MapSearchTab
            incidents={incidents}
            agencies={agencies}
            filters={filters}
            setFilters={setFilters}
            onSearch={searchAgencies}
            onSelectCoordAgency={setCoordAgency}
            onSyncLive={handleSyncLiveDisasters}
            syncingLive={syncingLive}
            user={user}
          />
        )}

        {activeTab === 'incidents' && (
          <IncidentsTab
            incidents={incidents}
            user={user}
            onCreateIncident={handleCreateIncident}
            onUpdateStatus={handleUpdateIncidentStatus}
            onSyncLive={handleSyncLiveDisasters}
            syncingLive={syncingLive}
            onFindNearby={(inc) => {
              setFilters((p) => ({
                ...p,
                incidentId: String(inc.id),
                lat: inc.latitude,
                lng: inc.longitude,
                disasterType: inc.disasterType
              }));
              setActiveTab('map');
            }}
          />
        )}

        {activeTab === 'agency' && (
          <AgencyPortalTab
            user={user}
            myAgency={myAgency}
            coordinations={myCoordinations}
            onChangeAvailability={handleChangeAvailability}
            onUpdateCoordStatus={handleUpdateCoordStatus}
          />
        )}

        {activeTab === 'admin' && (
          <AdminConsoleTab
            user={user}
            allAgencies={adminAgencies}
            users={adminUsers}
            onVerifyAgency={handleVerifyAgency}
            onToggleUser={handleToggleUser}
          />
        )}
      </main>

      <AuthModal
        open={authOpen}
        onClose={() => setAuthOpen(false)}
        onLogin={handleLogin}
        onRegisterAuthority={handleRegisterAuthority}
        onRegisterAgency={handleRegisterAgency}
      />

      <CoordinateModal
        agency={coordAgency}
        incidents={incidents}
        onClose={() => setCoordAgency(null)}
        onSubmit={handleCoordinateSubmit}
      />

      {toast && <div className="toast">{toast}</div>}
    </>
  );
}
