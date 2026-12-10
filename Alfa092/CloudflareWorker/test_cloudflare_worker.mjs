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
  const bits = await crypto.subtle.deriveBits({ name: 'PBKDF2', salt: saltBytes, iterations: 100000, hash: 'SHA-256' }, key, 256);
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

  // 7. Casos obligatorios IVA Pro Pyme General (Seccion 8: Casos 1 al 8 en Worker + D1)
  const truck2Id = crypto.randomUUID(), device2Id = crypto.randomUUID();
  const reg2 = await (await call('/api/locations/register', {
    method: 'POST',
    headers: { Authorization: 'Bearer ' + adminToken, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ code: 'CarroSur', display_name: 'Food Truck Sur', truck_id: truck2Id, device_id: device2Id })
  })).json();
  check(reg2.created === true, 'Segundo carro (CarroSur) registrado para consolidado multi-carro');

  let seq1 = 2, seq2 = 1;
  async function sendSale(tok, devId, trkId, seq, total, bizDate, occUtc) {
    const ref = crypto.randomUUID();
    const payload = JSON.stringify({
      total, lines: [{ code: 'TEST-C', price: total, quantity: 1, treatment: 'SIN_CLASIFICAR', rate_bp: 0 }],
      business_date: bizDate, zone: 'Pacific SA Standard Time', payment: null
    });
    const r = await call('/api/event', {
      method: 'POST', headers: { Authorization: 'Bearer ' + tok, 'Content-Type': 'application/json' },
      body: JSON.stringify({
        event_id: crypto.randomUUID(), device_id: devId, sequence: seq, truck_id: trkId,
        reference: ref, type: 'SALE_CONFIRMED', schema_version: 2,
        occurred_utc: occUtc, payload, payload_hash: crypto.createHash('sha256').update(payload).digest('hex')
      })
    });
    if (r.status !== 200) throw new Error('sendSale failed ' + r.status);
    return ref;
  }

  // Casos 1, 2, 3 y 8 en Enero 2026:
  // CarroNorte: $1.000 (IVA 160) + $5.000 (anulada) + $1.000 el 31-ene 23:30 Chile (01-feb 02:30Z, IVA 160)
  // CarroSur:   $2.500 (IVA 399)
  // Consolidado enero: 160 + 160 + 399 = 719 CLP; febrero = 0 CLP
  await sendSale(regJ.device_token, deviceId, truckId, seq1++, 1000, '2026-01-15', '2026-01-15T15:00:00Z');
  const voidSaleRef = await sendSale(regJ.device_token, deviceId, truckId, seq1++, 5000, '2026-01-15', '2026-01-15T15:05:00Z');
  const voidPayload = JSON.stringify({ void_id: crypto.randomUUID(), sale_id: voidSaleRef, reason: 'Error digitacion lab', restored_stock: false, cash_compensation: 'NONE', cash_amount: 0 });
  const voidObj = JSON.parse(voidPayload);
  const vRes = await call('/api/event', {
    method: 'POST', headers: { Authorization: 'Bearer ' + regJ.device_token, 'Content-Type': 'application/json' },
    body: JSON.stringify({
      event_id: crypto.randomUUID(), device_id: deviceId, sequence: seq1++, truck_id: truckId,
      reference: voidObj.void_id, type: 'SALE_VOIDED', schema_version: 1,
      occurred_utc: '2026-01-15T15:10:00Z', payload: voidPayload,
      payload_hash: crypto.createHash('sha256').update(voidPayload).digest('hex')
    })
  });
  check(vRes.status === 200, 'Evento SALE_VOIDED aceptado en D1');
  await sendSale(regJ.device_token, deviceId, truckId, seq1++, 1000, '2026-01-31', '2026-02-01T02:30:00Z');
  await sendSale(reg2.device_token, device2Id, truck2Id, seq2++, 2500, '2026-01-20', '2026-01-20T16:00:00Z');

  const repJan = (await (await call('/api/report?from=2026-01-01&to=2026-01-31', { headers: { Authorization: 'Bearer ' + adminToken, 'CF-Connecting-IP': '10.0.0.6' } })).json()).vat_summary.vat_control;
  const repFeb = (await (await call('/api/report?from=2026-02-01&to=2026-02-28', { headers: { Authorization: 'Bearer ' + adminToken, 'CF-Connecting-IP': '10.0.0.6' } })).json()).vat_summary.vat_control;
  check(repJan.by_truck_vat.CarroNorte.debit_vat === 320 && repJan.by_truck_vat.CarroSur.debit_vat === 399 &&
        repJan.sales_debit_vat === 719 && repJan.estimated_payable === 719 && repFeb.sales_debit_vat === 0,
        'Casos 1, 2, 3 y 8: $1000->160, $2500->399, anulada excluida, 31-ene 23:30 Chile en enero y consolidado 2 carros ($719)');

  // Casos 4 y 6 en Marzo 2026: debito $100.000 ($626.316) - factura $30.000 + boleta $10.000 -> pagar $70.000, costos $10.000
  await sendSale(regJ.device_token, deviceId, truckId, seq1++, 626316, '2026-03-10', '2026-03-10T16:00:00Z');
  const fMar = await call('/api/purchases/register', {
    method: 'POST', headers: { Authorization: 'Bearer ' + adminToken, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ doc_type: 'FACTURA_AFECTA', supplier_name: 'Distribuidora Lab', folio: 'F-301', issue_date: '2026-03-12', net: 157895, vat: 30000, total: 187895 })
  });
  const bMar = await call('/api/purchases/register', {
    method: 'POST', headers: { Authorization: 'Bearer ' + adminToken, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ doc_type: 'BOLETA', supplier_name: 'Almacen Boleta', folio: 'B-101', issue_date: '2026-03-13', total: 10000 })
  });
  const devDenied = await call('/api/purchases/register', {
    method: 'POST', headers: { Authorization: 'Bearer ' + regJ.device_token, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ doc_type: 'BOLETA', supplier_name: 'No autorizado', total: 1000 })
  });
  check(fMar.status === 200 && bMar.status === 200 && devDenied.status === 401, 'POST /api/purchases/register registra factura/boleta solo con ADMIN (DEVICE rechazado 401)');
  const repMar = (await (await call('/api/report?from=2026-03-01&to=2026-03-31', { headers: { Authorization: 'Bearer ' + adminToken, 'CF-Connecting-IP': '10.0.0.6' } })).json()).vat_summary.vat_control;
  check(repMar.sales_debit_vat === 100000 && repMar.purchases_credit_vat === 30000 && repMar.estimated_payable === 70000 &&
        repMar.costs_without_credit === 10000 && repMar.due_date === '2026-04-20',
        'Casos 4 y 6: debito $100.000 - factura $30.000 = $70.000; boleta $10.000 solo costo; vence 20 abril');

  // Caso 5 en Abril y Mayo 2026: abril debito $20.000 ($125.263) - credito $50.000 => paga $0, remanente $30.000 -> mayo debito $50.000 ($313.158) => paga $20.000
  await sendSale(regJ.device_token, deviceId, truckId, seq1++, 125263, '2026-04-10', '2026-04-10T16:00:00Z');
  await call('/api/purchases/register', {
    method: 'POST', headers: { Authorization: 'Bearer ' + adminToken, 'Content-Type': 'application/json', 'CF-Connecting-IP': '10.0.0.6' },
    body: JSON.stringify({ doc_type: 'FACTURA_AFECTA', supplier_name: 'Insumos Abril', folio: 'F-401', issue_date: '2026-04-12', net: 263158, vat: 50000, total: 313158 })
  });
  const repApr = (await (await call('/api/report?from=2026-04-01&to=2026-04-30', { headers: { Authorization: 'Bearer ' + adminToken, 'CF-Connecting-IP': '10.0.0.6' } })).json()).vat_summary.vat_control;
  await sendSale(reg2.device_token, device2Id, truck2Id, seq2++, 313158, '2026-05-05', '2026-05-05T16:00:00Z');
  const repMay = (await (await call('/api/report?from=2026-05-01&to=2026-05-31', { headers: { Authorization: 'Bearer ' + adminToken, 'CF-Connecting-IP': '10.0.0.6' } })).json()).vat_summary.vat_control;
  check(repApr.estimated_payable === 0 && repApr.next_remnant === 30000 &&
        repMay.previous_remnant === 30000 && repMay.sales_debit_vat === 50000 && repMay.estimated_payable === 20000 && repMay.next_remnant === 0,
        'Caso 5: IVA negativo ($20k - $50k) => pagar $0 + remanente $30.000 arrastrado automaticamente a mayo ($50k - $30k = $20k)');

  // 8. Inactivar local y revocar credencial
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
