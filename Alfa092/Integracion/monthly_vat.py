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


def split_vat_19(total):
    if total <= 0:
        return (0, 0)
    net = int((Decimal(total) * Decimal(100) / Decimal(119)).quantize(Decimal(1), rounding=ROUND_HALF_UP))
    return (net, total - net)


_MONTH_NAMES_ES = ('', 'enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio',
                   'julio', 'agosto', 'septiembre', 'octubre', 'noviembre', 'diciembre')


def _due_info(end_date, today_chile):
    next_y = end_date.year + 1 if end_date.month == 12 else end_date.year
    next_m = 1 if end_date.month == 12 else end_date.month + 1
    due_dt = date(next_y, next_m, 20)
    days = (due_dt - today_chile).days
    m_name = _MONTH_NAMES_ES[next_m]
    if days > 0:
        lbl = f"Vence el 20 de {m_name} (faltan {days} días)"
    elif days == 0:
        lbl = f"Vence HOY 20 de {m_name}"
    else:
        lbl = f"Venció el 20 de {m_name} (hace {-days} días)"
    return {'due_date': due_dt.isoformat(), 'days_until_due': days, 'due_label': lbl}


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
    today_iso = today.isoformat()

    monthly_debit = {}
    monthly_credit = {}
    by_truck_vat = {}
    today_sales = 0
    today_debit_vat = 0
    ctrl_month_sales = 0
    ctrl_month_net = 0
    ctrl_sales_debit_vat = 0
    ctrl_purchases_credit_vat = 0
    ctrl_credit_invoices_count = 0
    ctrl_costs_without_credit = 0
    ctrl_no_credit_docs_count = 0

    for t in selected:
        by_truck_vat[t['label']] = {'display_name': t.get('display_name', t['label']), 'sales': 0, 'total': 0, 'debit_vat': 0}
        voided_ids = {
            json.loads(vr['payload'])['sale_id']
            for vr in db.execute("SELECT payload FROM events WHERE type='SALE_VOIDED' AND device_id=?", (t['device_id'],))
        }
        for row in db.execute("SELECT reference, payload FROM events WHERE type='SALE_CONFIRMED' AND device_id=?", (t['device_id'],)):
            p = json.loads(row['payload'])
            is_voided = row['reference'] in voided_ids
            if not is_voided:
                s_net, s_vat = split_vat_19(p['total'])
                ym = p['business_date'][:7]
                monthly_debit[ym] = monthly_debit.get(ym, 0) + s_vat
                if p['business_date'] == today_iso:
                    today_sales += p['total']
                    today_debit_vat += s_vat
            if not start.isoformat() <= p['business_date'] <= end.isoformat():
                continue
            if is_voided:
                result['voided_sales'] += 1
                result['voided_gross'] += p['total']
                continue
            s_net, s_vat = split_vat_19(p['total'])
            ctrl_month_sales += p['total']
            ctrl_month_net += s_net
            ctrl_sales_debit_vat += s_vat
            by_truck_vat[t['label']]['sales'] += 1
            by_truck_vat[t['label']]['total'] += p['total']
            by_truck_vat[t['label']]['debit_vat'] += s_vat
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
            st = doc.get('review_status', 'REGISTRADO')
            if st not in ('ANULADO', 'RECHAZADO') and doc['doc_type'] == 'FACTURA_AFECTA' and doc['vat'] > 0:
                monthly_credit[doc['tax_period']] = monthly_credit.get(doc['tax_period'], 0) + doc['vat']
            key_date = doc['tax_period'] if full_months else doc['issue_date']
            if not p_start <= key_date <= p_end:
                continue
            pl = result['purchases_lab']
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
            if st != 'RECHAZADO':
                if doc['doc_type'] == 'FACTURA_AFECTA' and doc['vat'] > 0:
                    ctrl_purchases_credit_vat += doc['vat']
                    ctrl_credit_invoices_count += 1
                elif doc['doc_type'] in ('BOLETA', 'BOLETA_COMPRA', 'FACTURA_EXENTA', 'OTRO', 'OTRO_RESPALDO'):
                    ctrl_costs_without_credit += doc['total']
                    ctrl_no_credit_docs_count += 1

    target_period = start.strftime('%Y-%m')
    earlier = sorted({ym for ym in set(monthly_debit) | set(monthly_credit) if ym < target_period})
    carry = 0
    for ym in earlier:
        raw_prev = monthly_debit.get(ym, 0) - monthly_credit.get(ym, 0) - carry
        carry = -raw_prev if raw_prev < 0 else 0
    raw_pay = ctrl_sales_debit_vat - ctrl_purchases_credit_vat - carry
    due_info = _due_info(end, today)
    result['vat_control'] = {
        'regime': 'PRO_PYME_GENERAL',
        'tax_period': target_period,
        'today_chile': today_iso,
        'today_sales': today_sales,
        'today_debit_vat': today_debit_vat,
        'month_sales': ctrl_month_sales,
        'month_net': ctrl_month_net,
        'sales_debit_vat': ctrl_sales_debit_vat,
        'purchases_credit_vat': ctrl_purchases_credit_vat,
        'credit_invoices_count': ctrl_credit_invoices_count,
        'costs_without_credit': ctrl_costs_without_credit,
        'no_credit_docs_count': ctrl_no_credit_docs_count,
        'previous_remnant': carry,
        'estimated_payable': raw_pay if raw_pay >= 0 else 0,
        'next_remnant': -raw_pay if raw_pay < 0 else 0,
        'due_date': due_info['due_date'],
        'days_until_due': due_info['days_until_due'],
        'due_label': due_info['due_label'],
        'by_truck_vat': by_truck_vat,
        'disclaimer': 'Estimación de control interno (Pro Pyme General). El monto oficial es el que aparece en tu declaración F29 en el SII.'
    }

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
