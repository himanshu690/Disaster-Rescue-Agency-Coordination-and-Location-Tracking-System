import { useState } from 'react';

export default function IncidentsTab({
  incidents,
  user,
  onCreateIncident,
  onUpdateStatus,
  onSyncLive,
  syncingLive,
  onFindNearby
}) {
  const [form, setForm] = useState({
    title: '',
    disasterType: 'Flood',
    severity: 'High',
    address: '',
    latitude: 28.6139,
    longitude: 77.2090,
    description: ''
  });

  const canManage =
    user && (user.role === 'AuthorizedAuthority' || user.role === 'Administrator');

  const handleSubmit = async (e) => {
    e.preventDefault();
    await onCreateIncident({
      ...form,
      latitude: Number(form.latitude),
      longitude: Number(form.longitude)
    });
    setForm((prev) => ({ ...prev, title: '', address: '', description: '' }));
  };

  return (
    <div className="split-layout">
      <div className="card">
        <h2>Report Disaster Incident</h2>
        <p className="muted">
          Authorized Authorities &amp; Administrators can report new incidents.
        </p>
        <form onSubmit={handleSubmit}>
          <label>Incident Title</label>
          <input
            type="text"
            required
            placeholder="e.g. Bridge Collapse on Sector 9"
            value={form.title}
            onChange={(e) => setForm((p) => ({ ...p, title: e.target.value }))}
          />

          <div className="grid-2">
            <div>
              <label>Disaster Type</label>
              <select
                value={form.disasterType}
                onChange={(e) => setForm((p) => ({ ...p, disasterType: e.target.value }))}
              >
                <option>Flood</option>
                <option>Earthquake</option>
                <option>Fire</option>
                <option>Cyclone</option>
                <option>Landslide</option>
                <option>Chemical Spill</option>
                <option>Building Collapse</option>
              </select>
            </div>
            <div>
              <label>Severity</label>
              <select
                value={form.severity}
                onChange={(e) => setForm((p) => ({ ...p, severity: e.target.value }))}
              >
                <option value="Critical">Critical</option>
                <option value="High">High</option>
                <option value="Medium">Medium</option>
                <option value="Low">Low</option>
              </select>
            </div>
          </div>

          <label>Address / Location Description</label>
          <input
            type="text"
            required
            placeholder="Street, District, Landmark"
            value={form.address}
            onChange={(e) => setForm((p) => ({ ...p, address: e.target.value }))}
          />

          <div className="grid-2">
            <div>
              <label>Latitude</label>
              <input
                type="number"
                step="0.0001"
                required
                value={form.latitude}
                onChange={(e) => setForm((p) => ({ ...p, latitude: e.target.value }))}
              />
            </div>
            <div>
              <label>Longitude</label>
              <input
                type="number"
                step="0.0001"
                required
                value={form.longitude}
                onChange={(e) => setForm((p) => ({ ...p, longitude: e.target.value }))}
              />
            </div>
          </div>

          <label>Situation Description</label>
          <textarea
            rows="3"
            required
            placeholder="Describe casualties, hazards, and required response..."
            value={form.description}
            onChange={(e) => setForm((p) => ({ ...p, description: e.target.value }))}
          />

          <button type="submit" className="btn btn-primary full" disabled={!canManage}>
            {canManage ? 'Report Incident' : 'Sign in as Authority/Admin to Report'}
          </button>
        </form>
      </div>

      <div>
        <div className="card-top" style={{ marginBottom: 12 }}>
          <h2 style={{ margin: 0 }}>Reported Incidents &amp; Active Coordinations</h2>
          <button
            className="btn btn-primary btn-sm"
            onClick={onSyncLive}
            disabled={syncingLive}
          >
            {syncingLive ? 'Syncing NASA & USGS...' : 'Sync Live Disasters (NASA + USGS)'}
          </button>
        </div>
        {incidents.length === 0 ? (
          <div className="card">
            <p className="muted">No incidents reported yet.</p>
          </div>
        ) : (
          incidents.map((inc) => (
            <div className="incident-card" key={inc.id}>
              <div className="card-top">
                <div>
                  <div className="card-title">{inc.title}</div>
                  <div className="meta-row">
                    {inc.disasterType} · {inc.address} · Reported by {inc.reportedByName}
                  </div>
                </div>
                <div>
                  <span className={`badge badge-${inc.severity}`}>{inc.severity}</span>{' '}
                  <span className={`badge badge-${inc.status}`}>{inc.status}</span>
                </div>
              </div>
              <p style={{ fontSize: 13, margin: '8px 0' }}>{inc.description}</p>
              <div className="actions-row">
                <button className="btn btn-sm" onClick={() => onFindNearby(inc)}>
                  Find Nearby Agencies
                </button>
                {canManage && inc.status !== 'Resolved' && (
                  <button
                    className="btn btn-sm"
                    onClick={() => onUpdateStatus(inc.id, 'Resolved')}
                  >
                    Mark Resolved
                  </button>
                )}
              </div>
              {inc.coordinations?.length > 0 && (
                <div
                  style={{
                    marginTop: 10,
                    borderTop: '1px solid var(--border)',
                    paddingTop: 8
                  }}
                >
                  <div className="meta-row">
                    <strong>Coordinated Agencies:</strong>
                  </div>
                  {inc.coordinations.map((c) => (
                    <div
                      className="meta-row"
                      key={c.id}
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        marginTop: 4
                      }}
                    >
                      <span>
                        • {c.agencyName} ({c.distanceKm} km) —{' '}
                        <em>{c.notes || 'Dispatched'}</em>
                      </span>
                      <span className={`badge badge-${c.status}`}>{c.status}</span>
                    </div>
                  ))}
                </div>
              )}
            </div>
          ))
        )}
      </div>
    </div>
  );
}
