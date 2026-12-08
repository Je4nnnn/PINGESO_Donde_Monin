"""Resumen de lectura con cardinalidad variable. Compras/regimen real no validados: pago y credito siempre null."""
import calendar
import ctypes
from datetime import datetime, date, timezone
from decimal import Decimal, ROUND_HALF_UP
import json
from functools import lru_cache


class SystemTime(ctypes.Structure):
    _fields_ = [(name, ctypes.c_ushort) for name in ('year', 'month', 'weekday', 'day', 'hour', 'minute', 'second', 'millisecond')]


class DynamicZone(ctypes.Structure):
    _fields_ = [('bias', ctypes.c_long), ('standard_name', ctypes.c_wchar * 32), ('standard_date', SystemTime), ('standard_bias', ctypes.c_long), ('daylight_name', ctypes.c_wchar * 32), ('daylight_date', SystemTime), ('daylight_bias', ctypes.c_long), ('key', ctypes.c_wchar * 128), ('disabled', ctypes.c_ubyte)]


@lru_cache(maxsize=1)
def chile_zone():
    kernel = ctypes.WinDLL('kernel32', use_last_error=True)
    advapi = ctypes.WinDLL('advapi32', use_last_error=True)
    zone = DynamicZone()
    advapi.EnumDynamicTimeZoneInformation.argtypes = [ctypes.c_ulong, ctypes.POINTER(DynamicZone)]
    kernel.SystemTimeToTzSpecificLocalTimeEx.argtypes = [ctypes.POINTER(DynamicZone), ctypes.POINTER(SystemTime), ctypes.POINTER(SystemTime)]
    for i in range(256):
        rc = advapi.EnumDynamicTimeZoneInformation(i, ctypes.byref(zone))
        if rc != 0:
            break
        if zone.key == 'Pacific SA Standard Time':
            return zone
    raise ValueError('CHILE_ZONE_UNAVAILABLE')


def chile_today():
    try:
        from zoneinfo import ZoneInfo
        return datetime.now(ZoneInfo('America/Santiago')).date()
    except Exception:
        pass
    zone = chile_zone()
    kernel = ctypes.WinDLL('kernel32', use_last_error=True)
    kernel.SystemTimeToTzSpecificLocalTimeEx.argtypes = [ctypes.POINTER(DynamicZone), ctypes.POINTER(SystemTime), ctypes.POINTER(SystemTime)]
    now = datetime.now(timezone.utc)
    utc = SystemTime(now.year, now.month, 0, now.day, now.hour, now.minute, now.second, 0)
    local = SystemTime()
    if not kernel.SystemTimeToTzSpecificLocalTimeEx(ctypes.byref(zone), ctypes.byref(utc), ctypes.byref(local)):
        raise ValueError('CHILE_CLOCK')
    return date(local.year, local.month, local.day)


def tax(gross, rate=1900):
    return int((Decimal(gross) * rate / Decimal(10000 + rate)).quantize(Decimal(1), rounding=ROUND_HALF_UP))


def _location_complete(t):
    if t.get('business_status', 'ACTIVE') == 'INACTIVE':
        return bool(t['stream_complete'] and not t['entity_conflicts'] and t.get('failed', 0) == 0)
    return bool(t['stream_complete'] and t['status'] == 'AL_DIA_SEGUN_ULTIMO_INFORME' and not t['entity_conflicts'])


def summarize(db, report, start=None, end=None, truck=None, include_inactive=True):
    today = chile_today()
    start = date.fromisoformat(start) if start else today.replace(day=1)
    end = date.fromisoformat(end) if end else today.replace(day=calendar.monthrange(today.year, today.month)[1])
    if start.year < 2000 or end.year > 2099 or end < start or (end - start).days > 3660:
        raise ValueError('PERIOD')

    registered = report['trucks']
    registered_by_code = {t['label']: t for t in registered}
    if truck is not None and truck not in registered_by_code:
        raise ValueError('TRUCK')

    if truck:
        selected = [registered_by_code[truck]]
    elif include_inactive:
        selected = list(registered)
    else:
        selected = [t for t in registered if t.get('business_status', 'ACTIVE') == 'ACTIVE']

    selected_codes = {t['label'] for t in selected}
    excluded_inactive = [t['label'] for t in registered if t.get('business_status') == 'INACTIVE' and t['label'] not in selected_codes]
    included_inactive = [t['label'] for t in selected if t.get('business_status') == 'INACTIVE']
    pending_first_sync = [t['label'] for t in selected if not t.get('first_sync_received', False)]
    active_count = sum(1 for t in registered if t.get('business_status', 'ACTIVE') == 'ACTIVE')
    inactive_count = len(registered) - active_count

    if truck:
        loc = selected[0]
        state_lbl = 'INACTIVO' if loc.get('business_status') == 'INACTIVE' else 'ACTIVO'
        scope_text = f"{loc.get('display_name', loc['label'])} ({loc['label']}, {state_lbl}): operaciones recibidas"
    else:
        parts = [f"{len(selected)} de {len(registered)} locales registrados ({active_count} activos, {inactive_count} inactivos)"]
        if excluded_inactive:
            parts.append(f"inactivos excluidos: {', '.join(excluded_inactive)}")
        elif included_inactive:
            parts.append(f"incluye historia de inactivos: {', '.join(included_inactive)}")
        scope_text = '; '.join(parts) + ': operaciones recibidas'

    result = dict(
        start=start.isoformat(),
        end=end.isoformat(),
        generated_utc=report['as_of_utc'],
        scope=scope_text,
        registered_count=len(registered),
        active_count=active_count,
        inactive_count=inactive_count,
        included_count=len(selected),
        include_inactive=bool(include_inactive),
        included_locations=[
            {
                'code': t['label'],
                'display_name': t.get('display_name', t['label']),
                'business_status': t.get('business_status', 'ACTIVE'),
                'status': t['status'],
                'credential_state': t.get('credential_state'),
                'last_success': t.get('last_success'),
                'first_sync_received': bool(t.get('first_sync_received', False))
            }
            for t in selected
        ],
        excluded_inactive_locations=excluded_inactive,
        pending_first_sync=pending_first_sync,
        inactive_policy_note='Inclusión de locales inactivos configurable; política predeterminada pendiente de validación con Don Marco. Historia conservada.',
        sales=0,
        total=0,
        voided_sales=0,
        voided_gross=0,
        taxable=0,
        exempt=0,
        non_taxable=0,
        unknown=0,
        known_vat=0,
        hypothetical_unknown_19=0,
        purchase_credit=None,
        approximate_due=None,
        reserve=None,
        regime='SIN_VALIDAR',
        realtime=False
    )
    result.update(
        daily={}, monthly={}, by_truck={},
        payments={'cash': 0, 'card': 0, 'transfer': 0, 'unreported': 0},
        card_breakdown={'debit': 0, 'credit': 0, 'unsplit': 0},
        purchases_lab={
            'total_documents': 0, 'validated_count': 0, 'pending_count': 0,
            'rejected_count': 0, 'voided_count': 0, 'total_gross': 0,
            'validated_lab_credit': 0, 'pending_vat': 0,
            'note': 'Compras de laboratorio sincronizadas desde POS; respaldo referencial sin validacion SII.'
        }
    )

    full_months = start.day == 1 and end.day == calendar.monthrange(end.year, end.month)[1]
    p_start = start.strftime('%Y-%m') if full_months else start.isoformat()
    p_end = end.strftime('%Y-%m') if full_months else end.isoformat()

    for t in selected:
        voided_ids = {
            json.loads(vr['payload'])['sale_id']
            for vr in db.execute("SELECT payload FROM events WHERE type='SALE_VOIDED' AND device_id=?", (t['device_id'],))
        }
        for row in db.execute("SELECT reference, payload FROM events WHERE type='SALE_CONFIRMED' AND device_id=?", (t['device_id'],)):
            p = json.loads(row['payload'])
            if not start.isoformat() <= p['business_date'] <= end.isoformat():
                continue
            if row['reference'] in voided_ids:
                result['voided_sales'] += 1
                result['voided_gross'] += p['total']
                continue
            result['total'] += p['total']
            result['sales'] += 1
            groups = {}
            unknown = 0
            for field, key in (('daily', p['business_date']), ('monthly', p['business_date'][:7]), ('by_truck', t['label'])):
                result[field][key] = result[field].get(key, 0) + p['total']
            if p.get('payment'):
                pay = p['payment']
                for key in ('cash', 'card', 'transfer'):
                    result['payments'][key] += pay[key]
                if 'debit' in pay:
                    result['card_breakdown']['debit'] += pay['debit']
                    result['card_breakdown']['credit'] += pay['credit']
                else:
                    result['card_breakdown']['unsplit'] += pay['card']
            else:
                result['payments']['unreported'] += p['total']
            for line in p['lines']:
                gross = line['price'] * line['quantity']
                kind = line['treatment']
                key = {'AFECTA': 'taxable', 'EXENTA': 'exempt', 'NO_AFECTA': 'non_taxable', 'SIN_CLASIFICAR': 'unknown'}[kind]
                result[key] += gross
                if kind == 'AFECTA':
                    groups[line['rate_bp']] = groups.get(line['rate_bp'], 0) + gross
                if kind == 'SIN_CLASIFICAR':
                    unknown += gross
            result['known_vat'] += sum(tax(gross, rate) for rate, gross in groups.items())
            result['hypothetical_unknown_19'] += tax(unknown)

        for doc in t.get('purchases', []):
            key_date = doc['tax_period'] if full_months else doc['issue_date']
            if not p_start <= key_date <= p_end:
                continue
            pl = result['purchases_lab']
            st = doc.get('review_status', 'REGISTRADO')
            if st == 'ANULADO':
                pl['voided_count'] += 1
                continue
            pl['total_documents'] += 1
            pl['total_gross'] += doc['total']
            if st == 'VALIDADO_CON_RESPALDO':
                pl['validated_count'] += 1
                if doc['vat'] > 0 and doc['doc_type'] in ('FACTURA_AFECTA', 'NOTA_DEBITO', 'NOTA_CREDITO'):
                    signed = -doc['vat'] if doc['doc_type'] == 'NOTA_CREDITO' else doc['vat']
                    pl['validated_lab_credit'] += signed
            elif st == 'RECHAZADO':
                pl['rejected_count'] += 1
            else:
                pl['pending_count'] += 1
                pl['pending_vat'] += doc['vat']

    result['sync_complete'] = len(selected) > 0 and all(_location_complete(t) for t in selected)
    result['incomplete'] = not result['sync_complete'] or result['unknown'] > 0
    if not result['incomplete']:
        result['reserve'] = result['known_vat']

    warnings_parts = []
    if result['incomplete']:
        warnings_parts.append('Estimación incompleta.')
    if result['unknown']:
        warnings_parts.append('Faltan ventas por clasificar.')
    if result['voided_sales']:
        warnings_parts.append(f"Ventas anuladas excluidas del total: {result['voided_sales']} (${result['voided_gross']:,} CLP; historia conservada).".replace(',', '.'))
    if pending_first_sync:
        warnings_parts.append('Local(es) registrado(s) pendiente(s) de primera sincronización: ' + ', '.join(pending_first_sync) + '.')
    if not result['sync_complete']:
        warnings_parts.append('Uno o más locales del alcance aún no han enviado sus últimas operaciones o la información es antigua.')
    if excluded_inactive:
        warnings_parts.append('Local(es) inactivo(s) excluido(s) de este total (ventas históricas conservadas): ' + ', '.join(excluded_inactive) + '.')
    elif included_inactive:
        warnings_parts.append('Este total incluye ventas históricas de local(es) inactivo(s): ' + ', '.join(included_inactive) + '.')
    warnings_parts.append('Compras y antecedentes tributarios sin validar: IVA a pagar no determinado. Reserva orientativa, no monto definitivo del SII.')
    result['warning'] = ' '.join(warnings_parts)
    return result


def csv_summary(value):
    import csv
    import io
    output = io.StringIO(newline='')
    writer = csv.writer(output, delimiter=';')
    writer.writerow(['Campo', 'Valor'])
    for key, v in value.items():
        if v is None:
            formatted = 'NO DETERMINADO'
        elif isinstance(v, (dict, list)):
            formatted = json.dumps(v, ensure_ascii=False)
        else:
            formatted = v
        writer.writerow([key, formatted])
    return '\ufeff' + output.getvalue()
