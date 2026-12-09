import { useEffect, useRef } from 'react';
import L from 'leaflet';

export default function MapSearchTab({
  incidents,
  agencies,
  filters,
  setFilters,
  onSearch,
  onSelectCoordAgency,
  onSyncLive,
  syncingLive,
  user
}) {
  const mapContainerRef = useRef(null);
  const mapRef = useRef(null);
  const markersLayerRef = useRef(null);
  const circleRef = useRef(null);

  useEffect(() => {
    if (!mapContainerRef.current || mapRef.current) return;

    const map = L.map(mapContainerRef.current).setView([28.6139, 77.2090], 11);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap contributors'
    }).addTo(map);

    markersLayerRef.current = L.layerGroup().addTo(map);
    map.on('click', (e) => {
      const lat = Number(e.latlng.lat.toFixed(4));
      const lng = Number(e.latlng.lng.toFixed(4));
      setFilters((prev) => ({
        ...prev,
        incidentId: '',
        lat,
        lng
      }));
    });

    mapRef.current = map;
    return () => {
      map.remove();
      mapRef.current = null;
    };
  }, [setFilters]);

  useEffect(() => {
    const map = mapRef.current;
    const layer = markersLayerRef.current;
    if (!map || !layer) return;

    layer.clearLayers();
    if (circleRef.current) {
      map.removeLayer(circleRef.current);
      circleRef.current = null;
    }

    const lat = Number(filters.lat);
    const lng = Number(filters.lng);
    const radiusKm = Number(filters.maxDistanceKm);

    if (!Number.isNaN(lat) && !Number.isNaN(lng) && !Number.isNaN(radiusKm)) {
      circleRef.current = L.circle([lat, lng], {
        radius: radiusKm * 1000,
        color: '#6ee7b7',
        fillColor: '#10b981',
        fillOpacity: 0.08,
        weight: 1.5
      }).addTo(map);
    }

    incidents
      .filter((i) => i.status !== 'Resolved')
      .forEach((inc) => {
        L.circleMarker([inc.latitude, inc.longitude], {
          radius: 10,
          color: '#ffffff',
          weight: 2,
          fillColor: '#ef4444',
          fillOpacity: 0.9
        })
          .bindPopup(
            `<strong>${inc.title}</strong><br/>Type: ${inc.disasterType} · Severity: ${inc.severity}<br/>Status: ${inc.status}<br/>${inc.address}`
          )
          .addTo(layer);
      });

    agencies.forEach((ag) => {
      const color =
        ag.availabilityStatus === 'Available'
          ? '#10b981'
          : ag.availabilityStatus === 'BusyOnMission'
            ? '#f59e0b'
            : '#6b7280';

      L.circleMarker([ag.latitude, ag.longitude], {
        radius: 8,
        color: '#052e16',
        weight: 2,
        fillColor: color,
        fillOpacity: 0.95
      })
        .bindPopup(
          `<strong>${ag.organizationName}</strong><br/>Status: ${ag.availabilityStatus}<br/>Services: ${ag.services.join(', ')}<br/>Contact: ${ag.contactPerson} (${ag.phone})${
            ag.distanceKm != null ? `<br/>Distance: <b>${ag.distanceKm} km</b>` : ''
          }`
        )
        .addTo(layer);
    });
  }, [incidents, agencies, filters.lat, filters.lng, filters.maxDistanceKm]);

  const canCoordinate =
    user && (user.role === 'AuthorizedAuthority' || user.role === 'Administrator');

  const handleIncidentPick = (incidentId) => {
    const inc = incidents.find((i) => String(i.id) === String(incidentId));
    if (inc) {
      setFilters((prev) => ({
        ...prev,
        incidentId: String(inc.id),
        lat: inc.latitude,
        lng: inc.longitude,
        disasterType: inc.disasterType
      }));
      mapRef.current?.setView([inc.latitude, inc.longitude], 12);
    } else {
      setFilters((prev) => ({ ...prev, incidentId: '' }));
    }
  };

  return (
    <div className="map-layout">
      <div className="sidebar-panel">
        <div className="card">
          <h2>Search Nearby Verified Agencies</h2>
          <p className="muted">
            Select an incident or click anywhere on the map to set the search origin.
          </p>

          <label>Target Incident (Optional)</label>
          <select
            value={filters.incidentId}
            onChange={(e) => handleIncidentPick(e.target.value)}
          >
            <option value="">-- Custom / Map Click Location --</option>
            {incidents.map((inc) => (
              <option key={inc.id} value={inc.id}>
                [{inc.severity}] {inc.title} ({inc.disasterType})
              </option>
            ))}
          </select>

          <div className="grid-2">
            <div>
              <label>Latitude</label>
              <input
                type="number"
                step="0.0001"
                value={filters.lat}
                onChange={(e) => setFilters((p) => ({ ...p, lat: e.target.value }))}
              />
            </div>
            <div>
              <label>Longitude</label>
              <input
                type="number"
                step="0.0001"
                value={filters.lng}
                onChange={(e) => setFilters((p) => ({ ...p, lng: e.target.value }))}
              />
            </div>
          </div>

          <label>
            Max Distance: <strong>{filters.maxDistanceKm} km</strong>
          </label>
          <input
            type="range"
            min="1"
            max="100"
            value={filters.maxDistanceKm}
            onChange={(e) => setFilters((p) => ({ ...p, maxDistanceKm: e.target.value }))}
          />

          <div className="grid-2">
            <div>
              <label>Service</label>
              <input
                type="text"
                placeholder="e.g. Medical, Flood"
                value={filters.service}
                onChange={(e) => setFilters((p) => ({ ...p, service: e.target.value }))}
              />
            </div>
            <div>
              <label>Disaster Type</label>
              <input
                type="text"
                placeholder="e.g. Earthquake"
                value={filters.disasterType}
                onChange={(e) => setFilters((p) => ({ ...p, disasterType: e.target.value }))}
              />
            </div>
          </div>

          <label>Availability</label>
          <select
            value={filters.availability}
            onChange={(e) => setFilters((p) => ({ ...p, availability: e.target.value }))}
          >
            <option value="">All Statuses</option>
            <option value="Available">Available</option>
            <option value="BusyOnMission">Busy / On Mission</option>
            <option value="TemporarilyUnavailable">Temporarily Unavailable</option>
          </select>

          <button className="btn btn-primary full" onClick={onSearch}>
            Search Agencies
          </button>
          <div className="actions-row" style={{ marginTop: 10 }}>
            <button
              className="btn btn-sm"
              style={{ flex: 1 }}
              onClick={onSyncLive}
              disabled={syncingLive}
            >
              {syncingLive ? 'Syncing NASA & USGS...' : 'Sync Live (NASA + USGS)'}
            </button>
            <button
              className="btn btn-sm"
              onClick={() => mapRef.current?.setView([20, 0], 2)}
            >
              World View
            </button>
            <button
              className="btn btn-sm"
              onClick={() => mapRef.current?.setView([28.6139, 77.2090], 11)}
            >
              Local View
            </button>
          </div>
        </div>

        <div className="results-list">
          {agencies.length === 0 ? (
            <div className="card">
              <p className="muted">No verified agencies match your current filters and radius.</p>
            </div>
          ) : (
            agencies.map((ag) => (
              <div className="agency-card" key={ag.id}>
                <div className="card-top">
                  <div>
                    <div className="card-title">{ag.organizationName}</div>
                    <div className="meta-row">{ag.address}</div>
                  </div>
                  <span className={`badge badge-${ag.availabilityStatus}`}>
                    {ag.availabilityStatus}
                  </span>
                </div>
                <div className="tags">
                  {ag.services.map((s) => (
                    <span className="tag" key={s}>
                      {s}
                    </span>
                  ))}
                </div>
                <div className="meta-row">
                  <strong>Resources:</strong> {ag.resourcesSummary} (Team: {ag.teamSize})
                </div>
                <div className="meta-row">
                  <strong>Contact:</strong> {ag.contactPerson} · {ag.phone}
                </div>
                <div className="actions-row">
                  {ag.distanceKm != null && (
                    <span className="badge badge-Verified">{ag.distanceKm} km away</span>
                  )}
                  <button
                    className="btn btn-sm"
                    onClick={() => mapRef.current?.setView([ag.latitude, ag.longitude], 14)}
                  >
                    Locate
                  </button>
                  {canCoordinate && (
                    <button
                      className="btn btn-primary btn-sm"
                      onClick={() => onSelectCoordAgency(ag)}
                    >
                      Coordinate
                    </button>
                  )}
                </div>
              </div>
            ))
          )}
        </div>
      </div>

      <div className="map-panel">
        <div ref={mapContainerRef} className="leaflet-container-box" />
        <div className="map-legend">
          <span>
            <i className="dot dot-incident" /> Disaster Incident
          </span>
          <span>
            <i className="dot dot-avail" /> Available Agency
          </span>
          <span>
            <i className="dot dot-busy" /> Busy / On Mission
          </span>
          <span>
            <i className="dot dot-unavail" /> Unavailable
          </span>
        </div>
      </div>
    </div>
  );
}
