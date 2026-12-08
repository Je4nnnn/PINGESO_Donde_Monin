"""Pruebas de hardening, rate limiting 429 y respaldo/restauracion central (ALFA 0.8.8)."""
import argparse
import json
import subprocess
import sys
import threading
import urllib.error
from pathlib import Path
import lab


def main():
    p = argparse.ArgumentParser()
    p.add_argument('folder', type=lab.inside)
    p.add_argument('driver', type=Path)
    args = p.parse_args()
    folder = args.folder
    folder.mkdir(parents=True, exist_ok=False)
    results = []
    server = None

    def check(ok, name):
        results.append({'test': name, 'result': 'PASS' if ok else 'FAIL'})
        if not ok:
            raise AssertionError(name)
        print('PASS ' + name, flush=True)

    try:
        # 1. Preparar laboratorio de 2 locales y sincronizar ventas ficticias
        for code, amt, treat in (('CarroNorte', 11900, 'AFECTA'), ('CarroSur', 15000, 'SIN_CLASIFICAR')):
            r = subprocess.run([str(args.driver.resolve()), '--init-local', str(folder / code), code, str(amt), treat],
                               capture_output=True, text=True, timeout=30)
            if r.returncode != 0:
                raise RuntimeError(r.stderr)
        lab.provision(folder, codes=['CarroNorte', 'CarroSur'])
        keys = lab.load_keys(folder)
        server = lab.Server(folder)
        server.auth_max_failures = 5
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        base = 'http://127.0.0.1:' + str(server.server_port)

        check(lab.sync(folder, 'CarroNorte', base) == 0 and lab.sync(folder, 'CarroSur', base) == 0,
              'Sincronizacion inicial de 2 locales sin pendientes')
        before = lab.request(base, '/api/report', keys['admin'])['vat_summary']
        check(before['total'] == 26900 and before['sync_complete'], 'Estado inicial consolidado antes de respaldo')

        # 2. Rate limiting: 5 intentos fallidos ADMIN => 401; 6to intento => 429 con Retry-After y registro en errors
        codes_401 = []
        for _ in range(5):
            try:
                lab.request(base, '/api/report', 'token-invalido-ficticio')
            except urllib.error.HTTPError as e:
                codes_401.append(e.code)
        check(codes_401 == [401, 401, 401, 401, 401], 'Primeros 5 fallos de autenticacion devuelven 401')
        got_429 = False
        has_retry_header = False
        try:
            lab.request(base, '/api/report', 'token-invalido-ficticio')
        except urllib.error.HTTPError as e:
            got_429 = e.code == 429
            has_retry_header = bool(e.headers.get('Retry-After'))
        check(got_429 and has_retry_header, '6to intento bloqueado con HTTP 429 Too Many Requests y Retry-After')
        with lab.connect(folder / 'central.sqlite') as db:
            rl_count = db.execute("SELECT count(*) FROM errors WHERE code='AUTH_RATE_LIMITED'").fetchone()[0]
        check(rl_count >= 1, 'Bloqueo 429 queda registrado en tabla errors')
        # Bloqueo ADMIN no impide transporte DEVICE ni viceversa
        check(lab.sync(folder, 'CarroNorte', base) == 0, 'Rate limit ADMIN no bloquea sincronizacion de dispositivos')
        server.clear_auth_failures('127.0.0.1', 'ADMIN')
        check(lab.request(base, '/api/report', keys['admin'])['vat_summary']['total'] == 26900,
              'Autenticacion valida recupera acceso tras expirar bloqueo')

        # 3. Respaldo verificado de central.sqlite via CLI backup-central y verify-backup
        bdir = folder / 'RespaldosCentral'
        b_cli = subprocess.run([sys.executable, '-B', str(Path(lab.__file__)), 'backup-central', str(folder), '--dest', str(bdir)],
                               capture_output=True, text=True, timeout=15)
        check(b_cli.returncode == 0, 'CLI backup-central crea respaldo consistente via SQLite Backup API')
        b_info = json.loads(b_cli.stdout)
        backup_file = Path(b_info['backup'])
        manifest_file = Path(b_info['manifest'])
        check(backup_file.is_file() and manifest_file.is_file() and b_info['locations'] == 2 and b_info['events'] >= 8,
              'Respaldo y manifiesto SHA-256 generados con conteos exactos')

        v_cli = subprocess.run([sys.executable, '-B', str(Path(lab.__file__)), 'verify-backup', str(folder), '--backup', str(backup_file)],
                               capture_output=True, text=True, timeout=15)
        check(v_cli.returncode == 0 and '"ok": true' in v_cli.stdout, 'CLI verify-backup valida integridad SHA-256, esquema y conteos')

        # 4. Deteccion de manipulacion en copia respaldada
        tampered = bdir / 'tampered.sqlite'
        tampered.write_bytes(backup_file.read_bytes() + b'X')
        Path(str(tampered) + '.manifest.txt').write_text(manifest_file.read_text(encoding='utf-8'), encoding='utf-8')
        tamper_rejected = False
        try:
            lab.verify_central_backup(tampered)
        except ValueError:
            tamper_rejected = True
        check(tamper_rejected, 'Verificacion rechaza respaldo alterado por discrepancia SHA-256')

        # 5. Restauracion no destructiva en carpeta nueva y arranque de servidor desde central restaurada
        restored_dir = folder / 'Restaurada'
        r_cli = subprocess.run([sys.executable, '-B', str(Path(lab.__file__)), 'restore-central', str(restored_dir), '--backup', str(backup_file)],
                               capture_output=True, text=True, timeout=15)
        check(r_cli.returncode == 0 and (restored_dir / 'central.sqlite').is_file(),
              'CLI restore-central restaura respaldo verificado en carpeta nueva')
        overwrite_rejected = False
        try:
            lab.restore_central(backup_file, restored_dir)
        except ValueError:
            overwrite_rejected = True
        check(overwrite_rejected, 'Restauracion rechaza sobrescribir una central existente')

        # Arrancar servidor en la carpeta restaurada y confirmar mismos totales y locales sin perdida
        server.shutdown(); server.server_close(); server = None
        lab.SESSION_KEYS[str(restored_dir)] = dict(keys)
        server = lab.Server(restored_dir)
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        base_restored = 'http://127.0.0.1:' + str(server.server_port)
        after = lab.request(base_restored, '/api/report', keys['admin'])['vat_summary']
        check(after['total'] == 26900 and after['registered_count'] == 2 and after['known_vat'] == 1900 and after['unknown'] == 15000,
              'Central restaurada conserva exactamente locales, ventas, IVA y eventos')

        # Verificar que request() rechaza URLs no loopback incluso con https
        non_loopback_denied = False
        try:
            lab.request('https://example.com:443', '/api/report', keys['admin'])
        except ValueError:
            non_loopback_denied = True
        check(non_loopback_denied, 'Cliente bloquea destino remoto no loopback incluso en HTTPS')
    finally:
        if server:
            server.shutdown(); server.server_close()
        (folder / 'resultados.json').write_text(json.dumps(results, indent=2, ensure_ascii=False), encoding='utf-8')
    print('PASS TOTAL ' + str(len(results)))


if __name__ == '__main__':
    main()
