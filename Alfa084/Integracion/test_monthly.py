import argparse
import json
import subprocess
import threading
import urllib.error
import urllib.request
from pathlib import Path
import lab
from monthly_vat import chile_today


def main():
    p=argparse.ArgumentParser();p.add_argument('folder',type=lab.inside);p.add_argument('driver',type=Path);args=p.parse_args();folder=args.folder;folder.mkdir(parents=True,exist_ok=False);results=[];server=None
    def check(ok,name):
        results.append({'test':name,'result':'PASS' if ok else 'FAIL'})
        if not ok:raise AssertionError(name)
        print('PASS '+name,flush=True)
    try:
        run=subprocess.run([str(args.driver.resolve()),str(folder)],capture_output=True,text=True,timeout=30)
        check(run.returncode==0,'Fixture C# independiente cuatro tratamientos sin datos reales')
        lab.provision(folder);keys=lab.load_keys(folder);server=lab.Server(folder);threading.Thread(target=server.serve_forever,kwargs={'poll_interval':.05},daemon=True).start();base='http://127.0.0.1:'+str(server.server_port)
        def report(query=''):
            return lab.request(base,'/api/report'+query,keys['admin'])['vat_summary']
        empty=report();check(empty['total']==0 and not empty['sync_complete'],'Central vacio no simula consolidado completo')
        lab.sync(folder,'FoodTruck01',base);lab.sync(folder,'FoodTruck02',base)
        partial=report();check(partial['total']==26900 and not partial['sync_complete'],'FoodTruck03 desconectado: consolidado incompleto')
        single=report('?truck=FoodTruck01');check(single['unknown']==15000 and single['known_vat']==0 and single['hypothetical_unknown_19']==2395,'15000 sin clasificar y 2395 hipoteticos separados en API')
        check(single['purchase_credit'] is None and single['approximate_due'] is None and single['reserve'] is None,'No inventa credito ni pago cero ni reserva completa')
        check(sum(single['daily'].values())==15000 and sum(single['monthly'].values())==15000 and single['by_truck']=={'FoodTruck01':15000} and sum(single['payments'].values())==15000,'Desgloses por dia mes local y medios concilian sin inventar medio')
        lab.sync(folder,'FoodTruck03',base);mixed=report()
        check(mixed['total']==30470 and mixed['taxable']==11900 and mixed['exempt']==1190 and mixed['non_taxable']==2380 and mixed['unknown']==15000,'Consolidado mixto separa cuatro clasificaciones')
        check(mixed['known_vat']==1900 and mixed['hypothetical_unknown_19']==2395,'Hipotesis no se suma al IVA conocido')
        third=report('?truck=FoodTruck03');check(third['known_vat']==0 and third['unknown']==0 and third['sync_complete'],'Exenta/no afecta identificadas sin convertir desconocidas')
        today=chile_today().isoformat();check(report('?from='+today+'&to='+today)['total']==30470,'Hoy usa fecha comercial Chile')
        check(report('?from=2000-01-01&to=2000-01-31')['total']==0,'Periodo vacio separable')
        try:report('?from=2026-12-31&to=2026-01-01')
        except urllib.error.HTTPError as e:check(e.code in (400,503),'Rango invertido rechazado sin total parcial')
        else:check(False,'Rango invalido')
        req=urllib.request.Request(base+'/api/monthly.csv?truck=FoodTruck01',headers={'Authorization':'Bearer '+keys['admin']})
        with urllib.request.urlopen(req,timeout=3) as response:csv=response.read().decode('utf-8-sig')
        check('2395' in csv and 'NO DETERMINADO' in csv and 'generated_utc' in csv and 'scope' in csv,'CSV autenticado con alcance fecha y advertencias')
        try:lab.request(base,'/api/monthly.csv',keys['FoodTruck01'])
        except urllib.error.HTTPError as e:check(e.code==401,'CSV administrativo denegado a DEVICE')
        with lab.connect(folder/'central.sqlite') as db:db.execute("UPDATE devices SET pending_at='2001-01-01T00:00:00+00:00' WHERE label='FoodTruck03'")
        check(not report()['sync_complete'],'Ultimo estado antiguo no cuenta como completo aunque pendientes cero')
        lab.sync(folder,'FoodTruck03',base);check(report()['sync_complete'],'Actualizar tras sincronizacion reconoce estado coherente')
        for label in lab.LABELS:
            with lab.connect(folder/label/'alfa01.sqlite') as db:db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL")
            lab.sync(folder,label,base)
        check(report()['total']==30470,'Duplicados y reenvios no inflan resumen mensual')
        stop_port=server.server_port;server.shutdown();server.server_close();server=lab.Server(folder,stop_port);threading.Thread(target=server.serve_forever,kwargs={'poll_interval':.05},daemon=True).start()
        check(report()['total']==30470 and report()['hypothetical_unknown_19']==2395,'Reinicio central conserva resultado mensual')
        (folder/'resumen_mensual_ficticio.json').write_text(json.dumps(report(),indent=2),encoding='utf-8')
    finally:
        if server:server.shutdown();server.server_close()
        (folder/'resultados.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
    print('PASS TOTAL '+str(len(results)))


if __name__=='__main__':main()
