export default function AgencyPortalTab({
  user,
  myAgency,
  coordinations,
  onChangeAvailability,
  onUpdateCoordStatus
}) {
  if (!user || user.role !== 'RescueAgency') {
    return (
      <div className="card">
        <h2>Rescue Agency Portal</h2>
        <p className="muted">
          Sign in as a Rescue Agency account to update live availability, profile, and mission
          statuses.
        </p>
      </div>
    );
  }

  if (!myAgency) {
    return (
      <div className="card">
        <h2>Rescue Agency Portal</h2>
        <p className="muted">Loading agency profile...</p>
      </div>
    );
  }

  return (
    <div className="card">
      <div className="card-top">
        <div>
          <h2>{myAgency.organizationName}</h2>
          <div className="meta-row">
            Reg #: {myAgency.registrationNumber} · Verification:{' '}
            <span className={`badge badge-${myAgency.verificationStatus}`}>
              {myAgency.verificationStatus}
            </span>
          </div>
          <div className="meta-row">
            Services: {myAgency.services.join(', ')} · Resources: {myAgency.resourcesSummary}
          </div>
        </div>
        <div>
          <label style={{ margin: '0 0 4px' }}>Live Availability</label>
          <select
            value={myAgency.availabilityStatus}
            onChange={(e) => onChangeAvailability(e.target.value)}
          >
            <option value="Available">Available</option>
            <option value="BusyOnMission">Busy / On Mission</option>
            <option value="TemporarilyUnavailable">Temporarily Unavailable</option>
          </select>
        </div>
      </div>

      <h3 style={{ marginTop: 18, fontSize: 15 }}>Assigned Incident Coordinations</h3>
      {coordinations.length === 0 ? (
        <p className="muted">No coordination requests assigned yet.</p>
      ) : (
        coordinations.map((c) => (
          <div className="agency-card" style={{ marginTop: 10 }} key={c.id}>
            <div className="card-top">
              <div>
                <strong>{c.incidentTitle}</strong>
                <div className="meta-row">
                  Distance: {c.distanceKm} km · Requested by: {c.coordinatedByName}
                </div>
                <div className="meta-row">Notes: {c.notes || 'None'}</div>
              </div>
              <span className={`badge badge-${c.status}`}>{c.status}</span>
            </div>
            <div className="actions-row">
              <button
                className="btn btn-sm"
                onClick={() => onUpdateCoordStatus(c.id, 'Dispatched')}
              >
                Mark Dispatched
              </button>
              <button
                className="btn btn-sm"
                onClick={() => onUpdateCoordStatus(c.id, 'OnSite')}
              >
                Mark On Site
              </button>
              <button
                className="btn btn-primary btn-sm"
                onClick={() => onUpdateCoordStatus(c.id, 'Completed')}
              >
                Mark Completed
              </button>
            </div>
          </div>
        ))
      )}
    </div>
  );
}
