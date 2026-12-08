"""ALFA 0.8: laboratorio loopback. Solo biblioteca estandar, sin instalaciones."""
import argparse
import hashlib
import hmac
import json
import getpass
import warnings
import base64
import re
import socket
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
from contextlib import contextmanager
from urllib.parse import urlsplit, parse_qs
from contracts import validate_event, claim, fields, integer
from projection import enrich
from monthly_vat import summarize, csv_summary, chile_today

ROOT = Path(__file__).resolve().parents[2]
LABELS = ['FoodTruck01', 'FoodTruck02', 'FoodTruck03']
SESSION_KEYS = {}


def utc():
    return datetime.now(timezone.utc).isoformat()


def inside(path):
    p = Path(path).resolve()
    p.relative_to(ROOT / 'Alfa083')
    return p


@contextmanager
def connect(path,create=False):
    path=inside(path)
    if not create and not path.is_file():
        raise ValueError('DATABASE_MISSING_NO_RECREATE')
    db = sqlite3.connect(path, timeout=1.5)
    try:
        db.row_factory = sqlite3.Row
        db.execute('PRAGMA foreign_keys=ON')
        db.execute('PRAGMA synchronous=EXTRA')
        with db:
            yield db
    finally:
        db.close()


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
    with connect(central,create=True) as db:
        db.executescript('''
        CREATE TABLE credentials(subject TEXT PRIMARY KEY, token_hash TEXT NOT NULL, role TEXT NOT NULL, active INTEGER NOT NULL, revision INTEGER NOT NULL,expires_at REAL NOT NULL);
        CREATE TABLE metadata(key TEXT PRIMARY KEY,value TEXT NOT NULL);
        CREATE TABLE devices(device_id TEXT PRIMARY KEY,truck_id TEXT UNIQUE NOT NULL,label TEXT UNIQUE NOT NULL,last_success TEXT,pending INTEGER,pending_at TEXT,failed INTEGER,highwater INTEGER,source_sales_total INTEGER,source_sales_count INTEGER);
        CREATE TABLE events(event_id TEXT PRIMARY KEY,device_id TEXT NOT NULL REFERENCES devices(device_id),sequence INTEGER NOT NULL,truck_id TEXT NOT NULL,reference TEXT NOT NULL,type TEXT NOT NULL,schema_version INTEGER NOT NULL,occurred_utc TEXT NOT NULL,payload TEXT NOT NULL,payload_hash TEXT NOT NULL,receipt TEXT NOT NULL UNIQUE,accepted_utc TEXT NOT NULL,UNIQUE(device_id,sequence),UNIQUE(truck_id,type,reference));
        CREATE TABLE entity_claims(truck_id TEXT NOT NULL,entity_key TEXT NOT NULL,event_id TEXT NOT NULL UNIQUE REFERENCES events(event_id),PRIMARY KEY(truck_id,entity_key));
        CREATE TABLE errors(id INTEGER PRIMARY KEY,utc TEXT NOT NULL,subject TEXT NOT NULL,code TEXT NOT NULL);
        CREATE TABLE audit(id INTEGER PRIMARY KEY,utc TEXT NOT NULL,subject TEXT NOT NULL,action TEXT NOT NULL);
        CREATE TRIGGER immutable_event_update BEFORE UPDATE ON events BEGIN SELECT RAISE(ABORT,'IMMUTABLE'); END;
        CREATE TRIGGER immutable_event_delete BEFORE DELETE ON events BEGIN SELECT RAISE(ABORT,'IMMUTABLE'); END;
        ''')
        db.execute('INSERT INTO metadata VALUES(?,?)',('admin_salt',secrets.token_hex(32)))
        db.execute('INSERT INTO metadata VALUES(?,?)',('schema','2'))
        for label in LABELS:
            with connect(folder / label / 'alfa01.sqlite') as local:
                identity = local.execute('SELECT * FROM sync_installation').fetchone()
            db.execute('INSERT INTO devices(device_id,truck_id,label) VALUES(?,?,?)',
                       (identity['device_id'], identity['truck_id'], label))
        for subject, token in keys.items():
            db.execute('INSERT INTO credentials VALUES(?,?,?,1,1,?)',
                       (subject, digest(token), 'ADMIN' if subject == 'admin' else 'DEVICE',time.time()+(900 if subject=='admin' else 86400)))
    SESSION_KEYS[str(folder)] = keys


def report_sales(db):
    # Fecha comercial congelada por WinForms con la misma zona de ALFA07.
    result = dict(as_of_utc=utc(),time_basis='Chile: Pacific SA Standard Time, fecha declarada por origen', realtime=False,
                  warning='Datos de ultima sincronizacion. Pendientes offline desconocidos. IVA estimado, no impuesto a pagar ni documento tributario.',
                  trucks=[],daily={},monthly={},total=0,estimated_vat=0,unclassified=0,taxable=0,exempt=0,non_taxable=0)
    for device in db.execute('SELECT * FROM devices ORDER BY label'):
        item = dict(device)
        item.update(total=0,sales=0,daily={},monthly={})
        for row in db.execute("SELECT * FROM events WHERE device_id=? AND type='SALE_CONFIRMED'",(device['device_id'],)):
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
                if line['treatment'] == 'NO_AFECTA':
                    result['non_taxable']+=gross
                if line['treatment'] == 'SIN_CLASIFICAR':
                    result['unclassified'] += gross
            for rate,gross in groups.items():
                result['estimated_vat'] += int((Decimal(gross)*rate/Decimal(10000+rate)).quantize(Decimal(1),rounding=ROUND_HALF_UP))
        result['total'] += item['total']; result['trucks'].append(item)
    result['errors'] = [dict(r) for r in db.execute('SELECT * FROM errors ORDER BY id DESC LIMIT 100')]
    return result


def report(db):
    return enrich(db,report_sales(db))


PAGE = Path(__file__).with_name('panel.html').read_text(encoding='utf-8')


class Server(ThreadingHTTPServer):
    daemon_threads = True
    allow_reuse_address = False
    def server_bind(self):
        if hasattr(socket,'SO_EXCLUSIVEADDRUSE'):
            self.socket.setsockopt(socket.SOL_SOCKET,socket.SO_EXCLUSIVEADDRUSE,1)
        super().server_bind()
    def __init__(self,folder,port=0):
        self.folder = inside(folder)
        chile_today() # Resolver zona una vez antes de abrir lectores concurrentes.
        with connect(self.folder/'central.sqlite') as db:
            if db.execute("SELECT value FROM metadata WHERE key='schema'").fetchone()[0]!='2':
                raise ValueError('CENTRAL_SCHEMA')
        # Solo loopback; nunca bind global. Hooks de fallo solo memoria/pruebas.
        self.drop_ack = False
        self.slots=threading.BoundedSemaphore(16)
        super().__init__(('127.0.0.1',port),Handler)

    def process_request(self,request,address):
        if not self.slots.acquire(blocking=False):
            request.close();return
        request.settimeout(3)
        try: super().process_request(request,address)
        except BaseException:
            self.slots.release();raise

    def process_request_thread(self,request,address):
        try: super().process_request_thread(request,address)
        finally: self.slots.release()


class Handler(BaseHTTPRequestHandler):
    server_version = 'DondeMoninLab/0.8.3'
    def log_message(self,*args):
        pass

    def answer(self,status,data,html=False):
        body = data.encode() if html else json.dumps(data).encode()
        self.send_response(status)
        self.send_header('Content-Type','text/html; charset=utf-8' if html else 'application/json')
        self.send_header('Content-Length',str(len(body)))
        self.send_header('Cache-Control','no-store')
        self.send_header('X-Content-Type-Options','nosniff')
        scripts=re.findall(r'<script>(.*?)</script>',data,re.S) if html else []
        hashes=' '.join("'sha256-"+base64.b64encode(hashlib.sha256(s.encode()).digest()).decode()+"'" for s in scripts)
        self.send_header('Content-Security-Policy',"default-src 'self'; script-src "+(hashes or "'none'")+"; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'")
        self.end_headers(); self.wfile.write(body)

    def auth(self,db,role):
        header = self.headers.get('Authorization','')
        if not header.startswith('Bearer ') or len(header) > 200:
            return None
        candidate = digest(header[7:])
        for r in db.execute('SELECT * FROM credentials WHERE active=1 AND role=? AND expires_at>?',(role,time.time())):
            if hmac.compare_digest(candidate,r['token_hash']):
                return r['subject']
        return None

    def safe_host(self):
        return self.headers.get('Host') == '127.0.0.1:'+str(self.server.server_port)

    def do_GET(self):
        try:
            self.read_get()
        except ValueError:
            self.answer(400,{'code':'INVALID_QUERY'})
        except (sqlite3.Error,OSError):
            self.answer(503,{'code':'STORAGE_RETRY'})

    def read_get(self):
        if not self.safe_host():
            self.answer(403,{'code':'HOST'}); return
        if self.path == '/':
            with connect(self.server.folder/'central.sqlite') as db:
                salt=db.execute("SELECT value FROM metadata WHERE key='admin_salt'").fetchone()[0]
            self.answer(200,PAGE.replace('$SALT$',salt),True); return
        route=urlsplit(self.path)
        if route.path not in ('/api/report','/api/monthly.csv'):
            self.answer(404,{'code':'NOT_FOUND'}); return
        with connect(self.server.folder / 'central.sqlite') as db:
            subject = self.auth(db,'ADMIN')
            if not subject:
                self.answer(401,{'code':'AUTH'}); return
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),subject,'REPORT'))
            db.commit()
            db.execute('BEGIN')
            data = report(db)
            params=parse_qs(route.query,keep_blank_values=True)
            if any(k not in ('from','to','truck') or len(v)!=1 for k,v in params.items()):raise ValueError('QUERY')
            data['vat_summary']=summarize(db,data,params.get('from',[None])[0],params.get('to',[None])[0],params.get('truck',[None])[0] or None)
        if route.path=='/api/monthly.csv':
            body=csv_summary(data['vat_summary']).encode('utf-8');self.send_response(200);self.send_header('Content-Type','text/csv; charset=utf-8');self.send_header('Content-Disposition','attachment; filename="resumen-iva.csv"');self.send_header('Content-Length',str(len(body)));self.send_header('Cache-Control','no-store');self.end_headers();self.wfile.write(body)
        else:self.answer(200,data)

    def do_POST(self):
        if not self.safe_host() or self.path not in ('/api/event','/api/status'):
            self.answer(403,{'code':'ROUTE'}); return
        try:
            self.connection.settimeout(3)
            size = int(self.headers.get('Content-Length','0'))
            if not 0 < size <= 131072 or self.headers.get('Transfer-Encoding'):
                raise ValueError('SIZE')
            raw=self.rfile.read(size)
            if len(raw)!=size: raise ValueError('TRUNCATED')
            body = json.loads(raw)
            with connect(self.server.folder / 'central.sqlite') as db:
                db.execute('BEGIN IMMEDIATE')
                subject = self.auth(db,'DEVICE')
                if not subject:
                    self.answer(401,{'code':'AUTH'}); return
                device = db.execute('SELECT * FROM devices WHERE label=?',(subject,)).fetchone()
                if self.path == '/api/status':
                    if type(body) is not dict: raise ValueError('STATUS')
                    if set(body)=={'pending'}:
                        integer(body['pending'],0,10**9)
                        db.execute('UPDATE devices SET pending=?,pending_at=?,last_success=? WHERE label=?',(body['pending'],utc(),utc(),subject))
                    else:
                        fields(body,'pending failed highwater sales_total sales_count')
                        for key in body: integer(body[key],0,2**63-1)
                        if body['failed']>body['pending'] or body['pending']>body['highwater'] or body['highwater']<(device['highwater'] or 0): raise ValueError('STATUS_ROLLBACK')
                        db.execute('UPDATE devices SET pending=?,failed=?,highwater=?,source_sales_total=?,source_sales_count=?,pending_at=?,last_success=? WHERE label=?',(body['pending'],body['failed'],body['highwater'],body['sales_total'],body['sales_count'],utc(),utc(),subject))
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
                        db.execute('INSERT INTO entity_claims VALUES(?,?,?)',(body['truck_id'],claim(body),body['event_id']))
                        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),subject,'ACCEPT'))
                    db.execute('UPDATE devices SET last_success=? WHERE label=?',(utc(),subject))
                    reply = {'event_id':body['event_id'],'payload_hash':body['payload_hash'],'receipt':receipt}
            if self.path == '/api/event' and self.server.drop_ack:
                self.server.drop_ack = False
                self.close_connection = True
                self.connection.close(); return
            self.answer(200,reply)
        except (ValueError,KeyError,TypeError,AttributeError,OverflowError,sqlite3.IntegrityError):
            with connect(self.server.folder / 'central.sqlite') as db:
                db.execute('INSERT INTO errors(utc,subject,code) VALUES(?,?,?)',(utc(),locals().get('subject') or 'UNKNOWN','REJECTED_CONFLICT_OR_SCHEMA'))
            self.answer(409,{'code':'REVIEW_REQUIRED'})
        except (OSError,sqlite3.OperationalError):
            self.answer(503,{'code':'STORAGE_RETRY'})


FIELDS = ('event_id','device_id','sequence','truck_id','reference','type','schema_version','occurred_utc','payload','payload_hash')


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs):
        return None


def request(base,path,token,data=None):
    parsed=urlsplit(base)
    if parsed.scheme!='http' or parsed.hostname!='127.0.0.1' or parsed.username or parsed.password or parsed.path or parsed.query or parsed.fragment or not parsed.port:
        raise ValueError('LOOPBACK_ONLY')
    req = Request(base+path,data=None if data is None else json.dumps(data).encode(),
                  headers={'Authorization':'Bearer '+token,'Content-Type':'application/json'})
    with build_opener(ProxyHandler({}),NoRedirect()).open(req,timeout=3) as r:
        limit=4*1024*1024 if path=='/api/report' else 8192
        body=r.read(limit+1)
        if len(body)>limit: raise ValueError('RESPONSE_SIZE')
        return json.loads(body)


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
            if str(uuid.UUID(reply['receipt']))!=reply['receipt'] or uuid.UUID(reply['receipt']).int==0: raise ValueError('ACK_RECEIPT')
            with connect(path) as db:
                db.execute("UPDATE sync_outbox SET state='ACKNOWLEDGED',acknowledged_utc=?,central_receipt=?,last_error_code=NULL WHERE event_id=?",(utc(),reply['receipt'],row['event_id']))
        except (OSError,ValueError,KeyError) as error:
            review = isinstance(error,HTTPError) and error.code in (400,401,403,409)
            state = 'AUTH_REQUIRED' if isinstance(error,HTTPError) and error.code in (401,403) else 'FAILED_REVIEW' if review else 'PENDING'
            code = 'REVIEW_REQUIRED' if review else 'TRANSPORT_OR_ACK'
            delay = min(300,2**min(row['attempts']+1,9))+secrets.randbelow(1000)/1000
            with connect(path) as db:
                db.execute("UPDATE sync_outbox SET state=?,attempts=attempts+1,next_attempt_utc=?,last_error_code=? WHERE event_id=? AND state='PENDING'",(state,str(time.time()+delay),code,row['event_id']))
            break
    with connect(path) as db:
        db.execute('BEGIN')
        pending = db.execute("SELECT count(*) FROM sync_outbox WHERE state!='ACKNOWLEDGED'").fetchone()[0]
        failed=db.execute("SELECT count(*) FROM sync_outbox WHERE state IN ('FAILED_REVIEW','AUTH_REQUIRED')").fetchone()[0]
        highwater=db.execute('SELECT coalesce(max(sequence),0) FROM sync_outbox').fetchone()[0]
        sales_total,sales_count=db.execute('SELECT coalesce(sum(total),0),count(*) FROM sales').fetchone()
    try:
        request(base,'/api/status',token,{'pending':pending,'failed':failed,'highwater':highwater,'sales_total':sales_total,'sales_count':sales_count})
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
            db.execute('UPDATE credentials SET token_hash=?,active=1,revision=revision+1,expires_at=? WHERE subject=?',(digest(keys[subject]),time.time()+(900 if subject=='admin' else 86400),subject))
        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),subject,'REVOKE' if revoke else 'ROTATE'))


def main():
    p=argparse.ArgumentParser()
    p.add_argument('command',choices=['session','serve','revoke','enroll'])
    p.add_argument('folder',type=inside)
    p.add_argument('--port',type=int,default=18080)
    p.add_argument('--subject',default='admin',choices=LABELS+['admin'])
    args=p.parse_args()
    if args.command == 'serve':
        print('Laboratorio en http://127.0.0.1:'+str(args.port),flush=True)
        Server(args.folder,args.port).serve_forever(poll_interval=0.2)
    elif args.command == 'session':
        # Nueva sesion: secretos de dispositivos efimeros, solo hashes en SQLite.
        # Reservar puerto ANTES de rotar: una segunda consola no invalida al servidor activo.
        server=Server(args.folder,args.port)
        with warnings.catch_warnings():
            warnings.simplefilter('error',getpass.GetPassWarning)
            password=getpass.getpass('Clave ADMIN de laboratorio (minimo 20 caracteres, no se guarda): ')
            if len(password)<20 or len(password)>128 or password!=getpass.getpass('Repetir clave: '):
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
                db.execute('UPDATE credentials SET token_hash=?,revision=revision+1,expires_at=? WHERE subject=?',(digest(token),time.time()+(900 if subject=='admin' else 86400),subject))
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),'SESSION','ROTATE_ALL'))
            active=[r[0] for r in db.execute("SELECT subject FROM credentials WHERE active=1 AND role='DEVICE'")]
        for label in active:
            with connect(args.folder/label/'alfa01.sqlite') as db:
                db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL,last_error_code=NULL WHERE state='AUTH_REQUIRED'")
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
            if args.command=='enroll':
                db.execute('UPDATE credentials SET active=1,token_hash=?,expires_at=0,revision=revision+1 WHERE subject=?',(digest(secrets.token_urlsafe(32)),args.subject))
            else:
                db.execute('UPDATE credentials SET active=0,revision=revision+1 WHERE subject=?',(args.subject,))
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',(utc(),args.subject,'ENROLL' if args.command=='enroll' else 'REVOKE'))


if __name__ == '__main__':
    main()
