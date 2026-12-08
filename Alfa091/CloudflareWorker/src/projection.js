// Proyeccion por origen y resumen mensual IVA Chile (America/Santiago) para Cloudflare D1.
// Mantiene purchase_credit: null y approximate_due: null (NO DETERMINADO) sin inventar impuesto SII.

import { assertDateIso } from './contracts.js';

export function chileTodayIso() {
  return new Intl.DateTimeFormat('sv-SE', {
    timeZone: 'America/Santiago', year: 'numeric', month: '2-digit', day: '2-digit'
  }).format(new Date());
}

export function taxAwayFromZero(gross, rateBp = 1900) {
  if (gross <= 0 || rateBp <= 0) return 0;
  // Exact BigInt half-away-from-zero: round(gross * rateBp / (10000 + rateBp))
  const num = BigInt(gross) * BigInt(rateBp);
  const den = BigInt(10000 + rateBp);
  const q = num / den;
  const r = num % den;
  return Number(r * 2n >= den ? q + 1n : q);
}

function monthBounds(isoDay) {
  const [y, m] = isoDay.split('-').map(Number);
  const lastDay = new Date(Date.UTC(y, m, 0)).getUTCDate();
  return [
    `${y}-${String(m).padStart(2, '0')}-01`,
    `${y}-${String(m).padStart(2, '0')}-${String(lastDay).padStart(2, '0')}`
  ];
}

function locationComplete(t) {
  if ((t.business_status || 'ACTIVE') === 'INACTIVE') {
    return Boolean(t.stream_complete && !t.entity_conflicts && (t.failed || 0) === 0);
  }
  return Boolean(t.stream_complete && t.status === 'AL_DIA_SEGUN_ULTIMO_INFORME' && !t.entity_conflicts);
}

export async function buildReport(db, { from = null, to = null, truck = null, includeInactive = true } = {}) {
  const nowUtc = new Date().toISOString();
  const nowSec = Date.now() / 1000;

  const locRows = (await db.prepare(
    `SELECT l.truck_id, l.code, l.display_name, l.business_status, l.created_utc, l.updated_utc, l.status_changed_utc, l.revision,
            d.device_id, d.label, d.last_success, d.pending, d.pending_at, d.failed, d.highwater, d.source_sales_total, d.source_sales_count
     FROM locations l LEFT JOIN devices d ON d.truck_id = l.truck_id ORDER BY l.code`
  ).all()).results || [];

  const credRows = (await db.prepare(`SELECT subject, active, expires_at FROM credentials WHERE role='DEVICE'`).all()).results || [];
  const credBySub = Object.fromEntries(credRows.map(c => [c.subject, c]));

  const errRows = (await db.prepare(`SELECT utc, subject, code FROM errors ORDER BY id DESC LIMIT 100`).all()).results || [];

  const result = {
    as_of_utc: nowUtc,
    realtime: false,
    sales: 0,
    total: 0,
    taxable: 0,
    exempt: 0,
    non_taxable: 0,
    unknown: 0,
    estimated_vat: 0,
    trucks: [],
    errors: errRows,
    payments: { cash: 0, card: 0, transfer: 0, unspecified: 0 },
    card_breakdown: { debit: 0, credit: 0, unsplit: 0 }
  };

  const eventsByDevice = new Map();

  for (const row of locRows) {
    const devId = row.device_id;
    const evRows = devId
      ? ((await db.prepare(`SELECT * FROM events WHERE device_id = ? ORDER BY sequence`).bind(devId).all()).results || [])
      : [];
    if (devId) eventsByDevice.set(devId, evRows);

    const voidedIds = new Set();
    for (const ev of evRows) {
      if (ev.type === 'SALE_VOIDED') voidedIds.add(JSON.parse(ev.payload).sale_id);
    }

    let salesCount = 0, totalGross = 0, taxable = 0, exempt = 0, nonTaxable = 0, unknown = 0, estVat = 0;
    const payments = { cash: 0, card: 0, transfer: 0, unspecified: 0 };
    const cardBreakdown = { debit: 0, credit: 0, unsplit: 0 };
    const products = new Map();
    const stock = new Map();
    const shifts = new Map();
    const salesMap = new Map();
    const purchases = new Map();
    let purchaseConflicts = 0;

    for (const ev of evRows) {
      const p = JSON.parse(ev.payload);
      const kind = ev.type;
      if (kind === 'SALE_CONFIRMED') {
        salesMap.set(ev.reference, p);
        const pay = p.payment;
        if (pay) {
          let sh = shifts.get(pay.shift_id);
          if (!sh) {
            sh = { shift_id: pay.shift_id, paid_sales: 0, gross: 0, cash: 0, card: 0, debit: 0, credit: 0, card_unsplit: 0, transfer: 0, entries: 0, exits: 0 };
            shifts.set(pay.shift_id, sh);
          }
          sh.paid_sales += 1;
          sh.gross += p.total;
          sh.cash += pay.cash; sh.card += pay.card; sh.transfer += pay.transfer;
          payments.cash += pay.cash; payments.card += pay.card; payments.transfer += pay.transfer;
          if (typeof pay.debit === 'number') {
            sh.debit += pay.debit; sh.credit += pay.credit;
            cardBreakdown.debit += pay.debit; cardBreakdown.credit += pay.credit;
          } else {
            sh.card_unsplit += pay.card;
            cardBreakdown.unsplit += pay.card;
          }
        } else {
          payments.unspecified += p.total;
        }
        if (!voidedIds.has(ev.reference)) {
          salesCount += 1;
          totalGross += p.total;
          const groups = new Map();
          for (const line of p.lines) {
            const g = line.price * line.quantity;
            if (line.treatment === 'AFECTA') {
              taxable += g;
              groups.set(line.rate_bp, (groups.get(line.rate_bp) || 0) + g);
            } else if (line.treatment === 'EXENTA') exempt += g;
            else if (line.treatment === 'NO_AFECTA') nonTaxable += g;
            else unknown += g;
          }
          for (const [rateBp, grpGross] of groups.entries()) estVat += taxAwayFromZero(grpGross, rateBp);
        }
      } else if (kind === 'PRODUCT_SNAPSHOT') {
        products.set(p.product_id, { ...p, source_sequence: ev.sequence });
      } else if (kind === 'STOCK_MOVEMENT') {
        let item = stock.get(p.product_id);
        if (!item) {
          item = { product_id: p.product_id, code: p.code, received_delta: 0, chain_valid: true, initialized: false, movements: 0 };
          stock.set(p.product_id, item);
        }
        if (p.kind === 'INIT') {
          item.chain_valid = item.chain_valid && !item.initialized && item.movements === 0;
          item.initialized = true;
        }
        item.received_delta += p.delta;
        item.movements += 1;
        item.chain_valid = item.chain_valid && item.initialized && item.received_delta === p.balance;
      } else if (kind.startsWith('CASH_')) {
        let sh = shifts.get(p.shift_id);
        if (!sh) {
          sh = { shift_id: p.shift_id, paid_sales: 0, gross: 0, cash: 0, card: 0, debit: 0, credit: 0, card_unsplit: 0, transfer: 0, entries: 0, exits: 0 };
          shifts.set(p.shift_id, sh);
        }
        if (kind === 'CASH_OPEN') sh.opening = p.opening;
        else if (kind === 'CASH_CLOSE') sh.closure = p;
        else if (p.kind === 'IN') sh.entries += p.amount;
        else sh.exits += p.amount;
      } else if (kind === 'PURCHASE_RECORDED') {
        purchases.set(p.purchase_id, { ...p, revision: 1, source_sequence: ev.sequence });
      } else if (kind === 'PURCHASE_REVIEWED') {
        const ex = purchases.get(p.purchase_id);
        if (!ex || ex.review_status === 'ANULADO' || p.revision <= ex.revision) purchaseConflicts += 1;
        else {
          ex.review_status = p.review_status;
          ex.evidence_ref = p.evidence_ref;
          ex.revision = p.revision;
          ex.reviewed_by = p.actor;
          ex.review_note = p.note;
        }
      } else if (kind === 'PURCHASE_VOIDED') {
        const ex = purchases.get(p.purchase_id);
        if (!ex || ex.review_status === 'ANULADO' || p.revision <= ex.revision) purchaseConflicts += 1;
        else {
          ex.review_status = 'ANULADO';
          ex.revision = p.revision;
          ex.void_reason = p.reason;
          ex.reviewed_by = p.actor;
        }
      }
    }

    for (const ev of evRows) {
      if (ev.type !== 'STOCK_MOVEMENT') continue;
      const p = JSON.parse(ev.payload);
      if (p.kind === 'SALE' || p.kind === 'VOID_RETURN') {
        const sale = salesMap.get(p.sale_id);
        const line = sale && p.position < sale.lines.length ? sale.lines[p.position] : null;
        const expectedDelta = p.kind === 'SALE' ? -line?.quantity : line?.quantity;
        const item = stock.get(p.product_id);
        if (item) item.chain_valid = item.chain_valid && Boolean(line && line.code === p.code && expectedDelta === p.delta);
      }
    }

    const sequences = evRows.map(r => r.sequence);
    const maximum = sequences.length ? Math.max(...sequences) : 0;
    const highwater = row.highwater;
    const ceiling = Math.max(maximum, highwater || 0);
    const sequenceGaps = ceiling - evRows.length;
    const salesReconciled = highwater !== null && highwater !== undefined &&
      row.source_sales_total === totalGross && row.source_sales_count === salesCount;
    const streamComplete = highwater !== null && highwater !== undefined &&
      highwater === maximum && salesReconciled && sequenceGaps === 0 &&
      row.pending === 0 && (row.failed || 0) === 0;

    const age = row.pending_at ? Math.max(0, (Date.now() - Date.parse(row.pending_at)) / 1000) : null;
    let status = age === null ? 'SIN_PRIMERA_RECEPCION'
      : age > 120 ? 'INFORMACION_ANTIGUA'
      : (row.failed || 0) ? 'REQUIERE_REVISION'
      : !streamComplete ? 'PENDIENTES_O_PARCIAL'
      : 'AL_DIA_SEGUN_ULTIMO_INFORME';

    const cred = credBySub[row.code];
    const credState = !cred || !cred.active ? 'REVOCADA'
      : (cred.expires_at > 0 && cred.expires_at <= nowSec) ? 'VENCIDA' : 'VIGENTE';
    if (credState !== 'VIGENTE') status = 'CREDENCIAL_' + credState;

    for (const item of stock.values()) {
      const prod = products.get(item.product_id);
      item.chain_valid = item.chain_valid && Boolean(prod && prod.code === item.code);
      item.verified = Boolean(streamComplete && item.chain_valid);
      item.quantity = item.verified ? item.received_delta : null;
    }

    for (const sh of shifts.values()) {
      const cl = sh.closure;
      sh.reconciled = Boolean(cl && streamComplete && sh.opening === cl.opening && sh.paid_sales === cl.sales &&
        ['gross', 'cash', 'card', 'transfer', 'entries', 'exits'].every(k => sh[k] === cl[k]));
      sh.state = sh.reconciled ? 'CERRADO_CONCILIADO' : cl ? 'CORTE_PARCIAL_O_DIFERENCIA' : 'ABIERTO_SEGUN_DATOS_RECIBIDOS';
    }

    const entityConflicts = streamComplete
      ? ([...stock.values()].filter(x => !x.chain_valid).length +
         [...shifts.values()].filter(x => x.closure && !x.reconciled).length +
         purchaseConflicts)
      : 0;
    if (entityConflicts) status = 'DISCREPANCIA_ENTIDADES';

    const truckObj = {
      truck_id: row.truck_id,
      device_id: devId,
      label: row.code,
      display_name: row.display_name,
      business_status: row.business_status || 'ACTIVE',
      created_utc: row.created_utc,
      updated_utc: row.updated_utc,
      status_changed_utc: row.status_changed_utc,
      revision: row.revision,
      last_success: row.last_success,
      pending: row.pending,
      pending_at: row.pending_at,
      failed: row.failed,
      highwater,
      source_sales_total: row.source_sales_total,
      source_sales_count: row.source_sales_count,
      received_events: evRows.length,
      sequence_gaps: sequenceGaps,
      sales_reconciled: salesReconciled,
      stream_complete: streamComplete,
      first_sync_received: row.pending_at !== null && row.pending_at !== undefined,
      status,
      credential_state: credState,
      status_age_seconds: age === null ? null : Math.floor(age),
      sales: salesCount,
      total: totalGross,
      taxable, exempt, non_taxable: nonTaxable, unknown, estimated_vat: estVat,
      payments,
      card_breakdown: cardBreakdown,
      inventory: [...stock.values()],
      shifts: [...shifts.values()],
      products: [...products.values()],
      purchases: [...purchases.values()],
      entity_conflicts: entityConflicts
    };

    result.trucks.push(truckObj);
    result.sales += salesCount;
    result.total += totalGross;
    result.taxable += taxable;
    result.exempt += exempt;
    result.non_taxable += nonTaxable;
    result.unknown += unknown;
    result.estimated_vat += estVat;
    for (const k of Object.keys(result.payments)) result.payments[k] += payments[k];
    for (const k of Object.keys(result.card_breakdown)) result.card_breakdown[k] += cardBreakdown[k];
  }

  result.entities = {
    sales: 'v1/v2',
    payments: 'venta v2; desglose debito/credito opcional; null/v1 sin especificar',
    inventory: 'movimientos por origen, saldo solo si cadena completa',
    cash: 'aperturas/movimientos/cortes por origen',
    catalog: 'snapshot por origen; sin autoridad global ni descarga',
    purchases: 'compras de laboratorio por origen; respaldo sin validez SII',
    locations: 'registro dinamico de locales con estado de negocio separado de sincronizacion y credenciales'
  };

  result.vat_summary = summarizeMonthly(result, eventsByDevice, { from, to, truck, includeInactive });
  return result;
}

function summarizeMonthly(report, eventsByDevice, { from, to, truck, includeInactive }) {
  const today = chileTodayIso();
  const [defStart, defEnd] = monthBounds(today);
  const startIso = from || defStart;
  const endIso = to || defEnd;
  const sDate = assertDateIso(startIso);
  const eDate = assertDateIso(endIso);
  if (sDate.getUTCFullYear() < 2000 || eDate.getUTCFullYear() > 2099 || eDate < sDate || (eDate - sDate) / 86400000 > 3660) {
    throw new Error('PERIOD');
  }

  const byCode = Object.fromEntries(report.trucks.map(t => [t.label, t]));
  if (truck && !byCode[truck]) throw new Error('TRUCK');

  const selected = truck
    ? [byCode[truck]]
    : (includeInactive ? report.trucks : report.trucks.filter(t => t.business_status !== 'INACTIVE'));

  const activeCount = report.trucks.filter(t => t.business_status !== 'INACTIVE').length;
  const inactiveCount = report.trucks.length - activeCount;
  const excludedInactive = (!truck && !includeInactive)
    ? report.trucks.filter(t => t.business_status === 'INACTIVE').map(t => t.label) : [];
  const includedInactive = selected.filter(t => t.business_status === 'INACTIVE').map(t => t.label);
  const pendingFirstSync = selected.filter(t => !t.first_sync_received).map(t => t.label);

  let scopeText;
  if (truck) {
    const loc = byCode[truck];
    const lbl = loc.business_status === 'INACTIVE' ? 'INACTIVO' : 'ACTIVO';
    scopeText = `${loc.display_name || loc.label} (${loc.label}, ${lbl}): operaciones recibidas`;
  } else {
    const parts = [`${selected.length} de ${report.trucks.length} locales registrados (${activeCount} activos, ${inactiveCount} inactivos)`];
    if (excludedInactive.length) parts.push(`inactivos excluidos: ${excludedInactive.join(', ')}`);
    else if (includedInactive.length) parts.push(`incluye historia de inactivos: ${includedInactive.join(', ')}`);
    scopeText = parts.join('; ') + ': operaciones recibidas';
  }

  const endLastDay = new Date(Date.UTC(eDate.getUTCFullYear(), eDate.getUTCMonth() + 1, 0)).getUTCDate();
  const fullMonths = sDate.getUTCDate() === 1 && eDate.getUTCDate() === endLastDay;
  const pStart = fullMonths ? startIso.slice(0, 7) : startIso;
  const pEnd = fullMonths ? endIso.slice(0, 7) : endIso;

  const summary = {
    start: startIso,
    end: endIso,
    generated_utc: report.as_of_utc,
    scope: scopeText,
    registered_count: report.trucks.length,
    active_count: activeCount,
    inactive_count: inactiveCount,
    included_count: selected.length,
    include_inactive: Boolean(includeInactive),
    included_locations: selected.map(t => ({
      code: t.label, display_name: t.display_name || t.label, business_status: t.business_status,
      status: t.status, credential_state: t.credential_state, last_success: t.last_success,
      first_sync_received: Boolean(t.first_sync_received)
    })),
    excluded_inactive_locations: excludedInactive,
    pending_first_sync: pendingFirstSync,
    inactive_policy_note: 'Inclusion de locales inactivos configurable; politica predeterminada pendiente de validacion con Don Marco. Historia conservada.',
    sales: 0, total: 0, voided_sales: 0, voided_gross: 0,
    taxable: 0, exempt: 0, non_taxable: 0, unknown: 0,
    known_vat: 0, hypothetical_unknown_19: 0,
    purchase_credit: null,
    approximate_due: null,
    reserve: null,
    regime: 'SIN_VALIDAR',
    realtime: false,
    daily: {}, monthly: {}, by_truck: {},
    payments: { cash: 0, card: 0, transfer: 0, unreported: 0 },
    card_breakdown: { debit: 0, credit: 0, unsplit: 0 },
    purchases_lab: {
      total_documents: 0, validated_count: 0, pending_count: 0,
      rejected_count: 0, voided_count: 0, total_gross: 0,
      validated_lab_credit: 0, pending_vat: 0,
      note: 'Compras de laboratorio sincronizadas desde POS; respaldo referencial sin validacion SII.'
    }
  };

  for (const t of selected) {
    const evRows = eventsByDevice.get(t.device_id) || [];
    const voidedIds = new Set();
    for (const ev of evRows) {
      if (ev.type === 'SALE_VOIDED') voidedIds.add(JSON.parse(ev.payload).sale_id);
    }
    for (const ev of evRows) {
      if (ev.type !== 'SALE_CONFIRMED') continue;
      const p = JSON.parse(ev.payload);
      if (p.business_date < startIso || p.business_date > endIso) continue;
      if (voidedIds.has(ev.reference)) {
        summary.voided_sales += 1;
        summary.voided_gross += p.total;
        continue;
      }
      summary.total += p.total;
      summary.sales += 1;
      summary.daily[p.business_date] = (summary.daily[p.business_date] || 0) + p.total;
      const mon = p.business_date.slice(0, 7);
      summary.monthly[mon] = (summary.monthly[mon] || 0) + p.total;
      summary.by_truck[t.label] = (summary.by_truck[t.label] || 0) + p.total;
      if (p.payment) {
        const pay = p.payment;
        summary.payments.cash += pay.cash;
        summary.payments.card += pay.card;
        summary.payments.transfer += pay.transfer;
        if (typeof pay.debit === 'number') {
          summary.card_breakdown.debit += pay.debit;
          summary.card_breakdown.credit += pay.credit;
        } else {
          summary.card_breakdown.unsplit += pay.card;
        }
      } else {
        summary.payments.unreported += p.total;
      }
      const groups = new Map();
      let unk = 0;
      for (const line of p.lines) {
        const g = line.price * line.quantity;
        if (line.treatment === 'AFECTA') {
          summary.taxable += g;
          groups.set(line.rate_bp, (groups.get(line.rate_bp) || 0) + g);
        } else if (line.treatment === 'EXENTA') summary.exempt += g;
        else if (line.treatment === 'NO_AFECTA') summary.non_taxable += g;
        else { summary.unknown += g; unk += g; }
      }
      for (const [rateBp, grpGross] of groups.entries()) summary.known_vat += taxAwayFromZero(grpGross, rateBp);
      summary.hypothetical_unknown_19 += taxAwayFromZero(unk, 1900);
    }

    for (const doc of (t.purchases || [])) {
      const kDate = fullMonths ? doc.tax_period : doc.issue_date;
      if (kDate < pStart || kDate > pEnd) continue;
      const pl = summary.purchases_lab;
      const st = doc.review_status || 'REGISTRADO';
      if (st === 'ANULADO') { pl.voided_count += 1; continue; }
      pl.total_documents += 1;
      pl.total_gross += doc.total;
      if (st === 'VALIDADO_CON_RESPALDO') {
        pl.validated_count += 1;
        if (doc.vat > 0 && ['FACTURA_AFECTA', 'NOTA_DEBITO', 'NOTA_CREDITO'].includes(doc.doc_type)) {
          pl.validated_lab_credit += doc.doc_type === 'NOTA_CREDITO' ? -doc.vat : doc.vat;
        }
      } else if (st === 'RECHAZADO') pl.rejected_count += 1;
      else { pl.pending_count += 1; pl.pending_vat += doc.vat; }
    }
  }

  summary.sync_complete = selected.length > 0 && selected.every(locationComplete);
  summary.incomplete = !summary.sync_complete || summary.unknown > 0;
  if (!summary.incomplete) summary.reserve = summary.known_vat;

  const w = [];
  if (summary.incomplete) w.push('Estimacion incompleta.');
  if (summary.unknown) w.push('Faltan ventas por clasificar.');
  if (summary.voided_sales) w.push(`Ventas anuladas excluidas del total: ${summary.voided_sales} ($${summary.voided_gross.toLocaleString('es-CL')} CLP; historia conservada).`);
  if (pendingFirstSync.length) w.push('Local(es) registrado(s) pendiente(s) de primera sincronizacion: ' + pendingFirstSync.join(', ') + '.');
  if (!summary.sync_complete) w.push('Uno o mas locales del alcance aun no han enviado sus ultimas operaciones o la informacion es antigua.');
  if (excludedInactive.length) w.push('Local(es) inactivo(s) excluido(s) de este total (ventas historicas conservadas): ' + excludedInactive.join(', ') + '.');
  else if (includedInactive.length) w.push('Este total incluye ventas historicas de local(es) inactivo(s): ' + includedInactive.join(', ') + '.');
  w.push('Compras y antecedentes tributarios sin validar: IVA a pagar no determinado. Reserva orientativa, no monto definitivo del SII.');
  summary.warning = w.join(' ');
  return summary;
}

export function csvSummary(vat) {
  const esc = v => {
    const s = v === null || v === undefined ? 'NO DETERMINADO'
      : typeof v === 'object' ? JSON.stringify(v) : String(v);
    return '"' + s.replace(/"/g, '""') + '"';
  };
  const lines = ['Campo;Valor'];
  for (const [k, v] of Object.entries(vat)) lines.push(`${esc(k)};${esc(v)}`);
  return '\ufeff' + lines.join('\r\n') + '\r\n';
}
