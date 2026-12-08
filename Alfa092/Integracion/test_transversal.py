"""Pruebas transversales de aceptacion (Seccion 10 - ALFA 0.9.2):
- Operacion 100% offline con central apagada (ventas, anulacion, respaldo/restauracion POS).
- Recuperacion central + sincronizacion + respaldo central + nuevas ventas offline + restauracion central + re-sincronizacion sin duplicados ni perdidas.
- Frontera de dia y fin de mes en hora Chile (America/Santiago) vs UTC de punta a punta (POS -> Outbox -> Central -> monthly_vat).
"""
import argparse
import json
import sqlite3
import subprocess
import threading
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
    p.add_argument('maint', type=Path)
    args = p.parse_args()
    folder = args.folder
    folder.mkdir(parents=True, exist_ok=False)
    driver = str(args.driver.resolve())
    maint = str(args.maint.resolve())
    results = []
    server = None

    def check(ok, name):
        results.append({'test': name, 'result': 'PASS' if ok else 'FAIL'})
        if not ok:
            raise AssertionError(name)
        print('PASS ' + name, flush=True)

    try:
        # 1. Operacion offline completa sin central levantada
        run_cmd([driver, '--init-local', str(folder / 'CarroNorte'), 'CarroNorte', '11900', 'AFECTA'])
        run_cmd([driver, '--init-local', str(folder / 'CarroSur'), 'CarroSur', '15000', 'SIN_CLASIFICAR'])
        # Ventas adicionales y anulacion en modo offline puro (sin servidor central)
        run_cmd([driver, '--add-sale', str(folder / 'CarroNorte'), '5950', 'AFECTA'])
        run_cmd([driver, '--void-last-and-waste', str(folder / 'CarroNorte'), 'Error digitacion offline'])
        # Ventas en frontera fin de mes Chile (DST -03:00, fecha fija 2025 para reproducibilidad eterna):
        # 2025-11-01T02:30:00Z = 2025-10-31 23:30 Chile -> Octubre 2025
        # 2025-11-01T03:05:00Z = 2025-11-01 00:05 Chile -> Noviembre 2025
        run_cmd([driver, '--add-sale', str(folder / 'CarroNorte'), '2380', 'AFECTA', '2025-11-01T02:30:00Z'])
        run_cmd([driver, '--add-sale', str(folder / 'CarroNorte'), '3570', 'AFECTA', '2025-11-01T03:05:00Z'])

        with sqlite3.connect(str(folder / 'CarroNorte' / 'alfa01.sqlite')) as db:
            sales_n = db.execute('SELECT count(*) FROM sales').fetchone()[0]
            voids_n = db.execute('SELECT count(*) FROM sale_voids').fetchone()[0]
            outbox_n = db.execute('SELECT count(*) FROM sync_outbox WHERE state="PENDING"').fetchone()[0]
        check(sales_n == 4 and voids_n == 1 and outbox_n >= 8,
              'POS opera 100% offline con central apagada (ventas, anulacion y outbox durable)')

        # 2. Respaldo y restauracion local del POS (SqliteBackup + Maintenance.exe restore) sin central
        b_out = run_cmd([driver, '--backup', str(folder / 'CarroNorte'), str(folder / 'RespaldosPOS')])
        b_lines = [ln for ln in b_out.splitlines() if ln.startswith('BACKUP=')]
        check(len(b_lines) == 1, 'POS genera respaldo verificado con manifiesto SHA-256 sin central')
        pos_backup = Path(b_lines[0].split('=', 1)[1].strip())
        restored_pos = folder / 'CarroNorteRestaurado'
        m_out = run_cmd([maint, 'restore', str(pos_backup), str(restored_pos)])
        check('PERFIL_FICTICIO_RESTAURADO=' in m_out and (restored_pos / 'alfa01.sqlite').is_file(),
              'Maintenance.exe restaura respaldo POS en perfil nuevo con integridad verificada')
        with sqlite3.connect(str(restored_pos / 'alfa01.sqlite')) as rdb:
            r_sales = rdb.execute('SELECT count(*) FROM sales').fetchone()[0]
            r_voids = rdb.execute('SELECT count(*) FROM sale_voids').fetchone()[0]
        check(r_sales == 4 and r_voids == 1, 'POS restaurado conserva ventas, anulaciones y estado local exacto')

        # 3. Enciende central y sincroniza ambos locales con todo su historial offline
        lab.provision(folder, codes=['CarroNorte', 'CarroSur'])
        keys = lab.load_keys(folder)
        server = lab.Server(folder)
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        base = 'http://127.0.0.1:' + str(server.server_port)

        check(lab.sync(folder, 'CarroNorte', base) == 0 and lab.sync(folder, 'CarroSur', base) == 0,
              'Central recibe backlog offline completo de 2 locales sin pendientes')

        # 4. Frontera Chile vs UTC verificada de punta a punta en la central (monthly_vat)
        oct_rep = lab.request(base, '/api/report?from=2025-10-01&to=2025-10-31', keys['admin'])['vat_summary']
        nov_rep = lab.request(base, '/api/report?from=2025-11-01&to=2025-11-30', keys['admin'])['vat_summary']
        cur_rep = lab.request(base, '/api/report', keys['admin'])['vat_summary']
        check(oct_rep['total'] == 2380 and oct_rep['known_vat'] == 380 and oct_rep['sync_complete'],
              'Central clasifica 2025-11-01T02:30:00Z en OCTUBRE 2025 segun fecha negocio Chile')
        check(nov_rep['total'] == 3570 and nov_rep['known_vat'] == 570 and nov_rep['sync_complete'],
              'Central clasifica 2025-11-01T03:05:00Z en NOVIEMBRE 2025 segun fecha negocio Chile')
        check(cur_rep['total'] == 11900 + 15000 and cur_rep['voided_sales'] == 1 and cur_rep['voided_gross'] == 5950,
              'Mes actual refleja ventas vigentes de ambos locales y excluye venta anulada offline de 5.950 CLP')

        # 5. Respaldo de central -> caida de central -> nuevas ventas offline -> restauracion central -> re-sincronizacion
        b_info = lab.backup_central(folder, folder / 'RespaldosCentral')
        backup_file = Path(b_info['backup'])
        v_info = lab.verify_central_backup(backup_file)
        check(v_info['ok'], 'Respaldo central verificado antes de caida simulada')

        # Apagar central original
        server.shutdown(); server.server_close(); server = None

        # Mientras central esta caida, ambos locales siguen vendiendo offline
        run_cmd([driver, '--add-sale', str(folder / 'CarroNorte'), '4760', 'AFECTA'])
        run_cmd([driver, '--add-sale', str(folder / 'CarroSur'), '3570', 'AFECTA'])

        # Restaurar central en carpeta nueva y arrancar
        restored_central = folder / 'CentralRestaurada'
        lab.restore_central(backup_file, restored_central)
        lab.SESSION_KEYS[str(restored_central)] = dict(keys)
        server = lab.Server(restored_central)
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        base_restored = 'http://127.0.0.1:' + str(server.server_port)

        # Re-sincronizar ambos locales contra la central restaurada
        check(lab.sync(folder, 'CarroNorte', base_restored) == 0 and lab.sync(folder, 'CarroSur', base_restored) == 0,
              'Re-sincronizacion tras restaurar central entrega nuevas ventas offline sin errores')

        # Ademas reenviar desde el POS restaurado (eventos historicos ya existentes en central) para probar idempotencia sin duplicados!
        dev_key = keys['CarroNorte']
        with lab.connect(restored_central / 'central.sqlite') as cdb:
            events_before = cdb.execute('SELECT count(*) FROM events').fetchone()[0]
            known_receipts = {r['event_id']: r['receipt'] for r in cdb.execute('SELECT event_id, receipt FROM events').fetchall()}
        with lab.connect(restored_pos / 'alfa01.sqlite') as pdb:
            rows = pdb.execute('SELECT * FROM sync_outbox ORDER BY sequence').fetchall()
        matched_receipts = 0
        for row in rows:
            ev = {k: row[k] for k in lab.FIELDS}
            reply = lab.request(base_restored, '/api/event', dev_key, ev)
            if reply.get('event_id') == row['event_id'] and reply.get('receipt') == known_receipts.get(row['event_id']):
                matched_receipts += 1
        with lab.connect(restored_central / 'central.sqlite') as cdb:
            events_after = cdb.execute('SELECT count(*) FROM events').fetchone()[0]
        check(len(rows) >= 8 and matched_receipts == len(rows) and events_after == events_before,
              'Reenvio de eventos historicos desde POS restaurado a central restaurada es 100% idempotente (mismo receipt, 0 filas nuevas)')

        # Verificacion final de totales acumulados en la central restaurada
        final_cur = lab.request(base_restored, '/api/report', keys['admin'])['vat_summary']
        final_oct = lab.request(base_restored, '/api/report?from=2025-10-01&to=2025-10-31', keys['admin'])['vat_summary']
        final_nov = lab.request(base_restored, '/api/report?from=2025-11-01&to=2025-11-30', keys['admin'])['vat_summary']
        expected_cur = 11900 + 15000 + 4760 + 3570
        check(final_cur['total'] == expected_cur and final_oct['total'] == 2380 and final_nov['total'] == 3570 and
              final_cur['sync_complete'] and final_cur['voided_sales'] == 1,
              'Central restaurada concilia 100% de ventas pre y post respaldo sin duplicados ni perdidas')
        check(final_cur['approximate_due'] is None and final_cur['purchase_credit'] is None,
              'IVA a pagar y credito SII permanecen NO DETERMINADO tras ciclo completo')

        (folder / 'resultados.json').write_text(json.dumps({'pass': len(results), 'tests': results}, indent=2), encoding='utf-8')
        print(f'PASS TOTAL {len(results)}')
        return 0
    finally:
        if server is not None:
            server.shutdown()
            server.server_close()


if __name__ == '__main__':
    raise SystemExit(main())
