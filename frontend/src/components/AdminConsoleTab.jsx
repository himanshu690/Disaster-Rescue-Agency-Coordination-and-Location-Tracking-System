export default function AdminConsoleTab({
  user,
  allAgencies,
  users,
  onVerifyAgency,
  onToggleUser
}) {
  if (!user || user.role !== 'Administrator') {
    return (
      <div className="card">
        <h2>Administrator Console</h2>
        <p className="muted">
          Sign in as an Administrator to verify agencies and manage system users.
        </p>
      </div>
    );
  }

  return (
    <div className="card">
      <h2>Agency Verification &amp; Directory</h2>
      <table>
        <thead>
          <tr>
            <th>Organization</th>
            <th>Reg #</th>
            <th>Contact</th>
            <th>Status</th>
            <th>Availability</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          {allAgencies.map((ag) => (
            <tr key={ag.id}>
              <td>
                <strong>{ag.organizationName}</strong>
                <br />
                <span className="muted">{ag.services.join(', ')}</span>
              </td>
              <td>{ag.registrationNumber}</td>
              <td>
                {ag.contactPerson}
                <br />
                <span className="muted">{ag.phone}</span>
              </td>
              <td>
                <span className={`badge badge-${ag.verificationStatus}`}>
                  {ag.verificationStatus}
                </span>
              </td>
              <td>
                <span className={`badge badge-${ag.availabilityStatus}`}>
                  {ag.availabilityStatus}
                </span>
              </td>
              <td>
                <div className="actions-row" style={{ margin: 0 }}>
                  {ag.verificationStatus !== 'Verified' && (
                    <button
                      className="btn btn-primary btn-sm"
                      onClick={() => onVerifyAgency(ag.id, 'Verified')}
                    >
                      Verify
                    </button>
                  )}
                  {ag.verificationStatus !== 'Rejected' && (
                    <button
                      className="btn btn-danger btn-sm"
                      onClick={() => onVerifyAgency(ag.id, 'Rejected')}
                    >
                      Reject
                    </button>
                  )}
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <h2 style={{ marginTop: 24 }}>System Users</h2>
      <table>
        <thead>
          <tr>
            <th>Name</th>
            <th>Email</th>
            <th>Role</th>
            <th>Status</th>
            <th>Action</th>
          </tr>
        </thead>
        <tbody>
          {users.map((u) => (
            <tr key={u.id}>
              <td>{u.fullName}</td>
              <td>{u.email}</td>
              <td>{u.role}</td>
              <td>
                <span className={`badge ${u.isActive ? 'badge-Available' : 'badge-Rejected'}`}>
                  {u.isActive ? 'Active' : 'Disabled'}
                </span>
              </td>
              <td>
                <button className="btn btn-sm" onClick={() => onToggleUser(u.id)}>
                  {u.isActive ? 'Disable' : 'Enable'}
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
