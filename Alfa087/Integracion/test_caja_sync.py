"""Conciliar el resultado del recorrido real de caja, solo laboratorio 0.8.3 existente."""
import json
import sys
import threading
import time
from pathlib import Path
import lab


def main():
    folder=lab.inside(sys.argv[1]);results=[];server=None
    def check(ok,name):
        results.append({'test':name,'result':'PASS' if ok else 'FAIL'})
        if not ok:raise AssertionError(name)
        print('PASS '+name,flush=True)
    try:
        if not (folder/'central.sqlite').exists():lab.provision(folder)
        keys={s:lab.secrets.token_urlsafe(32) for s in lab.LABELS+['admin']}
        lab.SESSION_KEYS[str(folder)]=keys
        with lab.connect(folder/'central.sqlite') as db:
            for subject,token in keys.items():db.execute('UPDATE credentials SET token_hash=?,active=1,expires_at=? WHERE subject=?',(lab.digest(token),time.time()+900,subject))
        expected={}
        for label in lab.LABELS:
            with lab.connect(folder/label/'alfa01.sqlite') as db:
                expected[label]=dict(total=db.execute('SELECT sum(total) FROM sales').fetchone()[0],sales=db.execute('SELECT count(*) FROM sales').fetchone()[0],events=db.execute('SELECT count(*) FROM sync_outbox').fetchone()[0],shifts=db.execute('SELECT count(*) FROM cash_shifts').fetchone()[0])
        server=lab.Server(folder);threading.Thread(target=server.serve_forever,kwargs={'poll_interval':.05},daemon=True).start();base='http://127.0.0.1:'+str(server.server_port)
        for label in lab.LABELS:check(lab.sync(folder,label,base)==0,'Envio completo despues del recorrido UI '+label)
        data=lab.request(base,'/api/report',keys['admin'])
        check(data['total']==sum(x['total'] for x in expected.values())==129099,'Venta UI consolidada con las ventas previas sin duplicar')
        check(sum(t['sales'] for t in data['trucks'])==19,'19 ventas confirmadas despues de interfaz y reinicio')
        check(data['estimated_vat']==14136,'IVA historico tras venta de prueba 9999')
        for t in data['trucks']:
            e=expected[t['label']]
            check(t['total']==e['total'] and t['sales']==e['sales'] and t['received_events']==e['events'],'Conciliacion origen/destino '+t['label'])
            check(len(t['shifts'])==e['shifts'] and all(s['reconciled'] for s in t['shifts']),'Todos los cortes concilian por origen '+t['label'])
            check(t['stream_complete'] and all(i['verified'] for i in t['inventory']),'Stock y secuencias completos '+t['label'])
        for label in lab.LABELS:
            with lab.connect(folder/label/'alfa01.sqlite') as db:db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL")
            lab.sync(folder,label,base)
        with lab.connect(folder/'central.sqlite') as db:count=db.execute('SELECT count(*) FROM events').fetchone()[0]
        check(count==sum(x['events'] for x in expected.values())==93,'Reenvio completo conserva exactamente 93 eventos')
        check(lab.request(base,'/api/report',keys['admin'])['total']==129099,'Reenvio no duplica venta ni turno recuperado')
        (folder/'reporte_despues_ui.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
    finally:
        if server:server.shutdown();server.server_close()
        (folder/'resultados_sync_ui.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
    print('PASS TOTAL '+str(len(results)))


if __name__=='__main__':main()
