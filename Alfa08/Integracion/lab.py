"""ALFA 0.8: laboratorio loopback. Solo biblioteca estandar, sin instalaciones."""
import argparse
import hashlib
import hmac
import json
import getpass
from pathlib import Path
import secrets
import sqlite3
import threading
import time
import uuid
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.request import Request, build_opener, HTTPRedirectHandler, ProxyHandler
from urllib.error import HTTPError, URLError
from decimal import Decimal, ROUND_HALF_UP

ROOT = Path(__file__).resolve().parents[2]
LABELS = ['FoodTruck01', 'FoodTruck02', 'FoodTruck03']
SESSION_KEYS = {}


def utc():
    return datetime.now(timezone.utc).isoformat()


def inside(path):
    p = Path(path).resolve()
    p.relative_to(ROOT / 'Alfa08')
    return p


def connect(path):
    db = sqlite3.connect(path, timeout=0.25)
    db.row_factory = sqlite3.Row
    db.execute('PRAGMA foreign_keys=ON')
    db.execute('PRAGMA synchronous=EXTRA')
    return db


def digest(value):
    return hashlib.sha256(value.encode()).hexdigest()


def load_keys(folder):
    if str(folder) not in SESSION_KEYS:
        raise ValueError('NO_MEMORY_CREDENTIALS_START_SESSION')
    return SESSION_KEYS[str(folder)]


def provision(folder):
    folder = inside(folder)
    central = folder / 'central.sqlite'
    if central.exists() or (folder / 'privado.dpapi').exists():
        raise ValueError('NO_OVERWRITE')
    keys = {label: secrets.token_urlsafe(32) for label in LABELS}
    keys['admin'] = secrets.token_urlsafe(32)
    with connect(central) as db:
        db.executescript('''
        CREATE TABLE credentials(subject TEXT PRIMARY KEY, token_hash TEXT NOT NULL, role TEXT NOT NULL, active INTEGER NOT NULL, revision INTEGER NOT NULL);
        CREATE TABLE metadata(key TEXT PRIMARY KEY,value TEXT NOT NULL);
        CREATE TABLE devices(device_id TEXT PRIMARY KEY,truck_id TEXT UNIQUE NOT NULL,label TEXT UNIQUE NOT NULL,last_success TEXT,pending INTEGER,pending_at TEXT);
        CREATE TABLE events(event_id TEXT PRIMARY KEY,device_id TEXT NOT NULL REFERENCES devices(device_id),sequence INTEGER NOT NULL,truck_id TEXT NOT NULL,reference TEXT NOT NULL,type TEXT NOT NULL,schema_version INTEGER NOT NULL,occurred_utc TEXT NOT NULL,payload TEXT NOT NULL,payload_hash TEXT NOT NULL,receipt TEXT NOT NULL UNIQUE,accepted_utc TEXT NOT NULL,UNIQUE(device_id,sequence),UNIQUE(truck_id,reference));
        CREATE TABLE errors(id INTEGER PRIMARY KEY,utc TEXT NOT NULL,subject TEXT NOT NULL,code TEXT NOT NULL);
        CREATE TABLE audit(id INTEGER PRIMARY KEY,utc TEXT NOT NULL,subject TEXT NOT NULL,action TEXT NOT NULL);
        CREATE TRIGGER immutable_event_update BEFORE UPDATE ON events BEGIN SELECT RAISE(ABORT,'IMMUTABLE'); END;
        CREATE TRIGGER immutable_event_delete BEFORE DELETE ON events BEGIN SELECT RAISE(ABORT,'IMMUTABLE'); END;
        ''')
        db.execute('INSERT INTO metadata VALUES(?,?)',('admin_salt',secrets.token_hex(32)))
        for label in LABELS:
            with connect(folder / label / 'alfa01.sqlite') as local:
                identity = local.execute('SELECT * FROM sync_installation').fetchone()
            db.execute('INSERT INTO devices(device_id,truck_id,label) VALUES(?,?,?)',
                       (identity['device_id'], identity['truck_id'], label))
        for subject, token in keys.items():
            db.execute('INSERT INTO credentials VALUES(?,?,?,1,1)',
                       (subject, digest(token), 'ADMIN' if subject == 'admin' else 'DEVICE'))
    SESSION_KEYS[str(folder)] = keys


def validate_event(e, device):
    required = {'event_id','device_id','sequence','truck_id','reference','type','schema_version','occurred_utc','payload','payload_hash'}
    if set(e) != required or e['device_id'] != device['device_id'] or e['truck_id'] != device['truck_id']:
        raise ValueError('ORIGIN')
    for key in ('event_id','device_id','truck_id','reference'):
        if str(uuid.UUID(e[key])) != e[key]:
            raise ValueError('UUID')
    if type(e['sequence']) is not int or e['sequence'] < 1 or e['schema_version'] != 1 or e['type'] != 'SALE_CONFIRMED':
        raise ValueError('SCHEMA')
    dt = datetime.fromisoformat(e['occurred_utc'].replace('Z', '+00:00'))
    if dt.utcoffset() is None or dt.utcoffset().total_seconds() != 0:
        raise ValueError('UTC')
    if not isinstance(e['payload'], str) or len(e['payload']) > 65536 or digest(e['payload']) != e['payload_hash']:
        raise ValueError('HASH')
    p = json.loads(e['payload'])
    if set(p) != {'total','lines','business_date','zone'} or not isinstance(p['lines'],list) or not 1 <= len(p['lines']) <= 100:
        raise ValueError('PAYLOAD')
    business_date=datetime.strptime(p['business_date'],'%Y-%m-%d').date()
    if p['zone']!='Pacific SA Standard Time' or abs((business_date-dt.date()).days)>1:
        raise ValueError('BUSINESS_DATE')
    total = 0
    for line in p['lines']:
        if set(line) != {'code','price','quantity','treatment','rate_bp'}:
            raise ValueError('FIELDS')
        if not isinstance(line['code'],str) or not 1 <= len(line['code']) <= 40:
            raise ValueError('CODE')
        if type(line['price']) is not int or not 1 <= line['price'] <= 1000000000 or type(line['quantity']) is not int or not 1 <= line['quantity'] <= 999:
            raise ValueError('RANGE')
        if line['treatment'] not in ('AFECTA','EXENTA','SIN_CLASIFICAR') or type(line['rate_bp']) is not int or not 0 <= line['rate_bp'] <= 10000 or (line['treatment'] != 'AFECTA' and line['rate_bp'] != 0):
            raise ValueError('TAX')
        total += line['price'] * line['quantity']
    if type(p['total']) is not int or p['total'] != total or total > 1000000000000:
        raise ValueError('TOTAL')


def report(db):
    # Fecha comercial congelada por WinForms con la misma zona de ALFA07.
    result = dict(as_of_utc=utc(),time_basis='Chile: Pacific SA Standard Time, fecha declarada por origen', realtime=False,
                  warning='Datos de ultima sincronizacion. Pendientes offline desconocidos. IVA estimado, no impuesto a pagar ni documento tributario.',
                  trucks=[],daily={},monthly={},total=0,estimated_vat=0,unclassified=0,taxable=0,exempt=0)
    for device in db.execute('SELECT * FROM devices ORDER BY label'):
        item = dict(device)
        item.update(total=0,sales=0,daily={},monthly={})
        for row in db.execute('SELECT * FROM events WHERE device_id=?',(device['device_id'],)):
            p = json.loads(row['payload'])
            item['total'] += p['total']; item['sales'] += 1
            day = p['business_date']; month = day[:7]
            result['daily'][day] = result['daily'].get(day,0)+p['total']
            result['monthly'][month] = result['monthly'].get(month,0)+p['total']
            item['daily'][day]=item['daily'].get(day,0)+p['total']
            item['monthly'][month]=item['monthly'].get(month,0)+p['total']
            groups={}
            for line in p['lines']:
                gross = line['price']*line['quantity']
                if line['treatment'] == 'AFECTA':
                    groups[line['rate_bp']]=groups.get(line['rate_bp'],0)+gross
                    result['taxable']+=gross
                if line['treatment'] == 'EXENTA':
                    result['exempt']+=gross
                if line['treatment'] == 'SIN_CLASIFICAR':
                    result['unclassified'] += gross
            for rate,gross in groups.items():
                result['estimated_vat'] += int((Decimal(gross)*rate/Decimal(10000+rate)).quantize(Decimal(1),rounding=ROUND_HALF_UP))
        result['total'] += item['total']; result['trucks'].append(item)
    result['errors'] = [dict(r) for r in db.execute('SELECT * FROM errors ORDER BY id DESC LIMIT 100')]
    return result


PAGE = '''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>DONDE MONIN ALFA 0.8</title><style>body{font:16px system-ui;max-width:1100px;margin:32px auto;padding:16px;background:#f5f5f0;color:#172822}table{border-collapse:collapse;width:100%;background:white}td,th{padding:12px;border:1px solid #bbb;text-align:left}input,button{padding:12px}pre{white-space:pre-wrap} .warn{background:#ffe7b4;padding:16px}</style><h1>DONDE MONIN · Administración ALFA 0.8</h1><p class="warn">Laboratorio ficticio. Última sincronización, no tiempo real. Sin validez tributaria.</p><form id="login"><label>Credencial administrativa temporal <input id="key" type="password" autocomplete="off" required></label><button>Consultar</button></form><button id="refresh" hidden>Actualizar consulta</button><button id="logout" hidden>Cerrar sesión</button><div id="view"></div><script>
let token='';const view=document.getElementById('view');
function text(tag,value,parent=view){let el=document.createElement(tag);el.textContent=value;parent.append(el);return el;}
async function query(){try{let r=await fetch('/api/report',{headers:{Authorization:'Bearer '+token},cache:'no-store'});if(!r.ok)throw Error('Acceso rechazado');let d=await r.json();view.replaceChildren();text('p',d.warning+' Corte de consulta: '+d.as_of_utc+' · Agrupación '+d.time_basis);text('h2','Total consolidado CLP '+d.total+' · IVA estimado '+d.estimated_vat+' · Sin clasificar '+d.unclassified);let t=text('table','');let head=text('tr','',t);['Local','Ventas','Total CLP','Última conexión exitosa','Pendientes conocidos','Fecha del estado'].forEach(x=>text('th',x,head));d.trucks.forEach(x=>{let tr=text('tr','',t);[x.label,x.sales,x.total,x.last_success||'Nunca',x.pending??'Desconocidos',x.pending_at||'Sin informe'].forEach(y=>text('td',y,tr));});text('h2','Reporte diario y mensual (Chile, por origen)');text('pre',JSON.stringify({diario:d.daily,mensual:d.monthly,por_local:d.trucks.map(x=>({local:x.label,diario:x.daily,mensual:x.monthly})),clasificacion:{afecta:d.taxable,exenta:d.exempt,sin_clasificar:d.unclassified}},null,2));text('h2','Historial técnico de errores (últimos 100)');text('pre',JSON.stringify(d.errors,null,2));}catch(e){view.textContent='No se pudo consultar: acceso o servicio no disponible';}}
document.getElementById('login').onsubmit=async e=>{e.preventDefault();let input=document.getElementById('key');let material=await crypto.subtle.importKey('raw',new TextEncoder().encode(input.value),'PBKDF2',false,['deriveBits']);input.value='';let salt=Uint8Array.from('$SALT$'.match(/../g),x=>parseInt(x,16));let bits=await crypto.subtle.deriveBits({name:'PBKDF2',salt,iterations:200000,hash:'SHA-256'},material,256);token=Array.from(new Uint8Array(bits),x=>x.toString(16).padStart(2,'0')).join('');document.getElementById('refresh').hidden=false;document.getElementById('logout').hidden=false;query();};document.getElementById('refresh').onclick=query;document.getElementById('logout').onclick=()=>{token='';view.replaceChildren();};
</script></html>'''


class Server(ThreadingHTTPServer):
    daemon_threads = True
    def __init__(self,folder,port=0):
        self.folder = inside(folder)
        # Solo loopback; nunca bind global. Hooks de fallo solo memoria/pruebas.
        self.drop_ack = False
        super().__init__(('127.0.0.1',port),Handler)


class Handler(BaseHTTPRequestHandler):
    server_version = 'DondeMoninLab/0.8'
    def log_message(self,*args):
        pass

    def answer(self,status,data,html=False):
        body = data.encode() if html else json.dumps(data).encode()
        self.send_response(status)
        self.send_header('Content-Type','text/html; charset=utf-8' if html else 'application/json')
        self.send_header('Content-Length',str(len(body)))
        self.send_header('Cache-Control','no-store')
        self.send_header('X-Content-Type-Options','nosniff')
        self.send_header('Content-Security-Policy',"default-src 'self'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'")
        self.end_headers(); self.wfile.write(body)

    def auth(self,db,role):
        header = self.headers.get('Authorization','')
        if not header.startswith('Bearer ') or len(header) > 200:
            return None
        candidate = digest(header[7:])
        for r in db.execute('SELECT * FROM credentials WHERE active=1 AND role=?',(role,)):
            if hmac.compare_digest(candidate,r['token_hash']):
                return r['subject']
        return None

    def safe_host(self):
        return self.headers.get('Host') == '127.0.0.1:'+str(self.server.server_port)

    def do_GET(self):
        if not self.safe_host():
            self.answer(403,{'code':'HOST'}); return
        if self.path == '/':
            with connect(self.server.folder/'central.sqlite') as db:
                salt=db.execute("SELECT value FROM metadata WHERE key='admin_salt'").fetchone()[0]
            self.answer(200,PAGE.replace('$SALT$',salt),True); return
        if self.path != '/api/report':
            self.answer(404,{'code':'NOT_FOUND'}); return
        with connect(self.server.folder / 'central.sqlite') as db:
            subject = self.auth(db,'ADMIN')
            if not subject:
                self.answer(401,{'code':'AUTH'}); return
            db.execute('BEGIN')
            data = report(db)
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),subject,'REPORT'))
        self.answer(200,data)

    def do_POST(self):
        if not self.safe_host() or self.path not in ('/api/event','/api/status'):
            self.answer(403,{'code':'ROUTE'}); return
        try:
            self.connection.settimeout(3)
            size = int(self.headers.get('Content-Length','0'))
            if not 0 < size <= 131072 or self.headers.get('Transfer-Encoding'):
                raise ValueError('SIZE')
            with connect(self.server.folder / 'central.sqlite') as db:
                subject = self.auth(db,'DEVICE')
                if not subject:
                    self.answer(401,{'code':'AUTH'}); return
                body = json.loads(self.rfile.read(size))
                db.execute('BEGIN IMMEDIATE')
                device = db.execute('SELECT * FROM devices WHERE label=?',(subject,)).fetchone()
                if self.path == '/api/status':
                    if set(body) != {'pending'} or type(body['pending']) is not int or not 0 <= body['pending'] <= 1000000000:
                        raise ValueError('STATUS')
                    db.execute('UPDATE devices SET pending=?,pending_at=?,last_success=? WHERE label=?',(body['pending'],utc(),utc(),subject))
                    reply = {'ok':True}
                else:
                    validate_event(body,device)
                    old = db.execute('SELECT * FROM events WHERE event_id=?',(body['event_id'],)).fetchone()
                    if old:
                        if any(old[k] != body[k] for k in body):
                            raise ValueError('CONFLICT')
                        receipt = old['receipt']
                    else:
                        receipt = str(uuid.uuid4())
                        names = list(body)
                        db.execute('INSERT INTO events('+','.join(names)+',receipt,accepted_utc) VALUES('+','.join('?' for _ in range(len(names)+2))+')',[body[k] for k in names]+[receipt,utc()])
                        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),subject,'ACCEPT'))
                    db.execute('UPDATE devices SET last_success=? WHERE label=?',(utc(),subject))
                    reply = {'event_id':body['event_id'],'payload_hash':body['payload_hash'],'receipt':receipt}
            if self.path == '/api/event' and self.server.drop_ack:
                self.server.drop_ack = False
                self.close_connection = True
                self.connection.close(); return
            self.answer(200,reply)
        except (ValueError,KeyError,TypeError,sqlite3.IntegrityError):
            with connect(self.server.folder / 'central.sqlite') as db:
                db.execute('INSERT INTO errors(utc,subject,code) VALUES(?,?,?)',(utc(),locals().get('subject') or 'UNKNOWN','REJECTED_CONFLICT_OR_SCHEMA'))
            self.answer(409,{'code':'REVIEW_REQUIRED'})
        except (OSError,sqlite3.OperationalError):
            self.close_connection=True


FIELDS = ('event_id','device_id','sequence','truck_id','reference','type','schema_version','occurred_utc','payload','payload_hash')


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs):
        return None


def request(base,path,token,data=None):
    if not base.startswith('http://127.0.0.1:') or '/' in base[len('http://127.0.0.1:'):]:
        raise ValueError('LOOPBACK_ONLY')
    req = Request(base+path,data=None if data is None else json.dumps(data).encode(),
                  headers={'Authorization':'Bearer '+token,'Content-Type':'application/json'})
    with build_opener(ProxyHandler({}),NoRedirect()).open(req,timeout=3) as r:
        return json.load(r)


def sync(folder,label,base,limit=50):
    if label not in LABELS:
        raise ValueError('LABEL')
    token = load_keys(folder)[label]
    path = folder / label / 'alfa01.sqlite'
    with connect(path) as db:
        rows = db.execute("SELECT * FROM sync_outbox WHERE state='PENDING' AND (next_attempt_utc IS NULL OR CAST(next_attempt_utc AS REAL)<=?) ORDER BY sequence LIMIT ?",(time.time(),limit)).fetchall()
    for row in rows:
        event = {k:row[k] for k in FIELDS}
        try:
            reply = request(base,'/api/event',token,event)
            if reply['event_id'] != row['event_id'] or reply['payload_hash'] != row['payload_hash']:
                raise ValueError('ACK')
            uuid.UUID(reply['receipt'])
            with connect(path) as db:
                db.execute("UPDATE sync_outbox SET state='ACKNOWLEDGED',acknowledged_utc=?,central_receipt=?,last_error_code=NULL WHERE event_id=?",(utc(),reply['receipt'],row['event_id']))
        except (OSError,ValueError,KeyError) as error:
            review = isinstance(error,HTTPError) and error.code in (400,401,403,409)
            state = 'FAILED_REVIEW' if review else 'PENDING'
            code = 'REVIEW_REQUIRED' if review else 'TRANSPORT_OR_ACK'
            delay = min(300,2**min(row['attempts']+1,8))+secrets.randbelow(1000)/1000
            with connect(path) as db:
                db.execute('UPDATE sync_outbox SET state=?,attempts=attempts+1,next_attempt_utc=?,last_error_code=? WHERE event_id=?',(state,str(time.time()+delay),code,row['event_id']))
            break
    with connect(path) as db:
        pending = db.execute("SELECT count(*) FROM sync_outbox WHERE state!='ACKNOWLEDGED'").fetchone()[0]
    try:
        request(base,'/api/status',token,{'pending':pending})
    except OSError:
        pass
    return pending


def credential(folder,subject,revoke=False):
    if subject not in LABELS+['admin']:
        raise ValueError('SUBJECT')
    keys = load_keys(folder)
    with connect(folder / 'central.sqlite') as db:
        if revoke:
            db.execute('UPDATE credentials SET active=0,revision=revision+1 WHERE subject=?',(subject,))
        else:
            keys[subject] = secrets.token_urlsafe(32)
            db.execute('UPDATE credentials SET token_hash=?,active=1,revision=revision+1 WHERE subject=?',(digest(keys[subject]),subject))
        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),subject,'REVOKE' if revoke else 'ROTATE'))


def main():
    p=argparse.ArgumentParser()
    p.add_argument('command',choices=['session','serve','revoke'])
    p.add_argument('folder',type=inside)
    p.add_argument('--port',type=int,default=18080)
    p.add_argument('--subject',default='admin',choices=LABELS+['admin'])
    args=p.parse_args()
    if args.command == 'serve':
        print('Laboratorio en http://127.0.0.1:'+str(args.port),flush=True)
        Server(args.folder,args.port).serve_forever(poll_interval=0.2)
    elif args.command == 'session':
        # Nueva sesion: secretos de dispositivos efimeros, solo hashes en SQLite.
        password=getpass.getpass('Clave ADMIN de laboratorio (minimo 20 caracteres, no se guarda): ')
        if len(password)<20 or password!=getpass.getpass('Repetir clave: '):
            raise ValueError('PASSWORD_POLICY')
        keys={label:secrets.token_urlsafe(32) for label in LABELS}
        # Derivacion costosa para clave humana; el token usado por navegador se deriva alli tambien.
        with connect(args.folder/'central.sqlite') as db:
            salt=bytes.fromhex(db.execute("SELECT value FROM metadata WHERE key='admin_salt'").fetchone()[0])
        keys['admin']=hashlib.pbkdf2_hmac('sha256',password.encode(),salt,200000).hex()
        password=None
        SESSION_KEYS[str(args.folder)]=keys
        with connect(args.folder/'central.sqlite') as db:
            for subject,token in keys.items():
                db.execute('UPDATE credentials SET token_hash=?,active=1,revision=revision+1 WHERE subject=?',(digest(token),subject))
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),'SESSION','ROTATE_ALL'))
        server=Server(args.folder,args.port)
        def worker():
            while True:
                for label in LABELS:
                    try:
                        sync(args.folder,label,'http://127.0.0.1:'+str(args.port))
                    except (sqlite3.Error,OSError,ValueError):
                        # Sin mensajes de excepcion, SQL, payload ni credenciales.
                        print(utc()+' WORKER_STORAGE_OR_SESSION '+label,flush=True)
                time.sleep(2)
        threading.Thread(target=worker,daemon=True).start()
        print('Laboratorio en http://127.0.0.1:'+str(args.port)+' · Ctrl+C termina servicio y worker',flush=True)
        server.serve_forever(poll_interval=0.2)
    else:
        with connect(args.folder/'central.sqlite') as db:
            db.execute('UPDATE credentials SET active=0,revision=revision+1 WHERE subject=?',(args.subject,))
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),args.subject,'REVOKE'))


if __name__ == '__main__':
    main()
