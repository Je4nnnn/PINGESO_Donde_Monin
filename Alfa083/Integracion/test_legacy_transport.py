"""Regresion de ventas v1: ejecutable 0.8 intacto, perfiles nuevos dentro de Alfa081."""
import argparse
import json
from pathlib import Path
import subprocess
import threading
import lab


def main():
    p=argparse.ArgumentParser();p.add_argument('folder',type=lab.inside);p.add_argument('driver',type=Path);args=p.parse_args()
    folder=args.folder;folder.mkdir(parents=True,exist_ok=False);results=[];server=None
    def check(ok,name):
        results.append({'test':name,'result':'PASS' if ok else 'FAIL'})
        if not ok: raise AssertionError(name)
        print('PASS '+name,flush=True)
    try:
        run=subprocess.run([str(args.driver.resolve()),str(folder)],capture_output=True,text=True,timeout=30)
        (folder/'driver_stdout.txt').write_text(run.stdout,encoding='utf-8');(folder/'driver_stderr.txt').write_text(run.stderr,encoding='utf-8')
        check(run.returncode==0,'Ejecutable 0.8 original genera solo perfiles nuevos')
        lab.provision(folder);keys=lab.load_keys(folder);server=lab.Server(folder)
        threading.Thread(target=server.serve_forever,kwargs={'poll_interval':.05},daemon=True).start()
        base='http://127.0.0.1:'+str(server.server_port)
        for label in lab.LABELS:
            check(lab.sync(folder,label,base)==0,'Ventas v1 confirmadas '+label)
            with lab.connect(folder/label/'alfa01.sqlite') as db: check(db.execute("SELECT count(*) FROM sync_outbox WHERE state='ACKNOWLEDGED'").fetchone()[0]==4,'Cuatro ACK durables v1 '+label)
        data=lab.request(base,'/api/report',keys['admin'])
        check(data['total']==111960,'Regresion 0.8 total 111960')
        check(sum(t['sales'] for t in data['trucks'])==12,'Regresion 0.8 doce ventas sin duplicar')
        check(data['estimated_vat']==11400 and data['unclassified']==12000,'Regresion 0.8 IVA y clasificacion')
        check(data['payments']['unspecified']==111960 and data['payments']['cash']==0,'v1 sin medios no se inventa efectivo')
        check(all(not t['inventory'] and not t['shifts'] for t in data['trucks']),'No inventa stock ni cortes de eventos v1')
        for label in lab.LABELS:
            with lab.connect(folder/label/'alfa01.sqlite') as db: db.execute("UPDATE sync_outbox SET state='PENDING'")
            lab.sync(folder,label,base)
        check(lab.request(base,'/api/report',keys['admin'])['total']==111960,'Reenvio v1 no duplica efectos')
    finally:
        if server: server.shutdown();server.server_close()
        (folder/'resultados.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
    print('PASS TOTAL '+str(len(results)))


if __name__=='__main__':main()
