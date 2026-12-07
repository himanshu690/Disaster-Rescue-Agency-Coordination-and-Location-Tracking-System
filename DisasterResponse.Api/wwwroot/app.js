const state = {
  token: localStorage.getItem('dr_token') || null,
  user: JSON.parse(localStorage.getItem('dr_user') || 'null'),
  incidents: [],
  agencies: [],
  map: null,
  markersLayer: null,
  radiusCircle: null
};

const api = async (url, options = {}) => {
  const headers = { 'Content-Type': 'application/json', ...(options.headers || {}) };
  if (state.token) headers['Authorization'] = `Bearer ${state.token}`;
  const res = await fetch(url, { ...options, headers });
  const text = await res.text();
  const data = text ? JSON.parse(text) : null;
  if (!res.ok) throw new Error(data?.message || `Request failed (${res.status})`);
  return data;
};

const showToast = (msg) => {
  const el = document.getElementById('toast');
  el.textContent = msg;
  el.hidden = false;
  setTimeout(() => { el.hidden = true; }, 3200);
};

// --- MAP INITIALIZATION ---
function initMap() {
  state.map = L.map('map').setView([28.6139, 77.2090], 11);
  L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
    attribution: '&copy; OpenStreetMap contributors'
  }).addTo(state.map);
  state.markersLayer = L.layerGroup().addTo(state.map);

  state.map.on('click', (e) => {
    const lat = e.latlng.lat.toFixed(4);
    const lng = e.latlng.lng.toFixed(4);
    document.getElementById('searchLat').value = lat;
    document.getElementById('searchLng').value = lng;
    document.getElementById('incLat').value = lat;
    document.getElementById('incLng').value = lng;
    document.getElementById('searchIncidentSelect').value = '';
    searchAgencies();
  });
}

function renderMapMarkers() {
  state.markersLayer.clearLayers();
  if (state.radiusCircle) {
    state.map.removeLayer(state.radiusCircle);
    state.radiusCircle = null;
  }

  const lat = parseFloat(document.getElementById('searchLat').value);
  const lng = parseFloat(document.getElementById('searchLng').value);
  const radiusKm = parseFloat(document.getElementById('searchRadius').value);

  if (!isNaN(lat) && !isNaN(lng) && !isNaN(radiusKm)) {
    state.radiusCircle = L.circle([lat, lng], {
      radius: radiusKm * 1000,
      color: '#6ee7b7',
      fillColor: '#10b981',
      fillOpacity: 0.08,
      weight: 1.5
    }).addTo(state.map);
  }

  state.incidents.filter(i => i.status !== 'Resolved').forEach(inc => {
    const marker = L.circleMarker([inc.latitude, inc.longitude], {
      radius: 10,
      color: '#ffffff',
      weight: 2,
      fillColor: '#ef4444',
      fillOpacity: 0.9
    }).addTo(state.markersLayer);

    marker.bindPopup(`
      <strong>${inc.title}</strong><br/>
      Type: ${inc.disasterType} · Severity: ${inc.severity}<br/>
      Status: ${inc.status}<br/>
      ${inc.address}
    `);
  });

  state.agencies.forEach(ag => {
    const color = ag.availabilityStatus === 'Available' ? '#10b981'
      : ag.availabilityStatus === 'BusyOnMission' ? '#f59e0b' : '#6b7280';

    const marker = L.circleMarker([ag.latitude, ag.longitude], {
      radius: 8,
      color: '#052e16',
      weight: 2,
      fillColor: color,
      fillOpacity: 0.95
    }).addTo(state.markersLayer);

    marker.bindPopup(`
      <strong>${ag.organizationName}</strong><br/>
      Status: ${ag.availabilityStatus}<br/>
      Services: ${ag.services.join(', ')}<br/>
      Contact: ${ag.contactPerson} (${ag.phone})
      ${ag.distanceKm != null ? `<br/>Distance: <b>${ag.distanceKm} km</b>` : ''}
    `);
  });
}

// --- DATA LOADERS ---
async function loadStats() {
  const stats = await api('/api/admin/stats');
  document.getElementById('kpiVerified').textContent = stats.verifiedAgencies;
  document.getElementById('kpiAvailable').textContent = stats.availableAgencies;
  document.getElementById('kpiIncidents').textContent = stats.activeIncidents;
  document.getElementById('kpiPending').textContent = stats.pendingVerifications;
}

async function loadIncidents() {
  state.incidents = await api('/api/incidents');
  const select = document.getElementById('searchIncidentSelect');
  const coordSelect = document.getElementById('coordIncidentId');
  const currentVal = select.value;

  select.innerHTML = '<option value="">-- Custom / Map Click Location --</option>';
  coordSelect.innerHTML = '';

  state.incidents.forEach(inc => {
    const opt = document.createElement('option');
    opt.value = inc.id;
    opt.textContent = `[${inc.severity}] ${inc.title} (${inc.disasterType})`;
    select.appendChild(opt);

    if (inc.status !== 'Resolved') {
      const opt2 = opt.cloneNode(true);
      coordSelect.appendChild(opt2);
    }
  });
  select.value = currentVal;

  renderIncidentsList();
  renderMapMarkers();
}

async function searchAgencies() {
  const lat = document.getElementById('searchLat').value;
  const lng = document.getElementById('searchLng').value;
  const maxDistanceKm = document.getElementById('searchRadius').value;
  const service = document.getElementById('filterService').value;
  const disasterType = document.getElementById('filterDisaster').value;
  const availability = document.getElementById('filterAvailability').value;

  const params = new URLSearchParams();
  if (lat && lng) { params.set('lat', lat); params.set('lng', lng); }
  if (maxDistanceKm) params.set('maxDistanceKm', maxDistanceKm);
  if (service) params.set('service', service);
  if (disasterType) params.set('disasterType', disasterType);
  if (availability) params.set('availability', availability);

  state.agencies = await api(`/api/agencies/search?${params.toString()}`);
  renderAgencyResults();
  renderMapMarkers();
}

function renderAgencyResults() {
  const container = document.getElementById('agencyResults');
  if (!state.agencies.length) {
    container.innerHTML = '<div class="card"><p class="muted">No verified agencies match your current filters and radius.</p></div>';
    return;
  }

  const canCoordinate = state.user && (state.user.role === 'AuthorizedAuthority' || state.user.role === 'Administrator');

  container.innerHTML = state.agencies.map(ag => `
    <div class="agency-card">
      <div class="card-top">
        <div>
          <div class="card-title">${ag.organizationName}</div>
          <div class="meta-row">${ag.address}</div>
        </div>
        <span class="badge badge-${ag.availabilityStatus}">${ag.availabilityStatus}</span>
      </div>
      <div class="tags">
        ${ag.services.map(s => `<span class="tag">${s}</span>`).join('')}
      </div>
      <div class="meta-row"><strong>Resources:</strong> ${ag.resourcesSummary} (Team: ${ag.teamSize})</div>
      <div class="meta-row"><strong>Contact:</strong> ${ag.contactPerson} · ${ag.phone}</div>
      <div class="actions-row">
        ${ag.distanceKm != null ? `<span class="badge badge-Verified">${ag.distanceKm} km away</span>` : ''}
        <button class="btn btn-sm" onclick="focusMap(${ag.latitude}, ${ag.longitude})">Locate</button>
        ${canCoordinate ? `<button class="btn btn-primary btn-sm" onclick="openCoordModal(${ag.id}, '${ag.organizationName.replace(/'/g, "\\'")}')">Coordinate</button>` : ''}
      </div>
    </div>
  `).join('');
}

window.focusMap = (lat, lng) => {
  state.map.setView([lat, lng], 14);
};

function renderIncidentsList() {
  const container = document.getElementById('incidentsList');
  const canManage = state.user && (state.user.role === 'AuthorizedAuthority' || state.user.role === 'Administrator');

  if (!state.incidents.length) {
    container.innerHTML = '<div class="card"><p class="muted">No incidents reported yet.</p></div>';
    return;
  }

  container.innerHTML = state.incidents.map(inc => `
    <div class="incident-card">
      <div class="card-top">
        <div>
          <div class="card-title">${inc.title}</div>
          <div class="meta-row">${inc.disasterType} · ${inc.address} · Reported by ${inc.reportedByName}</div>
        </div>
        <div>
          <span class="badge badge-${inc.severity}">${inc.severity}</span>
          <span class="badge badge-${inc.status}">${inc.status}</span>
        </div>
      </div>
      <p style="font-size:13px; margin:8px 0;">${inc.description}</p>
      <div class="actions-row">
        <button class="btn btn-sm" onclick="selectIncidentForSearch(${inc.id})">Find Nearby Agencies</button>
        ${canManage && inc.status !== 'Resolved' ? `<button class="btn btn-sm" onclick="updateIncidentStatus(${inc.id}, 'Resolved')">Mark Resolved</button>` : ''}
      </div>
      ${inc.coordinations?.length ? `
        <div style="margin-top:10px; border-top:1px solid var(--border); padding-top:8px;">
          <div class="meta-row"><strong>Coordinated Agencies:</strong></div>
          ${inc.coordinations.map(c => `
            <div class="meta-row" style="display:flex; justify-content:space-between; align-items:center; margin-top:4px;">
              <span>• ${c.agencyName} (${c.distanceKm} km) — <em>${c.notes || 'Dispatched'}</em></span>
              <span class="badge badge-${c.status}">${c.status}</span>
            </div>
          `).join('')}
        </div>
      ` : ''}
    </div>
  `).join('');
}

window.selectIncidentForSearch = (incidentId) => {
  document.querySelector('[data-tab="mapTab"]').click();
  const select = document.getElementById('searchIncidentSelect');
  select.value = incidentId;
  select.dispatchEvent(new Event('change'));
};

window.updateIncidentStatus = async (id, status) => {
  try {
    await api(`/api/incidents/${id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ status })
    });
    showToast(`Incident updated to ${status}`);
    await refreshAll();
  } catch (err) { showToast(err.message); }
};

// --- AGENCY PORTAL ---
async function loadAgencyPortal() {
  const el = document.getElementById('agencyPortalContent');
  if (!state.user || state.user.role !== 'RescueAgency') {
    el.innerHTML = '<h2>Rescue Agency Portal</h2><p class="muted">Sign in as a Rescue Agency account to update availability, profile, and mission statuses.</p>';
    return;
  }

  try {
    const me = await api('/api/agencies/me');
    const coords = await api(`/api/coordinations?agencyId=${me.id}`);

    el.innerHTML = `
      <div class="card-top">
        <div>
          <h2>${me.organizationName}</h2>
          <div class="meta-row">Reg #: ${me.registrationNumber} · Verification: <span class="badge badge-${me.verificationStatus}">${me.verificationStatus}</span></div>
        </div>
        <div>
          <label style="margin:0 0 4px;">Live Availability</label>
          <select id="myAvailabilitySelect" onchange="changeMyAvailability(this.value)">
            <option value="Available" ${me.availabilityStatus === 'Available' ? 'selected' : ''}>Available</option>
            <option value="BusyOnMission" ${me.availabilityStatus === 'BusyOnMission' ? 'selected' : ''}>Busy / On Mission</option>
            <option value="TemporarilyUnavailable" ${me.availabilityStatus === 'TemporarilyUnavailable' ? 'selected' : ''}>Temporarily Unavailable</option>
          </select>
        </div>
      </div>

      <h3 style="margin-top:18px; font-size:15px;">Assigned Incident Coordinations</h3>
      ${coords.length ? coords.map(c => `
        <div class="agency-card" style="margin-top:10px;">
          <div class="card-top">
            <div>
              <strong>${c.incidentTitle}</strong>
              <div class="meta-row">Distance: ${c.distanceKm} km · Requested by: ${c.coordinatedByName}</div>
              <div class="meta-row">Notes: ${c.notes || 'None'}</div>
            </div>
            <span class="badge badge-${c.status}">${c.status}</span>
          </div>
          <div class="actions-row">
            <button class="btn btn-sm" onclick="updateCoordStatus(${c.id}, 'Dispatched')">Mark Dispatched</button>
            <button class="btn btn-sm" onclick="updateCoordStatus(${c.id}, 'OnSite')">Mark On Site</button>
            <button class="btn btn-primary btn-sm" onclick="updateCoordStatus(${c.id}, 'Completed')">Mark Completed</button>
          </div>
        </div>
      `).join('') : '<p class="muted">No coordination requests assigned yet.</p>'}
    `;
  } catch (err) {
    el.innerHTML = `<p class="muted">${err.message}</p>`;
  }
}

window.changeMyAvailability = async (availabilityStatus) => {
  try {
    await api('/api/agencies/me/availability', {
      method: 'PATCH',
      body: JSON.stringify({ availabilityStatus })
    });
    showToast(`Availability updated to ${availabilityStatus}`);
    await refreshAll();
  } catch (err) { showToast(err.message); }
};

window.updateCoordStatus = async (id, status) => {
  try {
    await api(`/api/coordinations/${id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ status })
    });
    showToast(`Mission marked ${status}`);
    await refreshAll();
  } catch (err) { showToast(err.message); }
};

// --- ADMIN CONSOLE ---
async function loadAdminConsole() {
  const el = document.getElementById('adminConsoleContent');
  if (!state.user || state.user.role !== 'Administrator') {
    el.innerHTML = '<h2>Administrator Console</h2><p class="muted">Sign in as an Administrator to verify agencies and manage system users.</p>';
    return;
  }

  try {
    const [allAgencies, users] = await Promise.all([
      api('/api/agencies/search?includeUnverified=true'),
      api('/api/admin/users')
    ]);

    el.innerHTML = `
      <h2>Agency Verification &amp; Directory</h2>
      <table>
        <thead>
          <tr><th>Organization</th><th>Reg #</th><th>Contact</th><th>Status</th><th>Availability</th><th>Actions</th></tr>
        </thead>
        <tbody>
          ${allAgencies.map(ag => `
            <tr>
              <td><strong>${ag.organizationName}</strong><br/><span class="muted">${ag.services.join(', ')}</span></td>
              <td>${ag.registrationNumber}</td>
              <td>${ag.contactPerson}<br/><span class="muted">${ag.phone}</span></td>
              <td><span class="badge badge-${ag.verificationStatus}">${ag.verificationStatus}</span></td>
              <td><span class="badge badge-${ag.availabilityStatus}">${ag.availabilityStatus}</span></td>
              <td>
                <div class="actions-row" style="margin:0;">
                  ${ag.verificationStatus !== 'Verified' ? `<button class="btn btn-primary btn-sm" onclick="verifyAgency(${ag.id}, 'Verified')">Verify</button>` : ''}
                  ${ag.verificationStatus !== 'Rejected' ? `<button class="btn btn-danger btn-sm" onclick="verifyAgency(${ag.id}, 'Rejected')">Reject</button>` : ''}
                </div>
              </td>
            </tr>
          `).join('')}
        </tbody>
      </table>

      <h2 style="margin-top:24px;">System Users</h2>
      <table>
        <thead><tr><th>Name</th><th>Email</th><th>Role</th><th>Status</th><th>Action</th></tr></thead>
        <tbody>
          ${users.map(u => `
            <tr>
              <td>${u.fullName}</td>
              <td>${u.email}</td>
              <td>${u.role}</td>
              <td><span class="badge ${u.isActive ? 'badge-Available' : 'badge-Rejected'}">${u.isActive ? 'Active' : 'Disabled'}</span></td>
              <td><button class="btn btn-sm" onclick="toggleUser(${u.id})">${u.isActive ? 'Disable' : 'Enable'}</button></td>
            </tr>
          `).join('')}
        </tbody>
      </table>
    `;
  } catch (err) {
    el.innerHTML = `<p class="muted">${err.message}</p>`;
  }
}

window.verifyAgency = async (id, verificationStatus) => {
  try {
    await api(`/api/agencies/${id}/verify`, {
      method: 'PATCH',
      body: JSON.stringify({ verificationStatus })
    });
    showToast(`Agency ${verificationStatus}`);
    await refreshAll();
  } catch (err) { showToast(err.message); }
};

window.toggleUser = async (id) => {
  try {
    await api(`/api/admin/users/${id}/toggle-active`, { method: 'PATCH' });
    showToast('User status updated');
    await loadAdminConsole();
  } catch (err) { showToast(err.message); }
};

// --- AUTH & MODALS ---
function renderAuthBar() {
  const bar = document.getElementById('authBar');
  if (!state.user) {
    bar.innerHTML = '<button class="btn btn-primary" id="openAuthBtn">Sign In / Register</button>';
    document.getElementById('openAuthBtn').onclick = () => {
      document.getElementById('authModal').hidden = false;
    };
  } else {
    bar.innerHTML = `
      <span class="user-pill">${state.user.fullName} · <strong>${state.user.role}</strong></span>
      <button class="btn btn-sm" id="logoutBtn">Sign Out</button>
    `;
    document.getElementById('logoutBtn').onclick = () => {
      state.token = null;
      state.user = null;
      localStorage.removeItem('dr_token');
      localStorage.removeItem('dr_user');
      renderAuthBar();
      refreshAll();
    };
  }
}

function saveAuth(auth) {
  state.token = auth.token;
  state.user = { userId: auth.userId, fullName: auth.fullName, email: auth.email, role: auth.role, agencyId: auth.agencyId };
  localStorage.setItem('dr_token', state.token);
  localStorage.setItem('dr_user', JSON.stringify(state.user));
  document.getElementById('authModal').hidden = true;
  renderAuthBar();
  refreshAll();
  showToast(`Signed in as ${auth.fullName}`);
}

window.openCoordModal = (agencyId, agencyName) => {
  document.getElementById('coordAgencyId').value = agencyId;
  document.getElementById('coordAgencyLabel').textContent = `Dispatching: ${agencyName}`;
  document.getElementById('coordModal').hidden = false;
};

async function refreshAll() {
  await Promise.all([loadStats(), loadIncidents(), searchAgencies()]);
  await loadAgencyPortal();
  await loadAdminConsole();
}

// --- EVENT WIRING ---
document.addEventListener('DOMContentLoaded', () => {
  initMap();
  renderAuthBar();
  refreshAll();

  document.querySelectorAll('#mainTabs .tab').forEach(btn => {
    btn.onclick = () => {
      document.querySelectorAll('#mainTabs .tab').forEach(b => b.classList.remove('active'));
      document.querySelectorAll('.tab-panel').forEach(p => p.classList.remove('active'));
      btn.classList.add('active');
      document.getElementById(btn.dataset.tab).classList.add('active');
      if (btn.dataset.tab === 'mapTab') setTimeout(() => state.map.invalidateSize(), 100);
    };
  });

  document.getElementById('searchRadius').oninput = (e) => {
    document.getElementById('radiusLabel').textContent = `${e.target.value} km`;
  };

  document.getElementById('searchIncidentSelect').onchange = (e) => {
    const inc = state.incidents.find(i => i.id == e.target.value);
    if (inc) {
      document.getElementById('searchLat').value = inc.latitude;
      document.getElementById('searchLng').value = inc.longitude;
      document.getElementById('filterDisaster').value = inc.disasterType;
      state.map.setView([inc.latitude, inc.longitude], 12);
      searchAgencies();
    }
  };

  document.getElementById('runSearchBtn').onclick = searchAgencies;
  document.getElementById('closeAuthBtn').onclick = () => { document.getElementById('authModal').hidden = true; };
  document.getElementById('closeCoordBtn').onclick = () => { document.getElementById('coordModal').hidden = true; };

  document.querySelectorAll('[data-authmode]').forEach(btn => {
    btn.onclick = () => {
      document.querySelectorAll('[data-authmode]').forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      const mode = btn.dataset.authmode;
      document.getElementById('loginForm').hidden = mode !== 'login';
      document.getElementById('regAuthorityForm').hidden = mode !== 'regAuthority';
      document.getElementById('regAgencyForm').hidden = mode !== 'regAgency';
      document.getElementById('authMessage').textContent = '';
    };
  });

  document.querySelectorAll('[data-demo]').forEach(btn => {
    btn.onclick = async () => {
      const [email, password] = btn.dataset.demo.split('|');
      try {
        const res = await api('/api/auth/login', { method: 'POST', body: JSON.stringify({ email, password }) });
        saveAuth(res);
      } catch (err) {
        document.getElementById('authMessage').textContent = err.message;
      }
    };
  });

  document.getElementById('loginForm').onsubmit = async (e) => {
    e.preventDefault();
    try {
      const res = await api('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({
          email: document.getElementById('loginEmail').value,
          password: document.getElementById('loginPassword').value
        })
      });
      saveAuth(res);
    } catch (err) { document.getElementById('authMessage').textContent = err.message; }
  };

  document.getElementById('regAuthorityForm').onsubmit = async (e) => {
    e.preventDefault();
    try {
      const res = await api('/api/auth/register-authority', {
        method: 'POST',
        body: JSON.stringify({
          fullName: document.getElementById('authFullName').value,
          email: document.getElementById('authEmail').value,
          password: document.getElementById('authPassword').value
        })
      });
      saveAuth(res);
    } catch (err) { document.getElementById('authMessage').textContent = err.message; }
  };

  document.getElementById('regAgencyForm').onsubmit = async (e) => {
    e.preventDefault();
    try {
      const res = await api('/api/auth/register-agency', {
        method: 'POST',
        body: JSON.stringify({
          fullName: document.getElementById('agFullName').value,
          email: document.getElementById('agEmail').value,
          password: document.getElementById('agPassword').value,
          organizationName: document.getElementById('agOrgName').value,
          registrationNumber: document.getElementById('agRegNum').value,
          contactPerson: document.getElementById('agContact').value,
          phone: document.getElementById('agPhone').value,
          address: document.getElementById('agAddress').value,
          latitude: parseFloat(document.getElementById('agLat').value),
          longitude: parseFloat(document.getElementById('agLng').value),
          servicesCsv: document.getElementById('agServices').value,
          disasterTypesCsv: document.getElementById('agDisasters').value,
          resourcesSummary: document.getElementById('agResources').value,
          teamSize: parseInt(document.getElementById('agTeamSize').value, 10)
        })
      });
      saveAuth(res);
    } catch (err) { document.getElementById('authMessage').textContent = err.message; }
  };

  document.getElementById('incidentForm').onsubmit = async (e) => {
    e.preventDefault();
    try {
      await api('/api/incidents', {
        method: 'POST',
        body: JSON.stringify({
          title: document.getElementById('incTitle').value,
          disasterType: document.getElementById('incType').value,
          severity: document.getElementById('incSeverity').value,
          address: document.getElementById('incAddress').value,
          latitude: parseFloat(document.getElementById('incLat').value),
          longitude: parseFloat(document.getElementById('incLng').value),
          description: document.getElementById('incDesc').value
        })
      });
      e.target.reset();
      showToast('Disaster incident reported');
      await refreshAll();
    } catch (err) { showToast(err.message); }
  };

  document.getElementById('coordForm').onsubmit = async (e) => {
    e.preventDefault();
    try {
      await api('/api/coordinations', {
        method: 'POST',
        body: JSON.stringify({
          incidentId: parseInt(document.getElementById('coordIncidentId').value, 10),
          agencyId: parseInt(document.getElementById('coordAgencyId').value, 10),
          notes: document.getElementById('coordNotes').value
        })
      });
      document.getElementById('coordModal').hidden = true;
      document.getElementById('coordNotes').value = '';
      showToast('Coordination request dispatched');
      await refreshAll();
    } catch (err) { showToast(err.message); }
  };
});
