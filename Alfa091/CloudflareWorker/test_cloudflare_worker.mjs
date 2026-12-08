// Pruebas unitarias y de contrato del Cloudflare Worker + D1 real (node:sqlite) sin red externa.
import crypto from 'node:crypto';
import worker from './src/worker.js';
import { LocalD1Database } from './local_d1_harness.mjs';

let count = 0;
function check(ok, name) {
  if (!ok) throw new Error('FAIL ' + name);
  count++;
  console.log('PASS ' + name);
}

async function pbkdf2Hex(password, saltHex) {
  const saltBytes = new Uint8Array(saltHex.match(/../g).map(h => parseInt(h, 16)));
  const key = await crypto.subtle.importKey('raw', new TextEncoder().encode(password), 'PBKDF2', false, ['deriveBits']);
  const bits = await crypto.subtle.deriveBits({ name: 'PBKDF2', salt: saltBytes, iterations: 200000, hash: 'SHA-256' }, key, 256);
  return Array.from(new Uint8Array(bits), b => b.toString(16).padStart(2, '0')).join('');
}

async function main() {
  const d1 = new LocalD1Database(':memory:');
  d1.execSchema();
  const bootstrapSecret = 'SecretoBootstrapCloudLab2026!';
  const env = { DB: d1, BOOTSTRAP_SECRET: bootstrapSecret };
  const call = (path, opts = {}) => worker.fetch(new Request('https://panel.local' + path, opts), env);

  // 1. Health check
  const h = await call('/api/health');
  const hj = await h.json();
  check(h.status === 200 && hj.ok === true && hj.database === 'D1', 'GET /api/health responde estado D1');

  // 2. Panel HTML con CSP sha256, HSTS y sal inyectada
  const p = await call('/');
  const html = await p.text();
  const csp = p.headers.get('Content-Security-Policy') || '';
  check(p.status === 200 && html.includes('DONDE MONIN') && !html.includes('$SALT$') &&
        csp.includes("script-src 'sha256-") && (p.headers.get('Strict-Transport-Security') || '').includes('max-age='),
        'GET / entrega panel.html con CSP hash, HSTS y sal unica');

  // 3. Bootstrap protegido por BOOTSTRAP_SECRET y de uso unico
  const bBad = await call('/api/admin/bootstrap', { method: 'POST', headers: { 'X-Bootstrap-Secret': 'malo', 'Content-Type': 'application/json' }, body: JSON.stringify({ password: 'ClaveAdminCloudLab2026!' }) });
  check(bBad.status === 403, 'Bootstrap rechaza secreto invalido (403)');
  const adminPwd = 'ClaveAdminCloudLab2026!';
  const bOk = await call('/api/admin/bootstrap', { method: 'POST', headers: { 'X-Bootstrap-Secret': bootstrapSecret, 'Content-Type': 'application/json' }, body: JSON.stringify({ password: adminPwd }) });
  const bj = await bOk.json();
  check(bOk.status === 200 && bj.ok === true && /^[0-9a-f]{32}$/.test(bj.admin_salt), 'Bootstrap crea credencial ADMIN con PBKDF2 y sal persistente');
  const bDup = await call('/api/admin/bootstrap', { method: 'POST', headers: { 'X-Bootstrap-Secret': bootstrapSecret, 'Content-Type': 'application/json' }, body: JSON.stringify({ password: adminPwd }) });
  check(bDup.status === 409, 'Segundo bootstrap rechazado (409 ALREADY_BOOTSTRAPPED)');

  const adminToken = await pbkdf2Hex(adminPwd, bj.admin_salt);

  // 4. Rate limit: 5 intentos fallidos => 401; 6to => 429 con Retry-After
  const codes = [];
  for (let i = 0; i < 5; i++) {
    const r = await call('/api/report', { headers: { Authorization: 'Bearer token-malo', 'CF-Connecting-IP': '10.0.0.5' } });
    codes.push(r.status);
  }
  const r6 = await call('/api/report', { headers: { Authorization: 'Bearer token-malo', 'CF-Connecting-IP': '10.0.0.5' } });
  check(codes.every(c => c === 401) && r6.status === 429 && Number(r6.headers.get('Retry-After')) > 0,
        'Rate limit D1 bloquea 6to fallo con HTTP 429 y Retry-After');

  // 5. Registro dinamico de local + token de dispositivo
  const truckId = crypto.randomUUID(), deviceId = crypto.randomUUID();
  const reg = await call('/api/locations/register', {
    method: 'POST',
    headers: { Authorization: 'Bearer ' + adminToken, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ code: 'CarroNorte', display_name: 'Food Truck Norte', truck_id: truckId, device_id: deviceId })
  });
  const regJ = await reg.json();
  check(reg.status === 200 && regJ.created === true && typeof regJ.device_token === 'string' && regJ.device_token.length > 20,
        'POST /api/locations/register crea local y entrega token unico de dispositivo');

  // 6. Envio de venta con desglose debito/credito + idempotencia + rechazo por contrato roto
  const todayChile = new Intl.DateTimeFormat('sv-SE', { timeZone: 'America/Santiago', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date());
  const salePayload = JSON.stringify({
    total: 5500,
    lines: [{ code: 'TEST-A', price: 5500, quantity: 1, treatment: 'AFECTA', rate_bp: 1900 }],
    business_date: todayChile, zone: 'Pacific SA Standard Time',
    payment: { shift_id: crypto.randomUUID(), cash: 1000, card: 4000, debit: 2500, credit: 1500, transfer: 500, received: 1000 }
  });
  const ev = {
    event_id: crypto.randomUUID(), device_id: deviceId, sequence: 1, truck_id: truckId,
    reference: crypto.randomUUID(), type: 'SALE_CONFIRMED', schema_version: 2,
    occurred_utc: new Date().toISOString(), payload: salePayload,
    payload_hash: crypto.createHash('sha256').update(salePayload).digest('hex')
  };
  const e1 = await call('/api/event', { method: 'POST', headers: { Authorization: 'Bearer ' + regJ.device_token, 'Content-Type': 'application/json' }, body: JSON.stringify(ev) });
  const e1j = await e1.json();
  const e2 = await call('/api/event', { method: 'POST', headers: { Authorization: 'Bearer ' + regJ.device_token, 'Content-Type': 'application/json' }, body: JSON.stringify(ev) });
  const e2j = await e2.json();
  check(e1.status === 200 && e2.status === 200 && e1j.receipt === e2j.receipt,
        'POST /api/event acepta venta debito/credito y reenvio devuelve mismo receipt (idempotente)');

  // Contrato invalido: debit+credit != card => 409
  const badPayload = JSON.stringify({
    total: 4000, lines: [{ code: 'TEST-A', price: 4000, quantity: 1, treatment: 'AFECTA', rate_bp: 1900 }],
    business_date: todayChile, zone: 'Pacific SA Standard Time',
    payment: { shift_id: crypto.randomUUID(), cash: 0, card: 4000, debit: 1000, credit: 1000, transfer: 0, received: 0 }
  });
  const badEv = {
    event_id: crypto.randomUUID(), device_id: deviceId, sequence: 2, truck_id: truckId,
    reference: crypto.randomUUID(), type: 'SALE_CONFIRMED', schema_version: 2,
    occurred_utc: new Date().toISOString(), payload: badPayload,
    payload_hash: crypto.createHash('sha256').update(badPayload).digest('hex')
  };
  const rBad = await call('/api/event', { method: 'POST', headers: { Authorization: 'Bearer ' + regJ.device_token, 'Content-Type': 'application/json' }, body: JSON.stringify(badEv) });
  check(rBad.status === 409, 'POST /api/event rechaza desglose inconsistente (409 REVIEW_REQUIRED)');

  // Reportar estado + consultar /api/report y /api/monthly.csv
  await call('/api/status', {
    method: 'POST', headers: { Authorization: 'Bearer ' + regJ.device_token, 'Content-Type': 'application/json' },
    body: JSON.stringify({ pending: 0, failed: 0, highwater: 1, sales_total: 5500, sales_count: 1 })
  });
  const rep = await (await call('/api/report', { headers: { Authorization: 'Bearer ' + adminToken, 'CF-Connecting-IP': '10.0.0.6' } })).json();
  const vat = rep.vat_summary;
  check(vat.total === 5500 && vat.sync_complete === true && vat.card_breakdown.debit === 2500 && vat.card_breakdown.credit === 1500 &&
        vat.purchase_credit === null && vat.approximate_due === null,
        'GET /api/report concilia venta, debito/credito y mantiene SII NO DETERMINADO');
  const csvRes = await call('/api/monthly.csv', { headers: { Authorization: 'Bearer ' + adminToken, 'CF-Connecting-IP': '10.0.0.6' } });
  const csvTxt = await csvRes.text();
  check(csvRes.status === 200 && csvTxt.includes('NO DETERMINADO'), 'GET /api/monthly.csv exporta resumen autenticado con NO DETERMINADO');

  // 7. Inactivar local y revocar credencial
  const stRes = await call('/api/locations/status', {
    method: 'POST', headers: { Authorization: 'Bearer ' + adminToken, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ code: 'CarroNorte', business_status: 'INACTIVE' })
  });
  check(stRes.status === 200 && (await stRes.json()).business_status === 'INACTIVE', 'POST /api/locations/status inactiva local conservando historia');

  const revRes = await call('/api/credentials/manage', {
    method: 'POST', headers: { Authorization: 'Bearer ' + adminToken, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ subject: 'CarroNorte', action: 'revoke' })
  });
  const afterRev = await call('/api/status', {
    method: 'POST', headers: { Authorization: 'Bearer ' + regJ.device_token, 'Content-Type': 'application/json' },
    body: JSON.stringify({ pending: 0, failed: 0, highwater: 1, sales_total: 5500, sales_count: 1 })
  });
  check(revRes.status === 200 && afterRev.status === 401, 'Revocacion bloquea token anterior del dispositivo (401)');

  d1.close();
  console.log('PASS TOTAL ' + count);
}

main().catch(err => { console.error(err); process.exit(1); });
