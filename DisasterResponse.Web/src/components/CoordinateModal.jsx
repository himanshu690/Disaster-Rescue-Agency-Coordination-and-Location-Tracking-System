import { useEffect, useState } from 'react';

export default function CoordinateModal({ agency, incidents, onClose, onSubmit }) {
  const activeIncidents = incidents.filter((i) => i.status !== 'Resolved');
  const [incidentId, setIncidentId] = useState('');
  const [notes, setNotes] = useState('');

  useEffect(() => {
    if (activeIncidents.length > 0 && !incidentId) {
      setIncidentId(String(activeIncidents[0].id));
    }
  }, [activeIncidents, incidentId]);

  if (!agency) return null;

  return (
    <div className="modal-backdrop">
      <div className="modal">
        <div className="modal-header">
          <h2>Coordinate Rescue Agency</h2>
          <button className="btn-icon" onClick={onClose}>
            &times;
          </button>
        </div>
        <form
          onSubmit={async (e) => {
            e.preventDefault();
            await onSubmit({
              incidentId: Number(incidentId),
              agencyId: agency.id,
              notes
            });
            setNotes('');
          }}
        >
          <p className="muted">Dispatching: {agency.organizationName}</p>
          <label>Select Disaster Incident</label>
          <select
            required
            value={incidentId}
            onChange={(e) => setIncidentId(e.target.value)}
          >
            {activeIncidents.map((inc) => (
              <option key={inc.id} value={inc.id}>
                [{inc.severity}] {inc.title} ({inc.disasterType})
              </option>
            ))}
          </select>
          <label>Dispatch Notes / Instructions</label>
          <textarea
            rows="3"
            placeholder="e.g. Deploy 2 rescue boats to eastern embankment"
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
          />
          <button type="submit" className="btn btn-primary full">
            Send Coordination Request
          </button>
        </form>
      </div>
    </div>
  );
}
