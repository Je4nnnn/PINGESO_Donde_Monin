"""Aceptacion 0.8.2: SQLite/HTTP/procesos reales con datos exclusivamente ficticios."""
import argparse
import copy
import csv
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import socket
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request
import uuid
from unittest.mock import patch
import lab


def main():
    parser=argparse.ArgumentParser();parser.add_argument('folder',type=lab.inside);parser.add_argument('driver',type=Path)
    args=parser.parse_args();folder=args.folder;folder.mkdir(parents=True,exist_ok=False)
    results=[];server=None
    def check(ok,name):
        results.append({'test':name,'result':'PASS' if ok else 'FAIL'})
        if not ok: raise AssertionError(name)
        print('PASS '+name,flush=True)
    def sql(path,query,params=()):
        with lab.connect(path) as db: return db.execute(query,params).fetchone()[0]
    def local(label): return folder/label/'alfa01.sqlite'
    def start(port=0):
        nonlocal server
        server=lab.Server(folder,port);threading.Thread(target=server.serve_forever,kwargs={'poll_interval':0.05},daemon=True).start()
        return 'http://127.0.0.1:'+str(server.server_port)
    def stop():
        nonlocal server
        server.shutdown();server.server_close();server=None
    def due():
        for label in lab.LABELS:
            with lab.connect(local(label)) as db: db.execute("UPDATE sync_outbox SET next_attempt_utc=NULL WHERE state='PENDING'")
    def events(label):
        with lab.connect(local(label)) as db:
            return [{k:r[k] for k in lab.FIELDS} for r in db.execute('SELECT * FROM sync_outbox ORDER BY sequence')]
    def denied(path,token,data,status,name):
        try: lab.request(base,path,token,data)
        except urllib.error.HTTPError as error:
            check(error.code==status,name);return
        check(False,name)
    try:
        proc=subprocess.run([str(args.driver.resolve()),str(folder)],capture_output=True,text=True,timeout=45)
        (folder/'driver_stdout.txt').write_text(proc.stdout,encoding='utf-8');(folder/'driver_stderr.txt').write_text(proc.stderr,encoding='utf-8')
        check(proc.returncode==0 and 'PASS TOTAL 54' in proc.stdout,'Driver C#: 54 comprobaciones atomicidad, POS reiniciado y cinco entidades')
        with (folder/'expected.tsv').open() as f: expected={r['local']:{k:int(v) for k,v in r.items() if k!='local'} for r in csv.DictReader(f,delimiter='\t')}
        before={label:sql(local(label),'SELECT group_concat(fingerprint) FROM sales') for label in lab.LABELS}
        for label in lab.LABELS:
            check(sql(local(label),'SELECT count(*) FROM sales')==6,'Seis ventas offline con reinicios '+label)
            check(sql(local(label),'SELECT count(*) FROM sync_outbox')==29,'29 eventos atómicos persistentes '+label)
        lab.provision(folder);keys=dict(lab.load_keys(folder))
        base=start();port=server.server_port;stop()
        for label in lab.LABELS:
            check(lab.sync(folder,label,base)==29,'Desconexion conserva todas las entidades '+label)
            attempts=sql(local(label),'SELECT attempts FROM sync_outbox WHERE sequence=1')
            # La llamada de estado offline tambien consume tiempo. Fijar reloj futuro
            # del fixture evita confundir latencia de Windows con backoff incumplido.
            with lab.connect(local(label)) as db: db.execute("UPDATE sync_outbox SET next_attempt_utc=? WHERE attempts>0",(str(time.time()+60),))
            lab.sync(folder,label,base)
            check(sql(local(label),'SELECT attempts FROM sync_outbox WHERE sequence=1')==attempts,'Backoff por evento no reintenta antes de plazo '+label)
        due();base=start(port)
        server.drop_ack=True;lab.sync(folder,'FoodTruck01',base)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==1,'Commit central confirmado antes de corte de socket')
        check(sql(local('FoodTruck01'),"SELECT count(*) FROM sync_outbox WHERE state='ACKNOWLEDGED'")==0,'ACK perdido permanece pendiente')
        due();lab.sync(folder,'FoodTruck01',base,limit=7)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==7,'Lote parcial y reenvio deduplicado')
        partial=lab.request(base,'/api/report',keys['admin'])['trucks'][0]
        check(not partial['stream_complete'] and partial['sequence_gaps']==22,'Panel conoce secuencias faltantes, no declara completo')
        stop();base=start(port)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==7,'Reinicio central conserva siete recibos')
        # Recepcion invertida: corte y catalogo nuevo llegan antes que ventas/apertura/INIT.
        for label in lab.LABELS:
            for event in reversed(events(label)):
                lab.request(base,'/api/event',keys[label],event)
            check(sql(folder/'central.sqlite','SELECT count(*) FROM events WHERE device_id=?',(events(label)[0]['device_id'],))==29,'Acepta desorden sin duplicar '+label)
            check(lab.sync(folder,label,base)==0,'Reintento obtiene ACK persistente '+label)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==87,'87 eventos exactos sin perdida ni duplicacion')
        # Un ACK valido debe ser monotono aunque otro worker falle mas tarde.
        original=lab.request
        with lab.connect(local('FoodTruck01')) as db: db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL WHERE sequence=1")
        def late_failure(endpoint,path,token,data=None):
            reply=original(endpoint,path,token,data)
            if path=='/api/event':
                with lab.connect(local('FoodTruck01')) as db:
                    db.execute("UPDATE sync_outbox SET state='ACKNOWLEDGED' WHERE event_id=?",(data['event_id'],))
                raise urllib.error.URLError('FALLO_FICTICIO_TARDIO')
            return reply
        with patch('lab.request',side_effect=late_failure): lab.sync(folder,'FoodTruck01',base)
        check(sql(local('FoodTruck01'),"SELECT state FROM sync_outbox WHERE sequence=1")=='ACKNOWLEDGED','Fallo tardio de worker no degrada ACK persistente')
        with lab.connect(local('FoodTruck01')) as db: db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL WHERE sequence=1")
        def bad_receipt(endpoint,path,token,data=None):
            reply=original(endpoint,path,token,data)
            if path=='/api/event': reply['receipt']=str(uuid.UUID(int=0))
            return reply
        with patch('lab.request',side_effect=bad_receipt): lab.sync(folder,'FoodTruck01',base)
        check(sql(local('FoodTruck01'),"SELECT state FROM sync_outbox WHERE sequence=1")=='PENDING','ACK con recibo nulo no se confirma')
        due();check(lab.sync(folder,'FoodTruck01',base)==0,'Recuperacion de ACK invalido reutiliza recibo central')
        event=next(e for e in events('FoodTruck01') if e['type']=='SALE_CONFIRMED')
        receipt=lab.request(base,'/api/event',keys['FoodTruck01'],event)
        check(lab.request(base,'/api/event',keys['FoodTruck01'],event)==receipt,'Duplicado devuelve mismo recibo')
        changed=dict(event,event_id=str(uuid.uuid4()))
        denied('/api/event',keys['FoodTruck01'],changed,409,'Misma secuencia con UUID distinto rechazada')
        changed=dict(event,event_id=str(uuid.uuid4()),sequence=10001)
        denied('/api/event',keys['FoodTruck01'],changed,409,'Misma venta con nuevo UUID y secuencia rechazada')
        changed=dict(event,occurred_utc='2026-01-01T00:00:00+00:00')
        denied('/api/event',keys['FoodTruck01'],changed,409,'Mismo UUID con metadata alterada rechazado')
        for invalid,name in (({'unexpected':'private'},'Campos no permitidos'),([], 'Payload lista'),(None,'Payload null')):
            changed=dict(event,payload=json.dumps(invalid));changed['payload_hash']=lab.digest(changed['payload'])
            denied('/api/event',keys['FoodTruck01'],changed,409,name+' sin mutacion central')
        changed=dict(event);p=json.loads(changed['payload']);p['payment']['cash']+=1;changed['payload']=json.dumps(p);changed['payload_hash']=lab.digest(changed['payload'])
        denied('/api/event',keys['FoodTruck01'],changed,409,'Pago inconsistente rechazado')
        denied('/api/event',keys['FoodTruck02'],event,409,'Suplantacion de origen rechazada')
        denied('/api/report',keys['FoodTruck01'],None,401,'DEVICE no consulta administracion')
        denied('/api/event',keys['admin'],event,401,'ADMIN no ingresa operaciones')
        denied('/api/report','invalid',None,401,'Autenticacion administrativa requerida')
        # Repeticiones y lectores/escritores simultaneos.
        def task(n):
            if n%2: return lab.request(base,'/api/event',keys['FoodTruck01'],event)['receipt']==receipt['receipt']
            return lab.request(base,'/api/report',keys['admin'])['total']==sum(x['total'] for x in expected.values())
        with ThreadPoolExecutor(max_workers=8) as pool: check(all(pool.map(task,range(32))),'32 consultas y duplicados concurrentes consistentes')
        data=lab.request(base,'/api/report',keys['admin'])
        check(data['total']==sum(x['total'] for x in expected.values())==119100,'Consolidado de 18 ventas concilia origen')
        check(data['estimated_vat']==sum(x['vat'] for x in expected.values())==12540,'IVA coincide con Reportes C# por venta y tasa')
        check(data['unclassified']==12000 and data['taxable']+data['exempt']+data['unclassified']==data['total'],'Clasificacion completa sin inventar IVA desconocido')
        check(sum(data['daily'].values())==data['total'] and sum(data['monthly'].values())==data['total'],'Diario y mensual concilian')
        for truck in data['trucks']:
            label=truck['label'];exp=expected[label]
            check(truck['sales']==6 and truck['total']==exp['total'] and truck['sales_reconciled'],'Conciliacion ventas '+label)
            check(truck['stream_complete'] and truck['sequence_gaps']==0 and truck['pending']==0,'Stream completo conocido '+label)
            check(all(truck['payments'][k]==exp[k] for k in ('cash','card','transfer')) and truck['payments']['unspecified']==0,'Medios de pago '+label)
            stock={r['code']:r for r in truck['inventory']}
            check(stock['TEST-A']['quantity']==exp['stockA'] and stock['TEST-B']['quantity']==exp['stockB'] and all(r['verified'] for r in stock.values()),'Saldos independientes con kardex validado '+label)
            check(len(truck['shifts'])==1 and truck['shifts'][0]['reconciled'] and truck['shifts'][0]['closure']['expected']==exp['expected'],'Corte y turno conciliado '+label)
            product=next(p for p in truck['products'] if p['code']=='TEST-A')
            check(product['price']==9999 and product['revision']==2,'Catalogo observado usa secuencia origen, no llegada '+label)
            check(sql(local(label),'SELECT group_concat(fingerprint) FROM sales')==before[label],'Historicos sin modificar '+label)
            check(sql(local(label),'PRAGMA integrity_check')=='ok','Integridad SQLite '+label)
        check(sum(data['payments'].values())==data['total'],'Medios de pago consolidados concilian')
        # El limite por venta no debe confundirse con el acumulado de un turno.
        cut=next(e for e in events('FoodTruck01') if e['type']=='CASH_CLOSE')
        payload=json.loads(cut['payload']);payload.update(opening=0,gross=2*10**12,sales=2,cash=2*10**12,card=0,transfer=0,entries=0,exits=0,expected=2*10**12,counted=10**12,difference=-10**12)
        cut=dict(cut,payload=json.dumps(payload));cut['payload_hash']=lab.digest(cut['payload'])
        with lab.connect(folder/'central.sqlite') as db: device=db.execute("SELECT * FROM devices WHERE label='FoodTruck01'").fetchone()
        lab.validate_event(cut,device)
        check(True,'Contrato de corte admite acumulados Int64 mayores al limite por venta')
        payload['gross']=2**63;cut['payload']=json.dumps(payload);cut['payload_hash']=lab.digest(cut['payload'])
        overflow=False
        try: lab.validate_event(cut,device)
        except ValueError: overflow=True
        check(overflow,'Contrato de corte rechaza desbordamiento Int64')
        check(not data['realtime'],'Panel nunca promete tiempo real')
        with lab.connect(folder/'central.sqlite') as db: db.execute("UPDATE devices SET highwater=7 WHERE label='FoodTruck01'")
        old_snapshot=lab.request(base,'/api/report',keys['admin'])['trucks'][0]
        check(not old_snapshot['stream_complete'] and all(i['quantity'] is None for i in old_snapshot['inventory']),'Informe anterior al ultimo evento no certifica stock completo')
        lab.sync(folder,'FoodTruck01',base)
        check(lab.request(base,'/api/report',keys['admin'])['trucks'][0]['stream_complete'],'Nuevo estado coherente habilita saldos conciliados')
        with lab.connect(folder/'central.sqlite') as db: db.execute("UPDATE devices SET pending_at='2001-01-01T00:00:00+00:00' WHERE label='FoodTruck02'")
        stale=lab.request(base,'/api/report',keys['admin'])['trucks'][1]
        check(stale['status']=='INFORMACION_ANTIGUA','Antiguedad visible aunque pendientes conocidos sean cero')
        # Estado AUTH_REQUIRED, sin mutar operaciones; rotacion explicita lo distingue de conflicto.
        with lab.connect(local('FoodTruck03')) as db: db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL")
        lab.credential(folder,'FoodTruck03',True);lab.sync(folder,'FoodTruck03',base)
        check(sql(local('FoodTruck03'),"SELECT count(*) FROM sync_outbox WHERE state='AUTH_REQUIRED'")==1,'Revocacion deja transporte en AUTH_REQUIRED sin perder venta')
        denied('/api/event',keys['FoodTruck03'],event,401,'Credencial revocada rechazada')
        check(lab.request(base,'/api/report',keys['admin'])['trucks'][2]['credential_state']=='REVOCADA','Panel informa revocacion conocida')
        lab.credential(folder,'FoodTruck03');denied('/api/event',keys['FoodTruck03'],event,401,'Token previo no revive al rotar')
        with lab.connect(local('FoodTruck03')) as db: db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL WHERE state='AUTH_REQUIRED'")
        check(lab.sync(folder,'FoodTruck03',base)==0,'Rotacion y revision reenvian sin duplicar')
        # Error semantico queda en revision, separado de transporte y credenciales.
        with lab.connect(local('FoodTruck02')) as db: db.execute("UPDATE sync_outbox SET state='FAILED_REVIEW' WHERE sequence=1")
        lab.sync(folder,'FoodTruck02',base)
        revised=lab.request(base,'/api/report',keys['admin'])['trucks'][1]
        check(revised['failed']==1 and not revised['stream_complete'] and revised['status']=='REQUIERE_REVISION','Conflicto no se reintenta ni oculta en panel')
        with lab.connect(local('FoodTruck02')) as db: db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL WHERE sequence=1")
        lab.sync(folder,'FoodTruck02',base)
        denied('/api/status',keys['FoodTruck01'],{'pending':0,'failed':0,'highwater':1,'sales_total':0,'sales_count':0},409,'Rollback de secuencia informado requiere revision')
        # Validez limitada y permisos por rol.
        with lab.connect(folder/'central.sqlite') as db: db.execute("UPDATE credentials SET expires_at=0 WHERE subject='admin'")
        denied('/api/report',keys['admin'],None,401,'Credencial administrativa expirada rechazada')
        lab.credential(folder,'admin');keys['admin']=lab.load_keys(folder)['admin']
        check(sql(folder/'central.sqlite','PRAGMA integrity_check')=='ok','Integridad central tras conflictos y concurrencia')
        persisted=(folder/'central.sqlite').read_bytes()
        check(all(v.encode() not in persisted for v in lab.load_keys(folder).values()),'Sin tokens planos persistidos')
        # Reinicio en proceso nuevo: servidor sin acceso a secretos de worker.
        stop();proc=subprocess.Popen([sys.executable,'-B',str(Path(lab.__file__)),'serve',str(folder),'--port',str(port)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        try:
            for attempt in range(50):
                try: restarted=lab.request(base,'/api/report',keys['admin']);break
                except OSError: time.sleep(.1)
            else: raise AssertionError('Servidor no reinicio')
            check(restarted['total']==119100 and sql(folder/'central.sqlite','SELECT count(*) FROM events')==87,'Nuevo proceso conserva todas las entidades y ventas')
            check(lab.request(base,'/api/event',keys['FoodTruck01'],event)==receipt,'Nuevo proceso conserva confirmacion durable')
        finally: proc.terminate();proc.wait(timeout=5)
        # Sesion real con entrada simulada por pipe solo dentro del fixture.
        lab.credential(folder,'FoodTruck03',True)
        password=lab.secrets.token_urlsafe(32)
        code="import sys;from unittest.mock import patch;sys.path.insert(0,sys.argv[1]);import lab;p=sys.stdin.readline().rstrip('\\n');f=sys.argv[2];port=sys.argv[3];sys.argv=['lab.py','session',f,'--port',port];\nwith patch('getpass.getpass',return_value=p):lab.main()"
        proc=subprocess.Popen([sys.executable,'-B','-c',code,str(Path(lab.__file__).parent),str(folder),str(port)],stdin=subprocess.PIPE,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,text=True)
        proc.stdin.write(password+'\n');proc.stdin.close()
        with lab.connect(folder/'central.sqlite') as db: salt=bytes.fromhex(db.execute("SELECT value FROM metadata WHERE key='admin_salt'").fetchone()[0])
        token=lab.hashlib.pbkdf2_hmac('sha256',password.encode(),salt,200000).hex()
        try:
            for attempt in range(50):
                try: final=lab.request(base,'/api/report',token);break
                except OSError: time.sleep(.1)
            else: raise AssertionError('Sesion no inicio')
            check(final['total']==119100,'Sesion foreground autentica sin secreto persistente')
            check(final['trucks'][2]['credential_state']=='REVOCADA','Nueva sesion conserva revocacion de instalacion')
            denied('/api/report',keys['admin'],None,401,'Sesion nueva invalida ADMIN anterior')
            # Puerto reservado antes de rotar impide romper la sesion activa.
            second=subprocess.run([sys.executable,'-B',str(Path(lab.__file__)),'session',str(folder),'--port',str(port)],stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,timeout=5)
            check(second.returncode!=0 and lab.request(base,'/api/report',token)['total']==119100,'Segunda sesion no rota credenciales si puerto ocupado')
            page=urllib.request.urlopen(base,timeout=3)
            html=page.read().decode();csp=page.headers['Content-Security-Policy']
            check('ALFA 0.8.2' in html and '$SALT$' not in html and "script-src 'sha256-" in csp,'Panel servido con sal publica y CSP de script por hash')
            reenroll=subprocess.run([sys.executable,'-B',str(Path(lab.__file__)),'enroll',str(folder),'--subject','FoodTruck03'],capture_output=True,timeout=5)
            check(reenroll.returncode==0 and sql(folder/'central.sqlite',"SELECT expires_at FROM credentials WHERE subject='FoodTruck03'")==0,'Reinscripcion explicita exige nueva sesion y no revive token previo')
        finally: proc.terminate();proc.wait(timeout=5)
        check(sql(folder/'central.sqlite','SELECT count(*) FROM events')==87,'Recuperacion final no pierde ni duplica eventos')
        (folder/'reporte_ficticio.json').write_text(json.dumps(final,indent=2),encoding='utf-8')
    finally:
        if server: stop()
        (folder/'resultados.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
    print('PASS TOTAL '+str(len(results)),flush=True)


if __name__=='__main__': main()
