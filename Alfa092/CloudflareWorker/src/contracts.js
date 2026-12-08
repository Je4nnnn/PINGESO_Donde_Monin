// Contratos estrictos de eventos DONDE MONIN (ALFA 0.9.2) — compatible con Cloudflare Workers y Node ESM.

export const EVENT_FIELDS = new Set([
  'event_id', 'device_id', 'sequence', 'truck_id', 'reference',
  'type', 'schema_version', 'occurred_utc', 'payload', 'payload_hash'
]);

export const LIMIT = 10 ** 12;
const UUID_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
const ZERO_UUID = '00000000-0000-0000-0000-000000000000';
const DATE_RE = /^\d{4}-\d{2}-\d{2}$/;
const PERIOD_RE = /^\d{4}-\d{2}$/;
const CODE_RE = /^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$/;

export function isPlainObject(v) {
  return v !== null && typeof v === 'object' && !Array.isArray(v);
}

export function assertFields(value, expected) {
  if (!isPlainObject(value)) throw new Error('FIELDS');
  const keys = Object.keys(value);
  const exp = expected instanceof Set ? expected : new Set(expected.split(' ').filter(Boolean));
  if (keys.length !== exp.size || !keys.every(k => exp.has(k))) throw new Error('FIELDS');
}

export function assertInteger(value, low = 0, high = LIMIT) {
  if (typeof value !== 'number' || !Number.isInteger(value) || value < low || value > high) {
    throw new Error('INTEGER');
  }
}

export function assertUuid(value) {
  if (typeof value !== 'string' || !UUID_RE.test(value) || value === ZERO_UUID) {
    throw new Error('UUID');
  }
}

export function assertCode(value) {
  if (typeof value !== 'string' || !CODE_RE.test(value)) throw new Error('CODE');
}

export function assertText(value, size) {
  if (typeof value !== 'string' || value.length < 1 || value.length > size || !value.trim() || value.includes('\0')) {
    throw new Error('TEXT');
  }
}

export function assertOptionalText(value, size) {
  if (typeof value !== 'string' || value.length > size || value.includes('\0')) {
    throw new Error('TEXT');
  }
}

export function assertDateIso(value) {
  if (typeof value !== 'string' || !DATE_RE.test(value)) throw new Error('DATE');
  const [y, m, d] = value.split('-').map(Number);
  const dt = new Date(Date.UTC(y, m - 1, d));
  if (dt.getUTCFullYear() !== y || dt.getUTCMonth() + 1 !== m || dt.getUTCDate() !== d) throw new Error('DATE');
  return dt;
}

export function assertPeriodIso(value) {
  if (typeof value !== 'string' || !PERIOD_RE.test(value)) throw new Error('PERIOD');
  const [y, m] = value.split('-').map(Number);
  if (y < 2000 || y > 2099 || m < 1 || m > 12) throw new Error('PERIOD');
}

export async function sha256Hex(text) {
  const bytes = new TextEncoder().encode(text);
  const buf = await crypto.subtle.digest('SHA-256', bytes);
  return Array.from(new Uint8Array(buf), b => b.toString(16).padStart(2, '0')).join('');
}

function assertTax(p) {
  if (!['AFECTA', 'EXENTA', 'NO_AFECTA', 'SIN_CLASIFICAR'].includes(p.treatment)) throw new Error('TREATMENT');
  assertInteger(p.rate_bp, 0, 10000);
  if (p.treatment !== 'AFECTA' && p.rate_bp !== 0) throw new Error('RATE');
}

function assertUtcStamp(iso) {
  assertText(iso, 40);
  if (!/(Z|[+-]00:00)$/.test(iso)) throw new Error('UTC');
  const t = Date.parse(iso);
  if (Number.isNaN(t)) throw new Error('UTC');
  return new Date(t);
}

function validateSale(p, e, stamp) {
  const exp = e.schema_version === 2
    ? 'total lines business_date zone payment'
    : 'total lines business_date zone';
  assertFields(p, exp);
  if (!Array.isArray(p.lines) || p.lines.length < 1 || p.lines.length > 100) throw new Error('LINES');
  assertInteger(p.total, 1);
  let total = 0;
  for (const line of p.lines) {
    assertFields(line, 'code price quantity treatment rate_bp');
    assertText(line.code, 40);
    assertInteger(line.price, 1, 10 ** 9);
    assertInteger(line.quantity, 1, 999);
    assertTax(line);
    total += line.price * line.quantity;
  }
  if (total !== p.total) throw new Error('TOTAL');
  const day = assertDateIso(p.business_date);
  const stampDay = new Date(Date.UTC(stamp.getUTCFullYear(), stamp.getUTCMonth(), stamp.getUTCDate()));
  const diffDays = Math.abs(Math.round((day.getTime() - stampDay.getTime()) / 86400000));
  if (p.zone !== 'Pacific SA Standard Time' || diffDays > 1) throw new Error('BUSINESS_DATE');

  const payment = p.payment;
  if (payment !== undefined && payment !== null) {
    if (!isPlainObject(payment)) throw new Error('FIELDS');
    const keys = Object.keys(payment);
    const base = new Set(['shift_id', 'cash', 'card', 'transfer', 'received']);
    const ext = new Set(['shift_id', 'cash', 'card', 'transfer', 'received', 'debit', 'credit']);
    const matchBase = keys.length === base.size && keys.every(k => base.has(k));
    const matchExt = keys.length === ext.size && keys.every(k => ext.has(k));
    if (!matchBase && !matchExt) throw new Error('FIELDS');
    assertUuid(payment.shift_id);
    for (const k of ['cash', 'card', 'transfer', 'received']) assertInteger(payment[k]);
    if (payment.cash + payment.card + payment.transfer !== total ||
        payment.received < payment.cash ||
        (payment.cash === 0 && payment.received !== 0)) {
      throw new Error('PAYMENT');
    }
    if (matchExt) {
      assertInteger(payment.debit);
      assertInteger(payment.credit);
      if (payment.debit + payment.credit !== payment.card) throw new Error('PAYMENT_CARD_SPLIT');
    }
  }
}

export async function validateEvent(e, device) {
  if (!isPlainObject(e) || !device) throw new Error('ORIGIN');
  assertFields(e, EVENT_FIELDS);
  if (e.device_id !== device.device_id || e.truck_id !== device.truck_id) throw new Error('ORIGIN');
  for (const k of ['event_id', 'device_id', 'truck_id', 'reference']) assertUuid(e[k]);
  assertInteger(e.sequence, 1, Number.MAX_SAFE_INTEGER);
  assertInteger(e.schema_version, 1, 2);
  const stamp = assertUtcStamp(e.occurred_utc);
  if (typeof e.payload !== 'string' || new TextEncoder().encode(e.payload).length > 65536 || typeof e.payload_hash !== 'string') {
    throw new Error('HASH');
  }
  const actualHash = await sha256Hex(e.payload);
  if (actualHash !== e.payload_hash) throw new Error('HASH');

  let p;
  try { p = JSON.parse(e.payload); } catch { throw new Error('JSON'); }
  if (!isPlainObject(p)) throw new Error('FIELDS');

  if (e.type === 'SALE_CONFIRMED') {
    validateSale(p, e, stamp);
    return p;
  }
  if (e.schema_version !== 1) throw new Error('VERSION');

  if (e.type === 'PRODUCT_SNAPSHOT') {
    assertFields(p, 'product_id code name price revision active sale_type treatment rate_bp');
    assertUuid(p.product_id);
    assertText(p.code, 40); assertText(p.name, 120); assertText(p.sale_type, 80);
    assertInteger(p.price, 1, 10 ** 9); assertInteger(p.revision, 1, 2 ** 31 - 1);
    assertTax(p);
    if (typeof p.active !== 'boolean') throw new Error('ACTIVE');
  } else if (e.type === 'STOCK_MOVEMENT') {
    assertFields(p, 'movement_id local_id product_id code delta balance kind source_reference sale_id position');
    for (const k of ['movement_id', 'local_id', 'product_id', 'source_reference']) assertUuid(p[k]);
    if (p.movement_id !== e.reference || p.local_id !== e.truck_id) throw new Error('STOCK_ORIGIN');
    assertText(p.code, 40);
    assertInteger(p.delta, -LIMIT, LIMIT);
    assertInteger(p.balance, -LIMIT, LIMIT);
    if (!['INIT', 'IN', 'OUT', 'ADJUST', 'SALE', 'WASTE', 'VOID_RETURN'].includes(p.kind)) throw new Error('STOCK_KIND');
    if (p.kind === 'SALE') {
      assertUuid(p.sale_id); assertInteger(p.position, 0, 99);
      if (p.delta >= 0 || p.source_reference !== p.sale_id) throw new Error('STOCK_SALE');
    } else if (p.kind === 'VOID_RETURN') {
      assertUuid(p.sale_id); assertInteger(p.position, 0, 99);
      if (p.delta <= 0) throw new Error('STOCK_VOID_RETURN');
    } else if (p.sale_id !== '' || p.position !== -1) {
      throw new Error('STOCK_REFERENCE');
    }
    if (['IN', 'OUT', 'WASTE', 'ADJUST'].includes(p.kind)) {
      if (p.delta === 0 || (p.kind === 'IN' && p.delta < 0) || (['OUT', 'WASTE'].includes(p.kind) && p.delta > 0)) {
        throw new Error('STOCK_SIGN');
      }
    }
    if (p.kind === 'INIT' && p.delta < 0) throw new Error('STOCK_INIT');
  } else if (e.type === 'SALE_VOIDED') {
    assertFields(p, 'void_id sale_id reason restored_stock cash_compensation cash_amount');
    assertUuid(p.void_id); assertUuid(p.sale_id);
    if (p.void_id !== e.reference) throw new Error('VOID_REF');
    assertText(p.reason, 200);
    if (p.reason.trim().length < 3) throw new Error('VOID_REASON');
    if (typeof p.restored_stock !== 'boolean') throw new Error('VOID_STOCK');
    if (!['NONE', 'SHIFT_OPEN_OUT', 'SHIFT_CLOSED_MANUAL_ADJUSTMENT'].includes(p.cash_compensation)) throw new Error('VOID_CASH_COMP');
    assertInteger(p.cash_amount);
  } else if (e.type === 'CASH_OPEN') {
    assertFields(p, 'shift_id opening');
    assertUuid(p.shift_id); assertInteger(p.opening);
    if (p.shift_id !== e.reference) throw new Error('SHIFT');
  } else if (e.type === 'CASH_MOVEMENT') {
    assertFields(p, 'shift_id kind amount');
    assertUuid(p.shift_id); assertInteger(p.amount, 1);
    if (!['IN', 'OUT'].includes(p.kind)) throw new Error('CASH_KIND');
  } else if (e.type === 'CASH_CLOSE') {
    const base = new Set('shift_id opening gross sales cash card transfer entries exits expected counted difference'.split(' '));
    const ext = new Set([...base, 'debit', 'credit']);
    const keys = Object.keys(p);
    const matchBase = keys.length === base.size && keys.every(k => base.has(k));
    const matchExt = keys.length === ext.size && keys.every(k => ext.has(k));
    if (!matchBase && !matchExt) throw new Error('FIELDS');
    assertUuid(p.shift_id);
    for (const k of ['opening', 'counted']) assertInteger(p[k]);
    for (const k of ['gross', 'sales', 'cash', 'card', 'transfer', 'entries', 'exits']) assertInteger(p[k], 0, Number.MAX_SAFE_INTEGER);
    assertInteger(p.expected, -Number.MAX_SAFE_INTEGER, Number.MAX_SAFE_INTEGER);
    assertInteger(p.difference, -Number.MAX_SAFE_INTEGER, Number.MAX_SAFE_INTEGER);
    if (p.gross !== p.cash + p.card + p.transfer ||
        p.expected !== p.opening + p.cash + p.entries - p.exits ||
        p.difference !== p.counted - p.expected) {
      throw new Error('CLOSE_TOTAL');
    }
    if (matchExt) {
      assertInteger(p.debit, 0, Number.MAX_SAFE_INTEGER);
      assertInteger(p.credit, 0, Number.MAX_SAFE_INTEGER);
      if (p.debit + p.credit > p.card) throw new Error('CLOSE_CARD_SPLIT');
    }
  } else if (e.type === 'PURCHASE_RECORDED') {
    assertFields(p, 'purchase_id local_code supplier_id supplier_name doc_type folio issue_date tax_period net vat total evidence_ref review_status');
    assertUuid(p.purchase_id);
    if (p.purchase_id !== e.reference) throw new Error('PURCHASE_REF');
    assertText(p.local_code, 40); assertText(p.supplier_id, 40); assertText(p.supplier_name, 120); assertText(p.folio, 40);
    if (!['FACTURA_AFECTA', 'FACTURA_EXENTA', 'BOLETA', 'BOLETA_COMPRA', 'NOTA_CREDITO', 'NOTA_DEBITO', 'OTRO', 'OTRO_RESPALDO'].includes(p.doc_type)) {
      throw new Error('PURCHASE_DOCTYPE');
    }
    assertDateIso(p.issue_date); assertPeriodIso(p.tax_period);
    assertInteger(p.net); assertInteger(p.vat); assertInteger(p.total, 1);
    if (p.net + p.vat !== p.total) throw new Error('PURCHASE_TOTAL');
    assertOptionalText(p.evidence_ref, 200);
    if (p.review_status !== 'REGISTRADO') throw new Error('PURCHASE_STATUS');
  } else if (e.type === 'PURCHASE_REVIEWED') {
    assertFields(p, 'purchase_id revision review_status evidence_ref note actor');
    assertUuid(p.purchase_id); assertInteger(p.revision, 2, 2 ** 31 - 1);
    if (!['PENDIENTE', 'POTENCIAL', 'RECHAZADO', 'VALIDADO_CON_RESPALDO'].includes(p.review_status)) throw new Error('PURCHASE_STATUS');
    assertOptionalText(p.evidence_ref, 200);
    if (p.review_status === 'VALIDADO_CON_RESPALDO') assertText(p.evidence_ref, 200);
    assertText(p.note, 240); assertText(p.actor, 80);
  } else if (e.type === 'PURCHASE_VOIDED') {
    assertFields(p, 'purchase_id revision reason actor');
    assertUuid(p.purchase_id); assertInteger(p.revision, 2, 2 ** 31 - 1);
    assertText(p.reason, 240); assertText(p.actor, 80);
  } else {
    throw new Error('TYPE');
  }
  return p;
}

export function claimKey(e, parsedPayload) {
  const p = parsedPayload || JSON.parse(e.payload);
  if (e.type === 'CASH_CLOSE') return 'CLOSE:' + p.shift_id;
  if (e.type === 'SALE_VOIDED') return 'VOID:' + p.sale_id;
  if (e.type === 'PURCHASE_RECORDED') return 'PURCHASE:' + p.purchase_id;
  if (e.type === 'PURCHASE_REVIEWED') return 'PURCHASE_REV:' + p.purchase_id + ':' + p.revision;
  if (e.type === 'PURCHASE_VOIDED') return 'PURCHASE_VOID:' + p.purchase_id;
  if (e.type === 'STOCK_MOVEMENT' && p.kind === 'INIT') return 'INIT:' + p.product_id;
  if (e.type === 'STOCK_MOVEMENT' && p.kind === 'SALE') return 'STOCKSALE:' + p.sale_id + ':' + p.position;
  if (e.type === 'PRODUCT_SNAPSHOT') return 'PRODUCT:' + p.product_id + ':' + p.revision;
  return e.type + ':' + e.reference;
}
