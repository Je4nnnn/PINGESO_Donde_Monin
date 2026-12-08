// DONDE MONIN — Cloudflare Worker + D1 (ALFA 0.9.2)
// Servicio central gratuito siempre despierto (HTTPS automatico) para POS offline con hotspot y panel en Mac/celular.
// Sin dependencias externas: usa Web Crypto API + Cloudflare D1.

import {
  assertCode, assertDateIso, assertFields, assertInteger, assertOptionalText, assertPeriodIso, assertText, assertUuid,
  claimKey, isPlainObject, sha256Hex, validateEvent
} from './contracts.js';
import { buildReport, csvSummary, splitVat19 } from './projection.js';
import { PANEL_HTML } from './panel_html.js';

const AUTH_WINDOW_SEC = 60;
const AUTH_MAX_FAILURES = 5;

function utcNow() {
  return new Date().toISOString();
}

function randomHex(bytesLen) {
  const arr = new Uint8Array(bytesLen);
  crypto.getRandomValues(arr);
  return Array.from(arr, b => b.toString(16).padStart(2, '0')).join('');
}

function randomToken() {
  const arr = new Uint8Array(32);
  crypto.getRandomValues(arr);
  let bin = '';
  for (const b of arr) bin += String.fromCharCode(b);
  return btoa(bin).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');
}

async function pbkdf2Hex(password, saltHex) {
  const saltBytes = new Uint8Array(saltHex.match(/../g).map(h => parseInt(h, 16)));
  const key = await crypto.subtle.importKey('raw', new TextEncoder().encode(password), 'PBKDF2', false, ['deriveBits']);
  const bits = await crypto.subtle.deriveBits({ name: 'PBKDF2', salt: saltBytes, iterations: 200000, hash: 'SHA-256' }, key, 256);
  return Array.from(new Uint8Array(bits), b => b.toString(16).padStart(2, '0')).join('');
}

async function sha256Base64(text) {
  const buf = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text));
  let bin = '';
  for (const b of new Uint8Array(buf)) bin += String.fromCharCode(b);
  return btoa(bin);
}

function timingSafeEqual(a, b) {
  if (typeof a !== 'string' || typeof b !== 'string' || a.length !== b.length) return false;
  let diff = 0;
  for (let i = 0; i < a.length; i++) diff |= a.charCodeAt(i) ^ b.charCodeAt(i);
  return diff === 0;
}

function securityHeaders(extra = {}) {
  return {
    'Cache-Control': 'no-store',
    'X-Content-Type-Options': 'nosniff',
    'X-Frame-Options': 'DENY',
    'Referrer-Policy': 'no-referrer',
    'Strict-Transport-Security': 'max-age=31536000; includeSubDomains',
    ...extra
  };
}

function jsonResp(status, body, extraHeaders = {}) {
  return new Response(JSON.stringify(body), {
    status,
    headers: securityHeaders({ 'Content-Type': 'application/json; charset=utf-8', ...extraHeaders })
  });
}

function clientIp(request) {
  return (request.headers.get('CF-Connecting-IP') || request.headers.get('X-Forwarded-For') || '127.0.0.1').split(',')[0].trim();
}

async function readJson(request, limitBytes = 65536) {
  const text = await request.text();
  if (new TextEncoder().encode(text).length > limitBytes) throw new Error('PAYLOAD_TOO_LARGE');
  return JSON.parse(text);
}

async function checkRateLimit(db, bucketKey) {
  const now = Date.now() / 1000;
  const row = await db.prepare('SELECT failures, window_start FROM auth_rate_limits WHERE bucket_key = ?').bind(bucketKey).first();
  if (!row) return 0;
  if (now - row.window_start >= AUTH_WINDOW_SEC) {
    await db.prepare('DELETE FROM auth_rate_limits WHERE bucket_key = ?').bind(bucketKey).run();
    return 0;
  }
  if (row.failures >= AUTH_MAX_FAILURES) {
    return Math.max(1, Math.ceil(AUTH_WINDOW_SEC - (now - row.window_start)));
  }
  return 0;
}

async function recordAuthFailure(db, bucketKey) {
  const now = Date.now() / 1000;
  const row = await db.prepare('SELECT failures, window_start FROM auth_rate_limits WHERE bucket_key = ?').bind(bucketKey).first();
  if (!row || now - row.window_start >= AUTH_WINDOW_SEC) {
    await db.prepare('INSERT OR REPLACE INTO auth_rate_limits (bucket_key, failures, window_start) VALUES (?, 1, ?)').bind(bucketKey, now).run();
  } else {
    await db.prepare('UPDATE auth_rate_limits SET failures = failures + 1 WHERE bucket_key = ?').bind(bucketKey).run();
  }
}

async function clearAuthFailures(db, bucketKey) {
  await db.prepare('DELETE FROM auth_rate_limits WHERE bucket_key = ?').bind(bucketKey).run();
}

async function requireAuth(request, db, role) {
  const bucket = `${clientIp(request)}:${role}`;
  const retryAfter = await checkRateLimit(db, bucket);
  if (retryAfter > 0) {
    await db.prepare('INSERT INTO errors (utc, subject, code) VALUES (?, ?, ?)').bind(utcNow(), role, 'AUTH_RATE_LIMITED').run();
    return { error: jsonResp(429, { code: 'RATE_LIMITED', retry_after: retryAfter }, { 'Retry-After': String(retryAfter) }) };
  }
  const auth = request.headers.get('Authorization') || '';
  if (!auth.startsWith('Bearer ')) {
    await recordAuthFailure(db, bucket);
    return { error: jsonResp(401, { code: 'UNAUTHORIZED' }) };
  }
  const token = auth.slice(7).trim();
  if (!token) {
    await recordAuthFailure(db, bucket);
    return { error: jsonResp(401, { code: 'UNAUTHORIZED' }) };
  }
  const tokenHash = await sha256Hex(token);
  const row = await db.prepare('SELECT subject, role, active, expires_at FROM credentials WHERE token_hash = ?').bind(tokenHash).first();
  const nowSec = Date.now() / 1000;
  if (!row || row.role !== role || row.active !== 1 || (row.expires_at > 0 && row.expires_at <= nowSec)) {
    await recordAuthFailure(db, bucket);
    return { error: jsonResp(401, { code: 'UNAUTHORIZED' }) };
  }
  await clearAuthFailures(db, bucket);
  return { subject: row.subject };
}

async function ensureAdminSalt(db) {
  const row = await db.prepare("SELECT value FROM metadata WHERE key = 'admin_salt'").first();
  if (row && row.value) return row.value;
  const salt = randomHex(16);
  await db.prepare("INSERT OR IGNORE INTO metadata (key, value) VALUES ('admin_salt', ?)").bind(salt).run();
  const reread = await db.prepare("SELECT value FROM metadata WHERE key = 'admin_salt'").first();
  return reread.value;
}

export default {
  async fetch(request, env) {
    const db = env.DB;
    if (!db) return jsonResp(503, { code: 'DB_UNBOUND' });
    const url = new URL(request.url);
    const path = url.pathname;
    const method = request.method.toUpperCase();

    try {
      if (method === 'GET' && path === '/api/health') {
        return jsonResp(200, { ok: true, service: 'DondeMoninCloud/0.9.2', mode: 'LABORATORIO', database: 'D1' });
      }

      if (method === 'GET' && (path === '/' || path === '/panel')) {
        const salt = await ensureAdminSalt(db);
        const html = PANEL_HTML.replace('$SALT$', salt);
        const scriptMatch = html.match(/<script>([\s\S]*?)<\/script>/);
        const scriptHash = scriptMatch ? await sha256Base64(scriptMatch[1]) : '';
        const csp = `default-src 'none'; style-src 'unsafe-inline'; script-src 'sha256-${scriptHash}'; connect-src 'self'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'`;
        return new Response(html, {
          status: 200,
          headers: securityHeaders({
            'Content-Type': 'text/html; charset=utf-8',
            'Content-Security-Policy': csp
          })
        });
      }

      // Bootstrap unico del administrador (protegido por Cloudflare Secret BOOTSTRAP_SECRET)
      if (method === 'POST' && path === '/api/admin/bootstrap') {
        const expectedSecret = env.BOOTSTRAP_SECRET || '';
        const providedSecret = request.headers.get('X-Bootstrap-Secret') || '';
        if (!expectedSecret || expectedSecret.length < 20 || !timingSafeEqual(expectedSecret, providedSecret)) {
          return jsonResp(403, { code: 'FORBIDDEN' });
        }
        const existing = await db.prepare("SELECT subject FROM credentials WHERE subject = 'admin'").first();
        if (existing) return jsonResp(409, { code: 'ALREADY_BOOTSTRAPPED' });
        const body = await readJson(request, 4096);
        assertFields(body, 'password');
        if (typeof body.password !== 'string' || body.password.length < 20 || body.password.length > 128) {
          return jsonResp(400, { code: 'PASSWORD_POLICY' });
        }
        const salt = await ensureAdminSalt(db);
        // El navegador deriva token = PBKDF2(password, salt, 200000, SHA-256) y envia Bearer <token>;
        // en D1 almacenamos SHA-256(token) igual que lab.py!
        const browserToken = await pbkdf2Hex(body.password, salt);
        const storedHash = await sha256Hex(browserToken);
        await db.batch([
          db.prepare("INSERT INTO credentials (subject, token_hash, role, active, revision, expires_at) VALUES ('admin', ?, 'ADMIN', 1, 1, 0)").bind(storedHash),
          db.prepare("INSERT INTO audit (utc, subject, action) VALUES (?, 'BOOTSTRAP', 'ADMIN_CREATED')").bind(utcNow())
        ]);
        return jsonResp(200, { ok: true, subject: 'admin', admin_salt: salt });
      }

      // Endpoints administrativos GET
      if (method === 'GET' && (path === '/api/report' || path === '/api/monthly.csv' || path === '/api/locations')) {
        const auth = await requireAuth(request, db, 'ADMIN');
        if (auth.error) return auth.error;
        if (path === '/api/locations') {
          const rows = (await db.prepare(
            `SELECT l.truck_id, l.code, l.display_name, l.business_status, l.created_utc, l.updated_utc, l.status_changed_utc, l.revision,
                    d.device_id, d.last_success, d.pending, d.failed
             FROM locations l LEFT JOIN devices d ON d.truck_id = l.truck_id ORDER BY l.code`
          ).all()).results || [];
          return jsonResp(200, { as_of_utc: utcNow(), locations: rows });
        }
        const rawInc = url.searchParams.get('include_inactive') ?? '1';
        if (rawInc !== '0' && rawInc !== '1') return jsonResp(400, { code: 'INVALID_QUERY' });
        const data = await buildReport(db, {
          from: url.searchParams.get('from') || null,
          to: url.searchParams.get('to') || null,
          truck: url.searchParams.get('truck') || null,
          includeInactive: rawInc === '1'
        });
        if (path === '/api/monthly.csv') {
          return new Response(csvSummary(data.vat_summary), {
            status: 200,
            headers: securityHeaders({
              'Content-Type': 'text/csv; charset=utf-8',
              'Content-Disposition': 'attachment; filename="resumen-iva.csv"'
            })
          });
        }
        return jsonResp(200, data);
      }

      // Alta dinamica de local (ADMIN) -> devuelve device_token una sola vez
      if (method === 'POST' && path === '/api/locations/register') {
        const auth = await requireAuth(request, db, 'ADMIN');
        if (auth.error) return auth.error;
        const body = await readJson(request, 8192);
        if (!isPlainObject(body)) return jsonResp(400, { code: 'INVALID_REQUEST' });
        assertCode(body.code);
        assertUuid(body.truck_id);
        assertUuid(body.device_id);
        if (body.truck_id === body.device_id) return jsonResp(400, { code: 'DUPLICATE_UUID' });
        const displayName = body.display_name ? String(body.display_name).trim() : body.code;
        assertText(displayName, 80);

        const exCode = await db.prepare('SELECT l.truck_id, l.code, l.display_name, l.business_status, l.revision, d.device_id FROM locations l JOIN devices d ON d.truck_id = l.truck_id WHERE l.code = ?').bind(body.code).first();
        if (exCode) {
          if (exCode.truck_id === body.truck_id && exCode.device_id === body.device_id) {
            return jsonResp(200, { created: false, idempotent: true, code: exCode.code, display_name: exCode.display_name, truck_id: exCode.truck_id, device_id: exCode.device_id, business_status: exCode.business_status, revision: exCode.revision });
          }
          return jsonResp(409, { code: 'LOCATION_CONFLICT' });
        }
        const exId = await db.prepare('SELECT code FROM locations WHERE truck_id = ?').bind(body.truck_id).first();
        const exDev = await db.prepare('SELECT label FROM devices WHERE device_id = ?').bind(body.device_id).first();
        if (exId || exDev) return jsonResp(409, { code: 'IDENTITY_CONFLICT' });

        const now = utcNow();
        const deviceToken = randomToken();
        const tokenHash = await sha256Hex(deviceToken);
        await db.batch([
          db.prepare("INSERT INTO locations (truck_id, code, display_name, business_status, created_utc, updated_utc, status_changed_utc, revision) VALUES (?, ?, ?, 'ACTIVE', ?, ?, ?, 1)").bind(body.truck_id, body.code, displayName, now, now, now),
          db.prepare("INSERT INTO devices (device_id, truck_id, label) VALUES (?, ?, ?)").bind(body.device_id, body.truck_id, body.code),
          db.prepare("INSERT INTO credentials (subject, token_hash, role, active, revision, expires_at) VALUES (?, ?, 'DEVICE', 1, 1, 0)").bind(body.code, tokenHash),
          db.prepare("INSERT INTO audit (utc, subject, action) VALUES (?, ?, ?)").bind(now, auth.subject, `REGISTER_LOCATION:${body.code}:${body.truck_id}`)
        ]);
        return jsonResp(200, {
          created: true, idempotent: false, code: body.code, display_name: displayName,
          truck_id: body.truck_id, device_id: body.device_id, business_status: 'ACTIVE', revision: 1,
          device_token: deviceToken
        });
      }

      // Cambio de estado de negocio ACTIVO / INACTIVO (ADMIN)
      if (method === 'POST' && path === '/api/locations/status') {
        const auth = await requireAuth(request, db, 'ADMIN');
        if (auth.error) return auth.error;
        const body = await readJson(request, 4096);
        assertFields(body, 'code business_status');
        assertCode(body.code);
        if (body.business_status !== 'ACTIVE' && body.business_status !== 'INACTIVE') return jsonResp(400, { code: 'INVALID_STATUS' });
        const row = await db.prepare('SELECT truck_id, business_status, revision FROM locations WHERE code = ?').bind(body.code).first();
        if (!row) return jsonResp(404, { code: 'LOCATION_NOT_FOUND' });
        if (row.business_status === body.business_status) {
          return jsonResp(200, { code: body.code, business_status: row.business_status, changed: false, revision: row.revision });
        }
        const now = utcNow();
        await db.batch([
          db.prepare('UPDATE locations SET business_status = ?, updated_utc = ?, status_changed_utc = ?, revision = revision + 1 WHERE code = ?').bind(body.business_status, now, now, body.code),
          db.prepare('INSERT INTO audit (utc, subject, action) VALUES (?, ?, ?)').bind(now, auth.subject, `LOCATION_STATUS:${body.code}:${row.business_status}->${body.business_status}`)
        ]);
        return jsonResp(200, { code: body.code, business_status: body.business_status, changed: true, revision: row.revision + 1 });
      }

      // Registro manual de compra/gasto desde el panel web (ADMIN - Mac / celular)
      if (method === 'POST' && path === '/api/purchases/register') {
        const auth = await requireAuth(request, db, 'ADMIN');
        if (auth.error) return auth.error;
        const body = await readJson(request, 8192);
        if (!isPlainObject(body)) return jsonResp(400, { code: 'INVALID_REQUEST' });
        const docType = String(body.doc_type || '');
        if (!['FACTURA_AFECTA', 'FACTURA_EXENTA', 'BOLETA', 'OTRO'].includes(docType)) {
          return jsonResp(400, { code: 'PURCHASE_DOCTYPE' });
        }
        const localCode = (body.local_code ? String(body.local_code).trim() : 'NEGOCIO_GENERAL');
        assertText(localCode, 40);
        const supplierId = (body.supplier_id ? String(body.supplier_id).trim() : 'SIN-RUT');
        assertText(supplierId, 40);
        const supplierName = String(body.supplier_name || '').trim();
        assertText(supplierName, 120);
        const folio = (body.folio ? String(body.folio).trim() : 'S/N');
        assertText(folio, 40);
        const issueDate = String(body.issue_date || '');
        assertDateIso(issueDate);
        const taxPeriod = body.tax_period ? String(body.tax_period) : issueDate.slice(0, 7);
        assertPeriodIso(taxPeriod);
        assertInteger(body.total, 1);
        let net, vat;
        if (docType === 'FACTURA_AFECTA') {
          if (typeof body.vat === 'number' && typeof body.net === 'number') {
            assertInteger(body.net, 0); assertInteger(body.vat, 0);
            if (body.net + body.vat !== body.total) return jsonResp(400, { code: 'PURCHASE_TOTAL' });
            net = body.net; vat = body.vat;
          } else {
            const sp = splitVat19(body.total);
            net = sp.net; vat = sp.vat;
          }
        } else {
          net = body.total; vat = 0;
        }
        const evidenceRef = body.evidence_ref ? String(body.evidence_ref).trim() : '';
        assertOptionalText(evidenceRef, 200);
        const purchaseId = crypto.randomUUID();
        const now = utcNow();
        await db.batch([
          db.prepare(
            `INSERT INTO cloud_purchases (purchase_id, local_code, supplier_id, supplier_name, doc_type, folio, issue_date, tax_period, net, vat, total, evidence_ref, review_status, created_utc, actor)
             VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 'REGISTRADO', ?, ?)`
          ).bind(purchaseId, localCode, supplierId, supplierName, docType, folio, issueDate, taxPeriod, net, vat, body.total, evidenceRef, now, auth.subject),
          db.prepare('INSERT INTO audit (utc, subject, action) VALUES (?, ?, ?)').bind(now, auth.subject, `CLOUD_PURCHASE:${docType}:${body.total}:${taxPeriod}`)
        ]);
        return jsonResp(200, { ok: true, purchase_id: purchaseId, doc_type: docType, local_code: localCode, tax_period: taxPeriod, net, vat, total: body.total });
      }

      // Ajuste manual de remanente IVA inicial por periodo (ADMIN)
      if (method === 'POST' && path === '/api/vat/remnant') {
        const auth = await requireAuth(request, db, 'ADMIN');
        if (auth.error) return auth.error;
        const body = await readJson(request, 4096);
        if (!isPlainObject(body)) return jsonResp(400, { code: 'INVALID_REQUEST' });
        assertPeriodIso(body.tax_period);
        assertInteger(body.amount, 0);
        const note = body.note ? String(body.note).trim() : '';
        assertOptionalText(note, 200);
        const now = utcNow();
        await db.batch([
          db.prepare('INSERT OR REPLACE INTO vat_remnants (tax_period, amount, note, updated_utc, actor) VALUES (?, ?, ?, ?, ?)').bind(body.tax_period, body.amount, note, now, auth.subject),
          db.prepare('INSERT INTO audit (utc, subject, action) VALUES (?, ?, ?)').bind(now, auth.subject, `VAT_REMNANT:${body.tax_period}:${body.amount}`)
        ]);
        return jsonResp(200, { ok: true, tax_period: body.tax_period, amount: body.amount });
      }

      // Rotacion o revocacion de credencial de dispositivo (ADMIN)
      if (method === 'POST' && path === '/api/credentials/manage') {
        const auth = await requireAuth(request, db, 'ADMIN');
        if (auth.error) return auth.error;
        const body = await readJson(request, 4096);
        assertFields(body, 'subject action');
        assertCode(body.subject);
        if (body.action !== 'rotate' && body.action !== 'revoke') return jsonResp(400, { code: 'INVALID_ACTION' });
        const row = await db.prepare("SELECT subject, revision FROM credentials WHERE subject = ? AND role = 'DEVICE'").bind(body.subject).first();
        if (!row) return jsonResp(404, { code: 'NOT_FOUND' });
        const now = utcNow();
        if (body.action === 'revoke') {
          await db.batch([
            db.prepare('UPDATE credentials SET active = 0, revision = revision + 1 WHERE subject = ?').bind(body.subject),
            db.prepare('INSERT INTO audit (utc, subject, action) VALUES (?, ?, ?)').bind(now, auth.subject, `REVOKE:${body.subject}`)
          ]);
          return jsonResp(200, { subject: body.subject, active: false, revision: row.revision + 1 });
        }
        const nextToken = randomToken();
        const nextHash = await sha256Hex(nextToken);
        await db.batch([
          db.prepare('UPDATE credentials SET active = 1, token_hash = ?, revision = revision + 1, expires_at = 0 WHERE subject = ?').bind(nextHash, body.subject),
          db.prepare('INSERT INTO audit (utc, subject, action) VALUES (?, ?, ?)').bind(now, auth.subject, `ROTATE:${body.subject}`)
        ]);
        return jsonResp(200, { subject: body.subject, active: true, revision: row.revision + 1, device_token: nextToken });
      }

      // Ingesta de eventos y estado desde los food trucks (DEVICE)
      if (method === 'POST' && (path === '/api/event' || path === '/api/status')) {
        const auth = await requireAuth(request, db, 'DEVICE');
        if (auth.error) return auth.error;
        const device = await db.prepare('SELECT * FROM devices WHERE label = ?').bind(auth.subject).first();
        if (!device) return jsonResp(401, { code: 'UNKNOWN_DEVICE' });
        const body = await readJson(request, 65536);

        if (path === '/api/status') {
          assertFields(body, 'pending failed highwater sales_total sales_count');
          for (const k of ['pending', 'failed', 'highwater', 'sales_count']) assertInteger(body[k], 0, 2 ** 31 - 1);
          assertInteger(body.sales_total, 0, Number.MAX_SAFE_INTEGER);
          const seqRow = await db.prepare('SELECT COALESCE(MAX(sequence), 0) AS m FROM events WHERE device_id = ?').bind(device.device_id).first();
          const stmts = [];
          if (body.highwater < (seqRow?.m || 0) || (device.highwater !== null && body.highwater < device.highwater)) {
            stmts.push(db.prepare("INSERT INTO errors (utc, subject, code) VALUES (?, ?, 'SEQUENCE_ROLLBACK')").bind(utcNow(), auth.subject));
          }
          stmts.push(
            db.prepare('UPDATE devices SET pending = ?, failed = ?, highwater = ?, source_sales_total = ?, source_sales_count = ?, pending_at = ? WHERE label = ?')
              .bind(body.pending, body.failed, body.highwater, body.sales_total, body.sales_count, utcNow(), auth.subject)
          );
          await db.batch(stmts);
          return jsonResp(200, { ok: true });
        }

        // POST /api/event
        try {
          const parsedPayload = await validateEvent(body, device);
          const old = await db.prepare('SELECT * FROM events WHERE event_id = ?').bind(body.event_id).first();
          let receipt;
          if (old) {
            for (const k of Object.keys(body)) {
              if (old[k] !== body[k]) throw new Error('CONFLICT');
            }
            receipt = old.receipt;
            await db.prepare('UPDATE devices SET last_success = ? WHERE label = ?').bind(utcNow(), auth.subject).run();
          } else {
            receipt = crypto.randomUUID();
            const now = utcNow();
            const cKey = claimKey(body, parsedPayload);
            await db.batch([
              db.prepare(
                `INSERT INTO events (event_id, device_id, sequence, truck_id, reference, type, schema_version, occurred_utc, payload, payload_hash, receipt, accepted_utc)
                 VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`
              ).bind(
                body.event_id, body.device_id, body.sequence, body.truck_id, body.reference,
                body.type, body.schema_version, body.occurred_utc, body.payload, body.payload_hash,
                receipt, now
              ),
              db.prepare('INSERT INTO entity_claims (truck_id, entity_key, event_id) VALUES (?, ?, ?)').bind(body.truck_id, cKey, body.event_id),
              db.prepare("INSERT INTO audit (utc, subject, action) VALUES (?, ?, 'ACCEPT')").bind(now, auth.subject),
              db.prepare('UPDATE devices SET last_success = ? WHERE label = ?').bind(now, auth.subject)
            ]);
          }
          return jsonResp(200, { event_id: body.event_id, payload_hash: body.payload_hash, receipt });
        } catch (err) {
          await db.prepare("INSERT INTO errors (utc, subject, code) VALUES (?, ?, 'REJECTED_CONFLICT_OR_SCHEMA')").bind(utcNow(), auth.subject).run();
          return jsonResp(409, { code: 'REVIEW_REQUIRED' });
        }
      }

      return jsonResp(404, { code: 'NOT_FOUND' });
    } catch (err) {
      if (['PERIOD', 'TRUCK', 'DATE', 'FIELDS', 'INTEGER', 'UUID', 'CODE', 'TEXT', 'PAYLOAD_TOO_LARGE'].includes(err.message)) {
        return jsonResp(400, { code: 'INVALID_REQUEST' });
      }
      return jsonResp(503, { code: 'STORAGE_RETRY' });
    }
  }
};
