"""Proyecciones de lectura: orden durable del origen, nunca orden de llegada."""
import json
import time
from datetime import datetime, timezone


def enrich(db, result):
    result['payments'] = {'cash': 0, 'card': 0, 'transfer': 0, 'unspecified': 0}
    result['card_breakdown'] = {'debit': 0, 'credit': 0, 'unsplit': 0}
    for truck in result['trucks']:
        rows = list(db.execute('SELECT * FROM events WHERE device_id=? ORDER BY sequence', (truck['device_id'],)))
        sequences = [r['sequence'] for r in rows]
        maximum = max(sequences, default=0)
        highwater = truck.get('highwater')
        ceiling = max(maximum, highwater or 0)
        truck['received_events'] = len(rows)
        truck['sequence_gaps'] = ceiling - len(rows)
        truck['sales_reconciled'] = highwater is not None and truck.get('source_sales_total') == truck['total'] and truck.get('source_sales_count') == truck['sales']
        truck['stream_complete'] = highwater is not None and highwater == maximum and truck['sales_reconciled'] and truck['sequence_gaps'] == 0 and truck['pending'] == 0 and truck.get('failed', 0) == 0
        stamp = truck['pending_at']
        truck['first_sync_received'] = stamp is not None
        age = (datetime.now(timezone.utc) - datetime.fromisoformat(stamp)).total_seconds() if stamp else None
        # Separar actividad del establecimiento (business_status) de sincronizacion conocida (status) y credencial (credential_state).
        truck['status'] = (
            'SIN_PRIMERA_RECEPCION' if age is None
            else 'INFORMACION_ANTIGUA' if age > 120
            else 'REQUIERE_REVISION' if truck.get('failed', 0)
            else 'PENDIENTES_O_PARCIAL' if not truck['stream_complete']
            else 'AL_DIA_SEGUN_ULTIMO_INFORME'
        )
        credential = db.execute('SELECT active,expires_at FROM credentials WHERE subject=?', (truck['label'],)).fetchone()
        truck['credential_state'] = 'REVOCADA' if not credential or not credential['active'] else 'VENCIDA' if credential['expires_at'] <= time.time() else 'VIGENTE'
        if truck['credential_state'] != 'VIGENTE':
            truck['status'] = 'CREDENCIAL_' + truck['credential_state']
        truck['status_age_seconds'] = None if age is None else max(0, int(age))
        truck['payments'] = {'cash': 0, 'card': 0, 'transfer': 0, 'unspecified': 0}
        truck['card_breakdown'] = {'debit': 0, 'credit': 0, 'unsplit': 0}
        products = {}
        stock = {}
        shifts = {}
        sales = {}
        purchases = {}
        purchase_conflicts = 0
        for row in rows:
            p = json.loads(row['payload'])
            kind = row['type']
            if kind == 'SALE_CONFIRMED':
                sales[row['reference']] = p
                pay = p.get('payment')
                if pay:
                    shift = shifts.setdefault(pay['shift_id'], {'shift_id': pay['shift_id'], 'paid_sales': 0, 'gross': 0, 'cash': 0, 'card': 0, 'debit': 0, 'credit': 0, 'card_unsplit': 0, 'transfer': 0, 'entries': 0, 'exits': 0})
                    shift['paid_sales'] += 1
                    shift['gross'] += p['total']
                    for key in ('cash', 'card', 'transfer'):
                        shift[key] += pay[key]
                        truck['payments'][key] += pay[key]
                    if 'debit' in pay:
                        shift['debit'] += pay['debit']
                        shift['credit'] += pay['credit']
                        truck['card_breakdown']['debit'] += pay['debit']
                        truck['card_breakdown']['credit'] += pay['credit']
                    else:
                        shift['card_unsplit'] += pay['card']
                        truck['card_breakdown']['unsplit'] += pay['card']
                else:
                    truck['payments']['unspecified'] += p['total']
            elif kind == 'PRODUCT_SNAPSHOT':
                products[p['product_id']] = dict(p, source_sequence=row['sequence'])
            elif kind == 'STOCK_MOVEMENT':
                item = stock.setdefault(p['product_id'], {'product_id': p['product_id'], 'code': p['code'], 'received_delta': 0, 'chain_valid': True, 'initialized': False, 'movements': 0})
                if p['kind'] == 'INIT':
                    item['chain_valid'] &= not item['initialized'] and item['movements'] == 0
                    item['initialized'] = True
                item['received_delta'] += p['delta']
                item['movements'] += 1
                item['chain_valid'] &= item['initialized'] and item['received_delta'] == p['balance']
            elif kind.startswith('CASH_'):
                shift = shifts.setdefault(p['shift_id'], {'shift_id': p['shift_id'], 'paid_sales': 0, 'gross': 0, 'cash': 0, 'card': 0, 'debit': 0, 'credit': 0, 'card_unsplit': 0, 'transfer': 0, 'entries': 0, 'exits': 0})
                if kind == 'CASH_OPEN':
                    shift['opening'] = p['opening']
                elif kind == 'CASH_CLOSE':
                    shift['closure'] = p
                else:
                    shift['entries' if p['kind'] == 'IN' else 'exits'] += p['amount']
            elif kind == 'PURCHASE_RECORDED':
                purchases[p['purchase_id']] = dict(p, revision=1, source_sequence=row['sequence'])
            elif kind == 'PURCHASE_REVIEWED':
                existing = purchases.get(p['purchase_id'])
                if not existing or existing['review_status'] == 'ANULADO' or p['revision'] <= existing['revision']:
                    purchase_conflicts += 1
                else:
                    existing['review_status'] = p['review_status']
                    existing['evidence_ref'] = p['evidence_ref']
                    existing['revision'] = p['revision']
                    existing['reviewed_by'] = p['actor']
                    existing['review_note'] = p['note']
            elif kind == 'PURCHASE_VOIDED':
                existing = purchases.get(p['purchase_id'])
                if not existing or existing['review_status'] == 'ANULADO' or p['revision'] <= existing['revision']:
                    purchase_conflicts += 1
                else:
                    existing['review_status'] = 'ANULADO'
                    existing['revision'] = p['revision']
                    existing['void_reason'] = p['reason']
                    existing['reviewed_by'] = p['actor']
        for row in rows:
            if row['type'] != 'STOCK_MOVEMENT':
                continue
            p = json.loads(row['payload'])
            if p['kind'] == 'SALE':
                sale = sales.get(p['sale_id'])
                line = sale['lines'][p['position']] if sale and p['position'] < len(sale['lines']) else None
                stock[p['product_id']]['chain_valid'] &= bool(line and line['code'] == p['code'] and -line['quantity'] == p['delta'])
            elif p['kind'] == 'VOID_RETURN':
                sale = sales.get(p['sale_id'])
                line = sale['lines'][p['position']] if sale and p['position'] < len(sale['lines']) else None
                stock[p['product_id']]['chain_valid'] &= bool(line and line['code'] == p['code'] and line['quantity'] == p['delta'])
        for item in stock.values():
            product = products.get(item['product_id'])
            item['chain_valid'] &= bool(product and product['code'] == item['code'])
            item['verified'] = bool(truck['stream_complete'] and item['chain_valid'])
            item['quantity'] = item['received_delta'] if item['verified'] else None
        for shift in shifts.values():
            closure = shift.get('closure')
            shift['reconciled'] = bool(closure and truck['stream_complete'] and shift.get('opening') == closure['opening'] and shift['paid_sales'] == closure['sales'] and all(shift[k] == closure[k] for k in ('gross', 'cash', 'card', 'transfer', 'entries', 'exits')))
            shift['state'] = 'CERRADO_CONCILIADO' if shift['reconciled'] else 'CORTE_PARCIAL_O_DIFERENCIA' if closure else 'ABIERTO_SEGUN_DATOS_RECIBIDOS'
        truck['inventory'] = list(stock.values())
        truck['shifts'] = list(shifts.values())
        truck['products'] = list(products.values())
        truck['purchases'] = list(purchases.values())
        truck['entity_conflicts'] = (sum(not x['chain_valid'] for x in stock.values()) + sum(bool(x.get('closure')) and not x['reconciled'] for x in shifts.values()) + purchase_conflicts) if truck['stream_complete'] else 0
        if truck['entity_conflicts']:
            truck['status'] = 'DISCREPANCIA_ENTIDADES'
        for key in result['payments']:
            result['payments'][key] += truck['payments'][key]
        for key in result['card_breakdown']:
            result['card_breakdown'][key] += truck['card_breakdown'][key]
    result['entities'] = {
        'sales': 'v1/v2',
        'payments': 'venta v2; desglose debito/credito opcional; null/v1 sin especificar',
        'inventory': 'movimientos por origen, saldo solo si cadena completa',
        'cash': 'aperturas/movimientos/cortes por origen',
        'catalog': 'snapshot por origen; sin autoridad global ni descarga',
        'purchases': 'compras de laboratorio por origen; respaldo sin validez SII',
        'locations': 'registro dinamico de locales con estado de negocio separado de sincronizacion y credenciales'
    }
    return result
