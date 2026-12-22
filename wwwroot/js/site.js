// site.js — runs on every page

// Stats header (shared across all pages)
async function loadStats() {
  try {
    const d = await fetch('/api/summary').then(r => r.json());
    const chips = document.getElementById('statsChips');
    if (!chips) return;
    chips.innerHTML =
      `<div class="stat-chip"><b>${d.totalConnectors.toLocaleString()}</b> connectors</div>
       <div class="stat-chip"><b>${d.specs}</b> specs</div>
       <div class="stat-chip"><b>${d.crossReferences.toLocaleString()}</b> cross-refs</div>`;
    // Update any inline total count on the page
    const tc = document.getElementById('totalCount');
    if (tc) tc.textContent = d.totalConnectors.toLocaleString();
  } catch {}
}

// Highlight active nav link
function setActiveNav() {
  const path = window.location.pathname.toLowerCase();
  document.querySelectorAll('.nav-link').forEach(a => {
    const href = a.getAttribute('href').toLowerCase();
    a.classList.toggle('active',
      href === '/' ? path === '/' : path.startsWith(href));
  });
}

document.addEventListener('DOMContentLoaded', () => {
  loadStats();
  setActiveNav();
});


// Suggestions from the 2004 connector prefix guide for part numbers the site does not recognise
async function prefixGuideHtml(pn) {
  if (!pn || pn.trim().length < 2) return '';
  const d = await fetch('/api/prefix-guide/' + encodeURIComponent(pn.trim())).then(r => r.ok ? r.json() : null).catch(() => null);
  if (!d || !d.matches || !d.matches.length) return '';
  const esc = s => String(s ?? '').replace(/[&<>"]/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]));
  const weak = d.matches[0].literal_len < 2;
  const rows = d.matches.map(m => `<tr><td class="mono"><b>${esc(m.prefix)}</b></td><td>${esc(m.spec)}</td><td>${esc(m.series)}</td><td>${esc(m.source)}${m.note ? `<br><small>${esc(m.note)}</small>` : ''}</td></tr>`).join('');
  return `<div class="prefix-guide-hit" style="margin-top:18px;text-align:left">
    <div style="font-size:14px;color:var(--text);margin-bottom:6px">Possible match by prefix${weak ? ' (one-letter prefix - a weak match)' : ''}</div>
    <table class="ref-table"><thead><tr><th>Prefix</th><th>Specification</th><th>Series</th><th>Source</th></tr></thead><tbody>${rows}</tbody></table>
    <div style="font-size:11px;color:var(--text-dim);margin-top:6px">From ${esc(d.source)} - a tooling vendor's guide, not a connector maker's document, and it predates the MIL-C to MIL-DTL renaming.
      A prefix match says what family a part probably belongs to, not that the full number is valid. <a href="/prefix-guide" style="color:var(--amber)">Full guide</a></div>
  </div>`;
}
