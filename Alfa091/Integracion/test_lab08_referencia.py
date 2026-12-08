"""Integracion real HTTP/SQLite con datos ficticios C#. Cada corrida requiere carpeta nueva."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import threading
import time
import urllib.error
import uuid
import lab
import sys


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('folder',type=lab.inside)
    parser.add_argument('driver',type=Path)
    args=parser.parse_args()
    folder=args.folder
    folder.mkdir(parents=True,exist_ok=False)
    results=[]
    def check(condition,name):
        if not condition:
            results.append({'test':name,'result':'FAIL'})
            raise AssertionError(name)
        results.append({'test':name,'result':'PASS'})
        print('PASS '+name,flush=True)
    def sql(path,query,params=()):
        with lab.connect(path) as db:
            return db.execute(query,params).fetchone()[0]
    def local(label):
        return folder/label/'alfa01.sqlite'
    server=None
    def start(port=0):
        nonlocal server
        server=lab.Server(folder,port)
        thread=threading.Thread(target=server.serve_forever,kwargs={'poll_interval':0.05},daemon=True)
        thread.start()
        return 'http://127.0.0.1:'+str(server.server_port)
    def stop():
        nonlocal server
        server.shutdown();server.server_close();server=None
    def due():
        for label in lab.LABELS:
            with lab.connect(local(label)) as db:
                db.execute('UPDATE sync_outbox SET next_attempt_utc=NULL')
    try:
        proc=subprocess.run([str(args.driver.resolve()),str(folder)],capture_output=True,text=True,timeout=30)
        (folder/'driver_stdout.txt').write_text(proc.stdout,encoding='utf-8')
        (folder/'driver_stderr.txt').write_text(proc.stderr,encoding='utf-8')
        check(proc.returncode==0,'C# tres bases: ventas/reintento/rollback de venta y outbox')
        before={label:sql(local(label),'SELECT sum(total) FROM sales') for label in lab.LABELS}
        historical={label:sql(local(label),'SELECT group_concat(fingerprint) FROM sales') for label in lab.LABELS}
        check(len({str(local(x)) for x in lab.LABELS})==3,'Tres SQLite independientes')
        lab.provision(folder)
        keys=dict(lab.load_keys(folder))
        # Puerto reservado y cerrado: desconexion real.
        base=start();port=server.server_port;stop()
        for label in lab.LABELS:
            check(lab.sync(folder,label,base)==4,'Offline conserva cuatro pendientes '+label)
            check(sql(local(label),'SELECT max(attempts) FROM sync_outbox')==1,'Backoff durable '+label)
        due();base=start(port)
        # Confirma central, cierra socket antes del ACK; worker no puede saber si se acepto.
        server.drop_ack=True
        lab.sync(folder,'FoodTruck01',base)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==1,'Interrupcion despues de commit central antes del ACK')
        check(sql(local('FoodTruck01'),"SELECT count(*) FROM sync_outbox WHERE state='ACKNOWLEDGED'")==0,'ACK perdido no se inventa localmente')
        due()
        # Lote acotado a dos simula interrupcion a mitad de envio.
        lab.sync(folder,'FoodTruck01',base,limit=2)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==2,'Reintento deduplica evento y lote parcial')
        stop();base=start(port)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==2,'Reinicio central conserva recibos')
        for label in lab.LABELS:
            check(lab.sync(folder,label,base)==0,'Reconecta y confirma todos '+label)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==12,'Central doce ventas sin perdida ni duplicacion')
        with lab.connect(local('FoodTruck01')) as db:
            row=db.execute('SELECT * FROM sync_outbox ORDER BY sequence LIMIT 1').fetchone()
            event={k:row[k] for k in lab.FIELDS}
        first=lab.request(base,'/api/event',keys['FoodTruck01'],event)
        second=lab.request(base,'/api/event',keys['FoodTruck01'],event)
        check(first==second,'Recepcion repetida devuelve mismo recibo')
        def denied(path,token,data,code,name):
            try:
                lab.request(base,path,token,data)
            except urllib.error.HTTPError as e:
                check(e.code==code,name);return
            check(False,name)
        changed=dict(event);changed['occurred_utc']='2026-01-01T00:00:00+00:00'
        denied('/api/event',keys['FoodTruck01'],changed,409,'Mismo UUID diferente metadata conflicto visible')
        changed=dict(event);changed['payload']='{"total":1,"lines":[]}'
        changed['payload_hash']=lab.digest(changed['payload'])
        denied('/api/event',keys['FoodTruck01'],changed,409,'Payload distinto no altera historico')
        denied('/api/event',keys['FoodTruck02'],event,409,'Instalacion no puede suplantar otro origen')
        denied('/api/report',keys['FoodTruck01'],None,401,'Rol DEVICE no puede consultar administracion')
        denied('/api/event',keys['admin'],event,401,'Rol ADMIN no puede transmitir ventas')
        denied('/api/report','invalida',None,401,'Consulta sin credencial valida rechazada')
        lab.credential(folder,'FoodTruck03',True)
        denied('/api/event',keys['FoodTruck03'],event,401,'Revocacion inmediata servidor')
        lab.credential(folder,'FoodTruck03')
        denied('/api/event',keys['FoodTruck03'],event,401,'Rotacion invalida credencial anterior')
        data=lab.request(base,'/api/report',keys['admin'])
        check(data['total']==sum(before.values()),'Conciliacion consolidada exacta')
        for item in data['trucks']:
            label=item['label']
            check(item['total']==before[label] and item['sales']==4,'Conciliacion por origen '+label)
            check(item['pending']==0 and item['last_success'] is not None,'Estado ultima conexion y pendientes '+label)
            check(sql(local(label),'SELECT group_concat(fingerprint) FROM sales')==historical[label],'Historico inmutable '+label)
            check(sql(local(label),'PRAGMA integrity_check')=='ok','Integridad final '+label)
        check(not data['realtime'] and data['unclassified']==12000,'Advertencia de antiguedad y clasificacion IVA')
        check(data['estimated_vat']==11400,'IVA estimado snapshots 19% por venta')
        check(sum(data['daily'].values())==data['total'] and sum(data['monthly'].values())==data['total'],'Reportes diario y mensual concilian')
        check(len(data['errors'])>=3,'Historial errores tecnicos sin payload')
        check(sql(folder/'central.sqlite','PRAGMA integrity_check')=='ok','Integridad central final')
        # Restaurar un snapshot del local enviado debe permitir reenvio con mismo UUID.
        with lab.connect(local('FoodTruck01')) as db:
            db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL")
        check(lab.sync(folder,'FoodTruck01',base)==0 and sql(folder/'central.sqlite','SELECT count(*) FROM events')==12,'Reenvio de perfil recuperado sin duplicados')
        persisted=(folder/'central.sqlite').read_bytes()
        check(all(v.encode() not in persisted for v in keys.values()) and not (folder/'privado.dpapi').exists(),'Credenciales solo memoria; servidor persiste hashes')
        check(sql(folder/'central.sqlite','SELECT count(*) FROM audit')>0,'Auditoria de aceptacion consultas y revocacion')
        stop()
        proc=subprocess.Popen([sys.executable,'-B',str(Path(lab.__file__).resolve()),'serve',str(folder),'--port',str(port)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        try:
            for attempt in range(50):
                try:
                    restarted=lab.request(base,'/api/report',keys['admin']);break
                except OSError:
                    time.sleep(0.1)
            else:
                raise AssertionError('Servidor reiniciado no responde')
            check(restarted['total']==sum(before.values()),'Reinicio central en nuevo proceso conserva autenticacion y totales')
            check(lab.request(base,'/api/event',keys['FoodTruck01'],event)==first,'Nuevo proceso conserva recibo idempotente')
        finally:
            proc.terminate();proc.wait(timeout=5)
        # Camino real de sesion: getpass sustituido solo en proceso hijo de prueba;
        # clave aleatoria por pipe anonimo, nunca argumento/archivo/log.
        password=lab.secrets.token_urlsafe(32)
        code="import sys; from unittest.mock import patch; sys.path.insert(0,sys.argv[1]); import lab; password=sys.stdin.readline().rstrip('\\n'); folder=sys.argv[2]; port=sys.argv[3]; sys.argv=['lab.py','session',folder,'--port',port];\nwith patch('getpass.getpass',return_value=password): lab.main()"
        proc=subprocess.Popen([sys.executable,'-B','-c',code,str(Path(lab.__file__).parent),str(folder),str(port)],stdin=subprocess.PIPE,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,text=True)
        proc.stdin.write(password+'\n');proc.stdin.close()
        try:
            with lab.connect(folder/'central.sqlite') as db:
                salt=bytes.fromhex(db.execute("SELECT value FROM metadata WHERE key='admin_salt'").fetchone()[0])
            admin_token=lab.hashlib.pbkdf2_hmac('sha256',password.encode(),salt,200000).hex()
            for attempt in range(50):
                try:
                    session_report=lab.request(base,'/api/report',admin_token);break
                except OSError:
                    time.sleep(0.1)
            else:
                raise AssertionError('Sesion no responde')
            check(session_report['total']==sum(before.values()),'Sesion foreground autentica clave derivada y conserva consolidado')
            denied('/api/report',keys['admin'],None,401,'Nueva sesion revoca ADMIN previo')
        finally:
            proc.terminate();proc.wait(timeout=5)
        (folder/'reporte_ficticio.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
    finally:
        if server:
            stop()
        (folder/'resultados.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
    print('PASS TOTAL '+str(len(results)))


if __name__=='__main__':
    main()
