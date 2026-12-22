const NAV = [
  ['dashboard', 'Dashboard', '/dashboard.html'],
  ['leases', 'My leases', '/leases.html'],
  ['invoices', 'Rent invoices', '/invoices.html'],
  ['payments', 'Payments', '/payments.html'],
  ['maintenance', 'Maintenance', '/maintenance.html'],
  ['visits', 'Technician visits', '/visits.html'],
  ['documents', 'Documents', '/documents.html'],
  ['statements', 'Statements', '/statements.html'],
  ['deposit', 'Deposit escrow', '/deposit.html']
];

async function api(method, url, body) {
  const options = { method, headers: { Accept: 'application/json' }, credentials: 'same-origin' };
  if (body !== undefined) {
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(body);
  }
  const res = await fetch(url, options);
  if (res.status === 401 && !url.startsWith('/api/auth/')) {
    window.location.href = '/login.html';
    throw new Error('Please sign in to continue.');
  }
  const data = await res.json().catch(() => ({}));
  if (!res.ok) {
    const err = new Error(data.error || (res.status === 403 ? 'You do not have access to this item.' : 'The request could not be completed.'));
    err.status = res.status;
    throw err;
  }
  return data;
}

async function gql(query, variables) {
  const data = await api('POST', '/api/graphql', { query, variables });
  if (data.errors && data.errors.length) {
    throw new Error(data.errors[0].message);
  }
  return data.data;
}

function esc(value) {
  return String(value ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

function money(value) {
  return 'GBP ' + Number(value || 0).toLocaleString('en-GB', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}

function day(value) {
  return value ? new Date(value).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' }) : '';
}

function dateTime(value) {
  return value ? new Date(value).toLocaleString('en-GB', { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }) : '';
}

function badge(status) {
  return `<span class="badge ${esc(String(status).toLowerCase())}">${esc(status)}</span>`;
}

function param(name) {
  return new URLSearchParams(window.location.search).get(name);
}

function getCookie(name) {
  const entry = document.cookie.split('; ').find((c) => c.startsWith(name + '='));
  return entry ? decodeURIComponent(entry.substring(name.length + 1)) : '';
}

function setActiveLease(leaseId) {
  document.cookie = 'activeLease=' + encodeURIComponent(leaseId) + '; path=/; max-age=2592000; samesite=lax';
}

function showAlert(id, message, kind) {
  const el = document.getElementById(id);
  if (!el) return;
  el.className = 'alert show ' + (kind || 'error');
  el.textContent = message;
}

function leaveIfDenied(err, fallback) {
  if (err.status === 403 || err.status === 404) {
    window.location.href = fallback;
    return true;
  }
  return false;
}

function leaseOptions(leases, selected) {
  return leases.map((l) => `<option value="${l.id}" ${String(l.id) === String(selected) ? 'selected' : ''}>${esc(l.property)} · ${esc(l.unit)} (${esc(l.unitType)}) · #${l.id}</option>`).join('');
}

async function loadShell(active) {
  const nav = document.getElementById('nav');
  nav.innerHTML = '<div class="brand">Harborview Residents<small>Harborview Residential</small></div>' +
    NAV.map(([key, label, href]) => `<a href="${href}" class="${key === active ? 'active' : ''}">${label}</a>`).join('');
  const me = await api('GET', '/api/me');
  document.getElementById('user').innerHTML = `<span>${esc(me.name)} · ${me.role === 'property_manager' ? 'Property manager' : 'Resident'}</span><button class="btn secondary small" id="logout">Sign out</button>`;
  document.getElementById('logout').addEventListener('click', async () => {
    await api('POST', '/api/auth/logout');
    window.location.href = '/login.html';
  });
  return me;
}
