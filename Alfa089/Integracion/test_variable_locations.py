"""Pruebas de aceptacion ALFA 0.8.4: cardinalidad variable de locales (LOC-03/LOC-04, LOC-M1 a LOC-M4)."""
import argparse
import json
import subprocess
import sys
import threading
import urllib.error
import urllib.request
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

    def init_local(code, amount, treatment='SIN_CLASIFICAR'):
        run = subprocess.run(
            [str(args.driver.resolve()), '--init-local', str(folder / code), code, str(amount), treatment],
            capture_output=True, text=True, timeout=30
        )
        if run.returncode != 0:
            raise RuntimeError(f'init_local failed for {code}: {run.stderr}')

    def add_sale(code, amount, treatment='KEEP'):
        run = subprocess.run(
            [str(args.driver.resolve()), '--add-sale', str(folder / code), str(amount), treatment],
            capture_output=True, text=True, timeout=30
        )
        if run.returncode != 0:
            raise RuntimeError(f'add_sale failed for {code}: {run.stderr}')

    def expect_http(path, token, data, status_code, name):
        try:
            lab.request(base, path, token, data)
        except urllib.error.HTTPError as e:
            check(e.code == status_code, name)
            return
        check(False, name)

    try:
        # LOC-M1 & LOC-M2: exactamente 2 locales ficticios registrados inicialmente (ningun tercero fijo)
        init_local('CarroNorte', 11900, 'AFECTA')
        init_local('CarroSur', 15000, 'SIN_CLASIFICAR')
        lab.provision(folder, codes=['CarroNorte', 'CarroSur'], display_names={'CarroNorte': 'Food Truck Norte', 'CarroSur': 'Food Truck Sur'})
        keys = lab.load_keys(folder)
        server = lab.Server(folder)
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        base = 'http://127.0.0.1:' + str(server.server_port)

        locs = lab.request(base, '/api/locations', keys['admin'])['locations']
        check([x['code'] for x in locs] == ['CarroNorte', 'CarroSur'] and all(x['business_status'] == 'ACTIVE' for x in locs),
              'LOC-M1: Registro inicial contiene exactamente 2 locales activos')
        expect_http('/api/report?truck=FoodTruck03', keys['admin'], None, 400,
                    'LOC-M1: Local no registrado rechazado (no existen tres fijos)')

        # LOC-M2: Solo CarroNorte envia; CarroSur queda pendiente de primera recepcion sin marcarse inactivo
        check(lab.sync(folder, 'CarroNorte', base) == 0, 'LOC-M2: Sincronizacion de CarroNorte sin pendientes')
        rep_partial = lab.request(base, '/api/report', keys['admin'])
        by_code = {t['label']: t for t in rep_partial['trucks']}
        vs_partial = rep_partial['vat_summary']
        check(
            by_code['CarroSur']['business_status'] == 'ACTIVE'
            and not by_code['CarroSur']['first_sync_received']
            and by_code['CarroSur']['status'] == 'SIN_PRIMERA_RECEPCION'
            and by_code['CarroSur']['credential_state'] == 'VIGENTE',
            'LOC-M2: Local sin primera recepcion sigue ACTIVO y muestra SIN_PRIMERA_RECEPCION'
        )
        check(
            not vs_partial['sync_complete']
            and vs_partial['incomplete']
            and vs_partial['pending_first_sync'] == ['CarroSur']
            and vs_partial['total'] == 11900,
            'LOC-M2: Consolidado de 2 locales queda incompleto si uno aun no envia'
        )

        # LOC-M1 completo: ambos locales sincronizan; tercero inexistente NO impide sync_complete=True
        check(lab.sync(folder, 'CarroSur', base) == 0, 'LOC-M1: Sincronizacion de CarroSur sin pendientes')
        rep_two = lab.request(base, '/api/report', keys['admin'])
        vs_two = rep_two['vat_summary']
        check(
            vs_two['sync_complete']
            and vs_two['registered_count'] == 2
            and vs_two['active_count'] == 2
            and vs_two['inactive_count'] == 0
            and vs_two['total'] == 26900
            and vs_two['known_vat'] == 1900
            and vs_two['unknown'] == 15000
            and vs_two['hypothetical_unknown_19'] == 2395
            and vs_two['purchase_credit'] is None
            and vs_two['approximate_due'] is None,
            'LOC-M1: Con 2 locales registrados y sincronizados sync_complete=True y totales concilian sin exigir un tercero'
        )

        # RBAC: DEVICE no puede registrar locales ni cambiar estado de negocio
        expect_http('/api/locations', keys['CarroNorte'], {'code': 'CarroIntruso'}, 401,
                    'Seguridad: DEVICE no puede registrar locales')
        expect_http('/api/locations/status', keys['CarroNorte'], {'code': 'CarroSur', 'business_status': 'INACTIVE'}, 401,
                    'Seguridad: DEVICE no puede inactivar locales')

        # LOC-M3: Inactivar CarroSur sin borrar historia ni revocar credencial; revocar credencial no inactiva negocio
        inact = lab.request(base, '/api/locations/status', keys['admin'], {'code': 'CarroSur', 'business_status': 'INACTIVE'})
        check(inact['business_status'] == 'INACTIVE' and inact['revision'] == 2 and inact['changed'],
              'LOC-M3: Inactivacion administrativa auditable incrementa revision')
        # Simular antiguedad en CarroSur inactivo para comprobar que historia conciliada sigue diferenciada
        with lab.connect(folder / 'central.sqlite') as db:
            db.execute("UPDATE devices SET pending_at='2001-01-01T00:00:00+00:00' WHERE label='CarroSur'")
        rep_inc = lab.request(base, '/api/report?include_inactive=1', keys['admin'])
        trucks_inc = {t['label']: t for t in rep_inc['trucks']}
        check(
            trucks_inc['CarroSur']['business_status'] == 'INACTIVE'
            and trucks_inc['CarroSur']['credential_state'] == 'VIGENTE'
            and trucks_inc['CarroSur']['total'] == 15000,
            'LOC-M3: Inactivar local conserva historia y mantiene separada la credencial'
        )
        check(
            rep_inc['vat_summary']['total'] == 26900
            and rep_inc['vat_summary']['sync_complete']
            and rep_inc['vat_summary']['excluded_inactive_locations'] == []
            and 'inactivo' in rep_inc['vat_summary']['warning'].lower(),
            'LOC-M3: Con include_inactive=1 incluye historia de inactivo con advertencia explicita'
        )
        rep_exc = lab.request(base, '/api/report?include_inactive=0', keys['admin'])
        check(
            rep_exc['vat_summary']['total'] == 11900
            and rep_exc['vat_summary']['sync_complete']
            and rep_exc['vat_summary']['excluded_inactive_locations'] == ['CarroSur']
            and rep_exc['vat_summary']['known_vat'] == 1900
            and rep_exc['vat_summary']['unknown'] == 0,
            'LOC-M3: Con include_inactive=0 excluye inactivo del total y lo informa en alcance'
        )
        rep_only_inactive = lab.request(base, '/api/report?truck=CarroSur', keys['admin'])
        check(
            rep_only_inactive['vat_summary']['total'] == 15000
            and 'INACTIVO' in rep_only_inactive['vat_summary']['scope'],
            'LOC-M3: Historia de local inactivo sigue consultable individualmente'
        )
        # Operacion tardia en local inactivo se recibe sin perdida ni corrupcion
        add_sale('CarroSur', 2000, 'KEEP')
        check(lab.sync(folder, 'CarroSur', base) == 0, 'LOC-M3: Recepcion tardia de local inactivo se acepta sin perdida')
        check(lab.request(base, '/api/report?truck=CarroSur', keys['admin'])['vat_summary']['total'] == 17000,
              'LOC-M3: Historia de local inactivo refleja operacion tardia sin duplicar')

        # Revocar credencial de CarroNorte NO inactiva el establecimiento
        lab.credential(folder, 'CarroNorte', revoke=True)
        rep_rev = lab.request(base, '/api/report', keys['admin'])
        norte_rev = {t['label']: t for t in rep_rev['trucks']}['CarroNorte']
        check(
            norte_rev['business_status'] == 'ACTIVE'
            and norte_rev['credential_state'] == 'REVOCADA'
            and norte_rev['status'] == 'CREDENCIAL_REVOCADA'
            and not rep_rev['vat_summary']['sync_complete'],
            'LOC-M3: Revocar credencial mantiene establecimiento ACTIVO y marca estado de seguridad aparte'
        )
        lab.credential(folder, 'CarroNorte', revoke=False)
        check(lab.sync(folder, 'CarroNorte', base) == 0, 'LOC-M3: Rotacion restablece transporte de CarroNorte')

        # Reactivar CarroSur
        react = lab.request(base, '/api/locations/status', keys['admin'], {'code': 'CarroSur', 'business_status': 'ACTIVE'})
        check(react['business_status'] == 'ACTIVE' and react['revision'] == 3, 'LOC-M3: Reactivacion auditable de local')

        # LOC-M4: Alta dinamica de un 3ro (API ADMIN) y un 4to (CLI + nueva sesion de credencial) SIN recompilar POS
        init_local('CarroCentro', 1190, 'EXENTA')
        reg3 = lab.request(base, '/api/locations', keys['admin'], {'code': 'CarroCentro', 'display_name': 'Food Truck Centro'})
        check(reg3['created'] and not reg3['idempotent'] and reg3['code'] == 'CarroCentro',
              'LOC-M4: Alta dinamica de 3er local por API ADMIN sin recompilar POS')
        reg3_again = lab.request(base, '/api/locations', keys['admin'], {'code': 'CarroCentro', 'display_name': 'Food Truck Centro'})
        check(not reg3_again['created'] and reg3_again['idempotent'],
              'LOC-M4: Reintento de alta con misma identidad es idempotente')

        # Intento de clonar UUID/codigo en otro local es rechazado (409)
        clone_dir = folder / 'CarroClon'
        clone_dir.mkdir()
        (clone_dir / 'alfa01.sqlite').write_bytes((folder / 'CarroCentro' / 'alfa01.sqlite').read_bytes())
        expect_http('/api/locations', keys['admin'], {'code': 'CarroClon'}, 409,
                    'LOC-M4: Rechaza intento de registrar identidad clonada')

        # Antes de que CarroCentro sincronice: consolidado incompleto, ventas previas intactas
        rep3_pending = lab.request(base, '/api/report', keys['admin'])
        check(
            rep3_pending['vat_summary']['registered_count'] == 3
            and not rep3_pending['vat_summary']['sync_complete']
            and rep3_pending['vat_summary']['pending_first_sync'] == ['CarroCentro']
            and rep3_pending['vat_summary']['total'] == 28900,
            'LOC-M4: 3er local aparece pendiente de primera recepcion sin alterar ventas previas'
        )
        check(lab.sync(folder, 'CarroCentro', base) == 0, 'LOC-M4: 3er local sincroniza con credencial propia')

        # 4to local dado de alta via CLI register-local (enrolamiento offline, exige rotacion/sesion)
        init_local('CarroPlaya', 2380, 'NO_AFECTA')
        cli = subprocess.run(
            [sys.executable, '-B', str(Path(lab.__file__)), 'register-local', str(folder), '--code', 'CarroPlaya', '--name', 'Food Truck Playa'],
            capture_output=True, text=True, timeout=15
        )
        check(cli.returncode == 0 and '"created": true' in cli.stdout,
              'LOC-M4: Alta dinamica de 4to local via CLI register-local')
        # Verificar que expires_at=0 hasta rotar/iniciar sesion
        with lab.connect(folder / 'central.sqlite') as db:
            exp4 = db.execute("SELECT expires_at FROM credentials WHERE subject='CarroPlaya'").fetchone()[0]
        check(exp4 == 0, 'LOC-M4: Enrolamiento CLI exige nueva sesion antes de transmitir')
        lab.credential(folder, 'CarroPlaya', revoke=False)
        check(lab.sync(folder, 'CarroPlaya', base) == 0, 'LOC-M4: 4to local sincroniza tras autorizar sesion')

        # Verificar consolidado final de 4 locales (11900 afecta + 17000 sin clasificar + 1190 exenta + 2380 no afecta = 32470)
        rep4 = lab.request(base, '/api/report', keys['admin'])
        vs4 = rep4['vat_summary']
        check(
            vs4['registered_count'] == 4
            and vs4['included_count'] == 4
            and vs4['sync_complete']
            and vs4['total'] == 32470
            and vs4['taxable'] == 11900
            and vs4['exempt'] == 1190
            and vs4['non_taxable'] == 2380
            and vs4['unknown'] == 17000
            and vs4['known_vat'] == 1900
            and vs4['hypothetical_unknown_19'] == 2395 + 319
            and vs4['by_truck'] == {'CarroNorte': 11900, 'CarroSur': 17000, 'CarroCentro': 1190, 'CarroPlaya': 2380},
            'LOC-M4: Consolidado de 4 locales concilia exactamente sin duplicacion ni perdida'
        )

        # CSV autenticado refleja alcance dinamico
        req = urllib.request.Request(base + '/api/monthly.csv?include_inactive=1', headers={'Authorization': 'Bearer ' + keys['admin']})
        with urllib.request.urlopen(req, timeout=3) as response:
            csv_text = response.read().decode('utf-8-sig')
        check('CarroPlaya' in csv_text and 'registered_count;4' in csv_text and 'NO DETERMINADO' in csv_text,
              'CSV refleja 4 locales registrados y mantiene impuesto/credito NO DETERMINADO')

        # Reinicio de servidor central conserva los 4 locales, auditoria y totales
        port = server.server_port
        server.shutdown()
        server.server_close()
        server = lab.Server(folder, port)
        threading.Thread(target=server.serve_forever, kwargs={'poll_interval': 0.05}, daemon=True).start()
        rep_restart = lab.request(base, '/api/report', keys['admin'])
        with lab.connect(folder / 'central.sqlite') as db:
            audit_rows = db.execute("SELECT count(*) FROM audit WHERE action LIKE 'REGISTER_LOCATION:%' OR action LIKE 'LOCATION_STATUS:%'").fetchone()[0]
        check(
            rep_restart['vat_summary']['registered_count'] == 4
            and rep_restart['vat_summary']['total'] == 32470
            and audit_rows >= 6,
            'Reinicio central conserva 4 locales registrados, totales y auditoria administrativa'
        )

        # ALFA 0.8.6: Anulacion offline en CarroPlaya + sincronizacion SALE_VOIDED idempotente sin borrar SALE_CONFIRMED
        run_void = subprocess.run(
            [str(args.driver.resolve()), '--void-last-and-waste', str(folder / 'CarroPlaya'), 'Error de prueba offline'],
            capture_output=True, text=True, timeout=30
        )
        check(run_void.returncode == 0, 'Anulacion offline ejecutada en CarroPlaya')
        check(lab.sync(folder, 'CarroPlaya', base) == 0, 'Sincronizacion de SALE_VOIDED sin pendientes')
        rep_void = lab.request(base, '/api/report', keys['admin'])
        vs_void = rep_void['vat_summary']
        with lab.connect(folder / 'central.sqlite') as db:
            sale_events_playa = db.execute("SELECT count(*) FROM events e JOIN devices d ON d.device_id=e.device_id WHERE d.label='CarroPlaya' AND e.type='SALE_CONFIRMED'").fetchone()[0]
            void_events_playa = db.execute("SELECT count(*) FROM events e JOIN devices d ON d.device_id=e.device_id WHERE d.label='CarroPlaya' AND e.type='SALE_VOIDED'").fetchone()[0]
        check(
            vs_void['total'] == 30090
            and vs_void['voided_sales'] == 1
            and vs_void['voided_gross'] == 2380
            and vs_void['sync_complete']
            and sale_events_playa == 1
            and void_events_playa == 1,
            'Central descuenta venta anulada, conserva SALE_CONFIRMED original y concilia stream completo'
        )
        # Reenvio de SALE_VOIDED es idempotente
        with lab.connect(folder / 'CarroPlaya' / 'alfa01.sqlite') as db:
            db.execute("UPDATE sync_outbox SET state='PENDING', next_attempt_utc=NULL WHERE type='SALE_VOIDED'")
        check(lab.sync(folder, 'CarroPlaya', base) == 0 and lab.request(base, '/api/report', keys['admin'])['vat_summary']['total'] == 30090,
              'Reenvio de SALE_VOIDED es idempotente sin descontar dos veces')

        (folder / 'resumen_locales_variables.json').write_text(json.dumps(rep_void['vat_summary'], indent=2, ensure_ascii=False), encoding='utf-8')
    finally:
        if server:
            server.shutdown()
            server.server_close()
        (folder / 'resultados.json').write_text(json.dumps(results, indent=2, ensure_ascii=False), encoding='utf-8')
    print('PASS TOTAL ' + str(len(results)))


if __name__ == '__main__':
    main()
