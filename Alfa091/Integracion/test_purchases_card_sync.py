"""Pruebas E2E ALFA 0.9.1: desglose Debito/Credito + sincronizacion de compras de laboratorio POS -> Central."""
import argparse
import hashlib
import json
import subprocess
import threading
import urllib.error
import uuid
from pathlib import Path
import lab


def run_cmd(cmd, timeout=30):
    r = subprocess.run(cmd, capture_output=True, text=True, timeout=timeout)
    if r.returncode != 0:
        raise RuntimeError('CMD FAILED: ' + ' '.join(cmd) + '\nSTDOUT: ' + r.stdout + '\nSTDERR: ' + r.stderr)
    return r.stdout


def main():
    p = argparse.ArgumentParser()
    p.add_argument('folder', type=lab.inside)
    p.add_argument('driver', type=Path)
    args = p.parse_args()
    folder = args.folder
    folder.mkdir(parents=True, exist_ok=False)
    driver = str(args.driver.resolve())
    results = []
    server = None

    def check(ok, name):
        results.append({'test': name, 'result': 'PASS' if ok else 'FAIL'})
        if not ok:
            raise AssertionError(name)
        print('PASS ' + name, flush=True)

    try:
        # 1. Crear 2 locales con ventas pagadas (debito/credito + legado) y compras en distintos estados
        run_cmd([driver, '--init-local', str(folder / 'CarroNorte'), 'CarroNorte', '0', 'AFECTA'])
        run_cmd([driver, '--init-local', str(folder / 'CarroSur'), 'CarroSur', '0', 'AFECTA'])

        # CarroNorte: venta con efectivo 1000 + debito 2500 + credito 1500 + transferencia 500 = 5500
        run_cmd([driver, '--add-paid-sale', str(folder / 'CarroNorte'), '1000', '2500', '1500', '-1', '500'])
        # CarroNorte: venta legado 5-arg con tarjeta sin desglose 1200
        run_cmd([driver, '--add-paid-sale', str(folder / 'CarroNorte'), '0', '0', '0', '1200', '0'])
        run_cmd([driver, '--close-shift', str(folder / 'CarroNorte')])

        # CarroSur: venta con debito 3000 + credito 2000 = 5000
        run_cmd([driver, '--add-paid-sale', str(folder / 'CarroSur'), '0', '3000', '2000', '-1', '0'])
        run_cmd([driver, '--close-shift', str(folder / 'CarroSur')])

        # Compras de laboratorio en CarroNorte:
        # - Factura afecta validada: neto 10000, IVA 1900 -> +1900 credito lab
        # - Nota de credito validada: neto 2000, IVA 380 -> -380 credito lab (neto respaldo lab = 1520)
        # - Factura afecta pendiente: neto 5000, IVA 950 -> pendiente (no acreditado)
        # - Factura afecta anulada: neto 4000, IVA 760 -> anulada (no suma a activas ni a credito)
        run_cmd([driver, '--add-purchase', str(folder / 'CarroNorte'), 'CarroNorte', '76000001-1', 'Proveedor A', 'FACTURA_AFECTA', 'FA-101', '10000', '1900', 'VALIDADO_CON_RESPALDO', 'respaldo-fa-101'])
        run_cmd([driver, '--add-purchase', str(folder / 'CarroNorte'), 'CarroNorte', '76000001-1', 'Proveedor A', 'NOTA_CREDITO', 'NC-102', '2000', '380', 'VALIDADO_CON_RESPALDO', 'respaldo-nc-102'])
        run_cmd([driver, '--add-purchase', str(folder / 'CarroNorte'), 'CarroNorte', '76000002-2', 'Proveedor B', 'FACTURA_AFECTA', 'FA-103', '5000', '950', 'PENDIENTE', 'pendiente-103'])
        run_cmd([driver, '--add-purchase', str(folder / 'CarroNorte'), 'CarroNorte', '76000003-3', 'Proveedor C', 'FACTURA_AFECTA', 'FA-104', '4000', '760', 'ANULADO', ''])
        # Compra rechazada en CarroSur
        run_cmd([driver, '--add-purchase', str(folder / 'CarroSur'), 'CarroSur', '76000004-4', 'Proveedor D', 'FACTURA_AFECTA', 'FA-201', '3000', '570', 'RECHAZADO', ''])

        # 2. Provisionar y sincronizar contra central
        lab.provision(folder, codes=['CarroNorte', 'CarroSur'])
        keys = lab.load_keys(folder)
        server = lab.Server(folder)
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        base = 'http://127.0.0.1:' + str(server.server_port)

        check(lab.sync(folder, 'CarroNorte', base) == 0 and lab.sync(folder, 'CarroSur', base) == 0,
              'Sincronizacion de ventas debito/credito y compras de laboratorio sin pendientes')

        # 3. Verificar reporte consolidado y proyeccion
        rep = lab.request(base, '/api/report', keys['admin'])
        vat = rep['vat_summary']
        # Pagos: cash=1000, card=4000+1200+5000=10200, transfer=500, unreported=0 => total=11700
        check(vat['total'] == 11700 and sum(vat['payments'].values()) == 11700 and vat['payments']['card'] == 10200,
              'Invariante sum(payments)==total se mantiene sin doble conteo de tarjeta')
        cb = vat['card_breakdown']
        check(cb['debit'] == 5500 and cb['credit'] == 3500 and cb['unsplit'] == 1200 and
              cb['debit'] + cb['credit'] + cb['unsplit'] == vat['payments']['card'],
              'Desglose consolidado separa debito (5.500), credito (3.500) y legado sin desglose (1.200)')
        check(rep['card_breakdown'] == cb and all(t['stream_complete'] and t['entity_conflicts'] == 0 for t in rep['trucks']),
              'Proyeccion por local concilia turnos cerrados, desglose y cero conflictos de entidades')

        # 4. Verificar compras de laboratorio proyectadas y separacion estricta de SII
        pl = vat['purchases_lab']
        check(pl['total_documents'] == 4 and pl['validated_count'] == 2 and pl['pending_count'] == 1 and
              pl['rejected_count'] == 1 and pl['voided_count'] == 1,
              'Central proyecta exactamente conteos de compras activas, validadas, pendientes, rechazadas y anuladas')
        check(pl['validated_lab_credit'] == 1520 and pl['pending_vat'] == 950,
              'Central calcula credito lab con signo (FA +1.900 - NC 380 = 1.520) e IVA pendiente (950)')
        check(vat['purchase_credit'] is None and vat['approximate_due'] is None,
              'Credito compras SII e IVA a pagar permanecen estrictamente NO DETERMINADO (null)')

        # 5. Filtro por local individual (CarroSur) refleja solo sus pagos y compras
        rep_sur = lab.request(base, '/api/report?truck=CarroSur', keys['admin'])['vat_summary']
        check(rep_sur['card_breakdown'] == {'debit': 3000, 'credit': 2000, 'unsplit': 0} and
              rep_sur['purchases_lab']['total_documents'] == 1 and rep_sur['purchases_lab']['rejected_count'] == 1 and
              rep_sur['purchases_lab']['validated_lab_credit'] == 0,
              'Filtro individual por local separa correctamente desglose tarjeta y compras')

        # 6. Contratos estrictos rechazan debit+credit != card y compra con net+vat != total
        import contracts
        with lab.connect(folder / 'CarroSur' / 'alfa01.sqlite') as sdb:
            truck_id, device_id = sdb.execute('SELECT truck_id, device_id FROM sync_installation').fetchone()
            next_seq = sdb.execute('SELECT max(sequence) FROM sync_outbox').fetchone()[0] + 1
        today_cl = lab.chile_today().isoformat()
        dev_ref = {'device_id': device_id, 'truck_id': truck_id}
        bad_split_payload = json.dumps({
            'total': 5000,
            'lines': [{'code': 'TEST-C', 'price': 5000, 'quantity': 1, 'treatment': 'AFECTA', 'rate_bp': 1900}],
            'business_date': today_cl, 'zone': 'Pacific SA Standard Time',
            'payment': {'shift_id': str(uuid.uuid4()), 'cash': 0, 'card': 5000, 'debit': 2000, 'credit': 2000, 'transfer': 0, 'received': 0}
        })
        bad_split_ev = {
            'event_id': str(uuid.uuid4()), 'device_id': device_id, 'sequence': next_seq, 'truck_id': truck_id,
            'reference': str(uuid.uuid4()), 'type': 'SALE_CONFIRMED', 'schema_version': 2,
            'occurred_utc': lab.utc(), 'payload': bad_split_payload,
            'payload_hash': hashlib.sha256(bad_split_payload.encode()).hexdigest()
        }
        split_code = ''
        try:
            contracts.validate_event(bad_split_ev, dev_ref)
        except ValueError as ve:
            split_code = str(ve)
        rejected_split = False
        try:
            lab.request(base, '/api/event', keys['CarroSur'], bad_split_ev)
        except urllib.error.HTTPError as e:
            rejected_split = e.code == 409
        check(split_code == 'PAYMENT_CARD_SPLIT' and rejected_split,
              'Contrato rechaza SALE_CONFIRMED con debit+credit != card (PAYMENT_CARD_SPLIT / HTTP 409)')

        bad_purchase_payload = json.dumps({
            'purchase_id': str(uuid.uuid4()), 'local_code': 'CarroSur', 'supplier_id': '76000099-9',
            'supplier_name': 'Bad', 'doc_type': 'FACTURA_AFECTA', 'folio': 'BAD-1',
            'issue_date': today_cl, 'tax_period': today_cl[:7],
            'net': 1000, 'vat': 500, 'total': 1200, 'evidence_ref': '', 'review_status': 'REGISTRADO'
        })
        bad_purchase_ref = json.loads(bad_purchase_payload)['purchase_id']
        bad_purchase_ev = {
            'event_id': str(uuid.uuid4()), 'device_id': device_id, 'sequence': next_seq + 1, 'truck_id': truck_id,
            'reference': bad_purchase_ref, 'type': 'PURCHASE_RECORDED', 'schema_version': 1,
            'occurred_utc': lab.utc(), 'payload': bad_purchase_payload,
            'payload_hash': hashlib.sha256(bad_purchase_payload.encode()).hexdigest()
        }
        purchase_code = ''
        try:
            contracts.validate_event(bad_purchase_ev, dev_ref)
        except ValueError as ve:
            purchase_code = str(ve)
        rejected_purchase = False
        try:
            lab.request(base, '/api/event', keys['CarroSur'], bad_purchase_ev)
        except urllib.error.HTTPError as e:
            rejected_purchase = e.code == 409
        check(purchase_code == 'PURCHASE_TOTAL' and rejected_purchase,
              'Contrato rechaza PURCHASE_RECORDED con net+vat != total (PURCHASE_TOTAL / HTTP 409)')

        # 7. Reinicio central conserva desglose tarjeta y compras de laboratorio exactamente iguales
        server.shutdown(); server.server_close(); server = None
        server = lab.Server(folder)
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        base2 = 'http://127.0.0.1:' + str(server.server_port)
        rep2 = lab.request(base2, '/api/report', keys['admin'])['vat_summary']
        check(rep2['card_breakdown'] == cb and rep2['purchases_lab'] == pl and rep2['approximate_due'] is None,
              'Reinicio central conserva desglose debito/credito y compras de laboratorio intactos')

        (folder / 'resultados.json').write_text(json.dumps({'pass': len(results), 'tests': results}, indent=2), encoding='utf-8')
        print(f'PASS TOTAL {len(results)}')
        return 0
    finally:
        if server is not None:
            server.shutdown()
            server.server_close()


if __name__ == '__main__':
    raise SystemExit(main())
