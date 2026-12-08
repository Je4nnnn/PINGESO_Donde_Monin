"""Pruebas E2E ALFA 0.9.1: C# POS (SyncLab.exe) -> sync_cloud.py (DPAPI + HTTPS rules) -> Cloudflare Worker real (src/worker.js + D1 SQLite)."""
import argparse
import json
import subprocess
import sys
import time
from pathlib import Path
import sync_cloud


def run_cmd(cmd, timeout=30):
    r = subprocess.run(cmd, capture_output=True, text=True, timeout=timeout)
    if r.returncode != 0:
        raise RuntimeError('CMD FAILED: ' + ' '.join(cmd) + '\nSTDOUT: ' + r.stdout + '\nSTDERR: ' + r.stderr)
    return r.stdout


def start_worker(harness_path, db_path, secret):
    proc = subprocess.Popen(
        ['node', str(harness_path), '--db', str(db_path), '--secret', secret, '--port', '0'],
        stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True
    )
    deadline = time.time() + 15
    while time.time() < deadline:
        line = proc.stdout.readline()
        if line.startswith('READY_PORT='):
            port = int(line.strip().split('=', 1)[1])
            return proc, f'http://127.0.0.1:{port}'
        if proc.poll() is not None:
            raise RuntimeError('Worker harness exited early: ' + proc.stderr.read())
    proc.kill()
    raise TimeoutError('Timeout starting Cloudflare Worker local harness')


def main():
    p = argparse.ArgumentParser()
    p.add_argument('folder', type=sync_cloud.inside)
    p.add_argument('driver', type=Path)
    args = p.parse_args()
    folder = args.folder
    folder.mkdir(parents=True, exist_ok=False)
    driver = str(args.driver.resolve())
    harness = Path(__file__).resolve().parents[1] / 'CloudflareWorker' / 'local_d1_harness.mjs'
    d1_file = folder / 'cloudflare_d1.sqlite'
    bootstrap_secret = 'BootstrapCloudLabE2E2026!'
    admin_password = 'ClaveAdminCloudE2E2026!'
    results = []
    proc = None

    def check(ok, name):
        results.append({'test': name, 'result': 'PASS' if ok else 'FAIL'})
        if not ok:
            raise AssertionError(name)
        print('PASS ' + name, flush=True)

    try:
        # 1. Politica estricta HTTPS en sync_cloud.py
        http_blocked = False
        try:
            sync_cloud.validate_remote_url('http://panel.dondemonin.workers.dev')
        except ValueError as ve:
            http_blocked = str(ve) == 'HTTPS_REQUIRED_FOR_REMOTE_HOST'
        https_ok = sync_cloud.validate_remote_url('https://donde-monin-panel.ejemplo.workers.dev') == 'https://donde-monin-panel.ejemplo.workers.dev'
        check(http_blocked and https_ok, 'sync_cloud exige HTTPS estricto para hosts remotos y bloquea http://')

        # 2. Preparar 2 carros offline reales con SyncLab.exe (ventas debito/credito, legado, anulacion, frontera Chile y compras)
        norte = folder / 'CarroNorte'
        sur = folder / 'CarroSur'
        run_cmd([driver, '--init-local', str(norte), 'CarroNorte', '0', 'AFECTA'])
        run_cmd([driver, '--init-local', str(sur), 'CarroSur', '0', 'AFECTA'])
        run_cmd([driver, '--add-paid-sale', str(norte), '1000', '2500', '1500', '-1', '500'])
        run_cmd([driver, '--add-paid-sale', str(norte), '0', '0', '0', '1200', '0'])
        run_cmd([driver, '--close-shift', str(norte)])
        run_cmd([driver, '--add-sale', str(norte), '2380', 'AFECTA', '2025-11-01T02:30:00Z'])  # Oct 2025 Chile
        run_cmd([driver, '--add-sale', str(norte), '3570', 'AFECTA', '2025-11-01T03:05:00Z'])  # Nov 2025 Chile
        run_cmd([driver, '--add-purchase', str(norte), 'CarroNorte', '76000001-1', 'Prov Cloud', 'FACTURA_AFECTA', 'CF-1', '10000', '1900', 'VALIDADO_CON_RESPALDO', 'ref-cf-1'])
        run_cmd([driver, '--add-purchase', str(norte), 'CarroNorte', '76000001-1', 'Prov Cloud', 'NOTA_CREDITO', 'CNC-2', '2000', '380', 'VALIDADO_CON_RESPALDO', 'ref-cnc-2'])

        run_cmd([driver, '--add-paid-sale', str(sur), '0', '3000', '2000', '-1', '0'])
        run_cmd([driver, '--close-shift', str(sur)])
        run_cmd([driver, '--add-sale', str(sur), '5950', 'AFECTA'])
        run_cmd([driver, '--void-last-and-waste', str(sur), 'Anulacion offline antes de hotspot'])

        # 3. Levantar Cloudflare Worker real + D1 en archivo y hacer bootstrap + enrolamiento DPAPI
        proc, base = start_worker(harness, d1_file, bootstrap_secret)
        b_res = sync_cloud.bootstrap_remote(base, bootstrap_secret, admin_password)
        check(b_res['ok'] is True, 'Bootstrap remoto contra Cloudflare Worker + D1 completado')

        e_norte = sync_cloud.enroll_profile(base, norte, admin_password, display_name='Food Truck Norte')
        e_sur = sync_cloud.enroll_profile(base, sur, admin_password, display_name='Food Truck Sur')
        check(e_norte['ok'] and e_sur['ok'], 'Enrolamiento de 2 food trucks contra Worker completado')

        # Verificar que el token NO esta en texto plano en disco (cifrado DPAPI)
        cfg_norte_raw = (norte / 'cloud_sync.dpapi.json').read_text(encoding='utf-8')
        cfg_norte = sync_cloud.load_cloud_config(norte)
        check(cfg_norte['token'] not in cfg_norte_raw and 'token_dpapi_b64' in cfg_norte_raw,
              'Token de dispositivo guardado cifrado con Windows DPAPI (cero texto plano en disco)')

        # 4. Sincronizar backlog offline de ambos carros usando sync_cloud.sync_once
        s_norte = sync_cloud.sync_once(norte)
        s_sur = sync_cloud.sync_once(sur)
        check(s_norte['ok'] and s_norte['pending'] == 0 and s_sur['ok'] and s_sur['pending'] == 0,
              'sync_cloud sube 100% del backlog offline de 2 carros al Cloudflare Worker sin pendientes')

        # 5. Consultar /api/report y verificar conciliacion completa, debito/credito, anulacion, compras y frontera Chile
        salt = sync_cloud.fetch_admin_salt(base)
        admin_token = sync_cloud.derive_admin_token(admin_password, salt)
        rep = sync_cloud.http_json(base, '/api/report', token=admin_token)
        vat = rep['vat_summary']
        check(vat['total'] == 11700 and vat['voided_sales'] == 1 and vat['voided_gross'] == 5950 and
              vat['sync_complete'] is True and sum(vat['payments'].values()) == 11700,
              'Cloudflare Worker concilia ventas vigentes (11.700), excluye anulada (5.950) y cumple sum(payments)==total')
        check(vat['card_breakdown'] == {'debit': 5500, 'credit': 3500, 'unsplit': 1200},
              'Cloudflare Worker proyecta desglose Debito (5.500), Credito (3.500) y legado (1.200)')
        check(vat['purchases_lab']['validated_lab_credit'] == 1520 and vat['purchase_credit'] is None and vat['approximate_due'] is None,
              'Cloudflare Worker proyecta compras lab con signo (1.520) manteniendo SII NO DETERMINADO')

        oct_vat = sync_cloud.http_json(base, '/api/report?from=2025-10-01&to=2025-10-31', token=admin_token)['vat_summary']
        nov_vat = sync_cloud.http_json(base, '/api/report?from=2025-11-01&to=2025-11-30', token=admin_token)['vat_summary']
        check(oct_vat['total'] == 2380 and nov_vat['total'] == 3570,
              'Cloudflare Worker respeta frontera medianoche/fin de mes Chile (02:30Z->Oct, 03:05Z->Nov)')

        # 6. Simular cold start / reinicio del Worker + nuevas ventas offline + re-sincronizacion sin duplicados
        proc.terminate()
        proc.wait(timeout=5)
        proc = None
        run_cmd([driver, '--add-sale', str(sur), '4760', 'AFECTA'])
        proc, base2 = start_worker(harness, d1_file, bootstrap_secret)
        # Actualizar URL efimera local en configuracion DPAPI de ambos carros (en Cloudflare real la URL es fija!)
        for loc_dir in (norte, sur):
            loaded = sync_cloud.load_cloud_config(loc_dir)
            sync_cloud.save_cloud_config(loc_dir, base2, sync_cloud.read_local_identity(loc_dir), loaded['token'])

        s_sur2 = sync_cloud.sync_once(sur)
        s_norte2 = sync_cloud.sync_once(norte)
        check(s_sur2['ok'] and s_sur2['sent'] == 1 and s_sur2['pending'] == 0 and s_norte2['ok'] and s_norte2['sent'] == 0,
              'Tras reinicio Worker/D1 solo se sube la nueva venta offline sin duplicar historial')
        rep2 = sync_cloud.http_json(base2, '/api/report', token=admin_token)['vat_summary']
        check(rep2['total'] == 11700 + 4760 and rep2['sync_complete'] is True,
              'D1 conserva historial completo y suma exactamente la nueva venta offline')

        # 7. Revocar CarroSur -> sync_once marca AUTH_REQUIRED sin perder venta -> re-enrolar recupera!
        sync_cloud.http_json(base2, '/api/credentials/manage', method='POST', token=admin_token,
                             data={'subject': 'CarroSur', 'action': 'revoke'})
        run_cmd([driver, '--add-sale', str(sur), '1190', 'AFECTA'])
        s_rev = sync_cloud.sync_once(sur)
        check(not s_rev['ok'] and s_rev['failed'] == 1, 'Credencial revocada deja evento en AUTH_REQUIRED sin perder venta local')
        sync_cloud.enroll_profile(base2, sur, admin_password, display_name='Food Truck Sur')
        with sync_cloud.open_pos_db(sur) as sdb:
            sdb.execute("UPDATE sync_outbox SET state='PENDING', next_attempt_utc=NULL WHERE state='AUTH_REQUIRED'")
        s_rec = sync_cloud.sync_once(sur)
        rep3 = sync_cloud.http_json(base2, '/api/report', token=admin_token)['vat_summary']
        check(s_rec['ok'] and s_rec['pending'] == 0 and rep3['total'] == 11700 + 4760 + 1190,
              'Rotacion/re-enrolamiento DPAPI recupera envio pendiente sin perdida ni duplicacion')

        (folder / 'resultados.json').write_text(json.dumps({'pass': len(results), 'tests': results}, indent=2), encoding='utf-8')
        print(f'PASS TOTAL {len(results)}')
        return 0
    finally:
        if proc is not None:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except Exception:
                proc.kill()


if __name__ == '__main__':
    raise SystemExit(main())
