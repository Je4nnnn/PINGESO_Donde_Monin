"""ALFA 0.8.4: laboratorio loopback con cardinalidad variable de locales. Solo biblioteca estandar."""
import argparse
import hashlib
import hmac
import json
import getpass
import warnings
import base64
import re
import socket
import ssl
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
# Fixtures historicos conservados para suites de regresion; la logica central lee locations desde SQLite.
LABELS = ['FoodTruck01', 'FoodTruck02', 'FoodTruck03']
CODE_RE = re.compile(r'^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$')
SESSION_KEYS = {}


def utc():
    return datetime.now(timezone.utc).isoformat()


def inside(path):
    p = Path(path).resolve()
    p.relative_to(ROOT / 'Alfa092')
    return p


def validate_code(value):
    if type(value) is not str or not CODE_RE.match(value):
        raise ValueError('LOCATION_CODE')
    return value


def validate_display_name(value, fallback):
    text = fallback if value is None else value
    if type(text) is not str or not 1 <= len(text.strip()) <= 80 or '\0' in text:
        raise ValueError('DISPLAY_NAME')
    return text.strip()


def validate_uuid(value):
    if type(value) is not str or str(uuid.UUID(value)) != value or uuid.UUID(value).int == 0:
        raise ValueError('UUID')
    return value


@contextmanager
def connect(path, create=False):
    path = inside(path)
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


def discover_local_codes(folder):
    folder = inside(folder)
    found = []
    for child in sorted(folder.iterdir(), key=lambda p: p.name):
        if child.is_dir() and CODE_RE.match(child.name) and (child / 'alfa01.sqlite').is_file():
            found.append(child.name)
    return found


def read_local_identity(folder, code):
    validate_code(code)
    local_path = inside(Path(folder) / code / 'alfa01.sqlite')
    with connect(local_path) as local:
        schema = local.execute('SELECT version FROM sync_schema').fetchone()
        if not schema or schema['version'] != 4:
            raise ValueError('LOCAL_SYNC_SCHEMA')
        identity = local.execute('SELECT device_id, truck_id, label FROM sync_installation WHERE id=1').fetchone()
    if not identity or identity['label'] != code:
        raise ValueError('LOCAL_IDENTITY_MISMATCH')
    device_id = validate_uuid(identity['device_id'])
    truck_id = validate_uuid(identity['truck_id'])
    if device_id == truck_id:
        raise ValueError('LOCAL_IDENTITY_DUPLICATE_UUID')
    return {'device_id': device_id, 'truck_id': truck_id, 'code': code}


def registered_codes(folder):
    with connect(Path(folder) / 'central.sqlite') as db:
        return [r['code'] for r in db.execute('SELECT code FROM locations ORDER BY code')]


def provision(folder, codes=None, display_names=None):
    folder = inside(folder)
    central = folder / 'central.sqlite'
    if central.exists() or (folder / 'privado.dpapi').exists():
        raise ValueError('NO_OVERWRITE')
    selected_codes = discover_local_codes(folder) if codes is None else [validate_code(c) for c in codes]
    if len(set(selected_codes)) != len(selected_codes):
        raise ValueError('DUPLICATE_LOCATION_CODE')
    names = display_names or {}
    now = utc()
    keys = {code: secrets.token_urlsafe(32) for code in selected_codes}
    keys['admin'] = secrets.token_urlsafe(32)
    with connect(central, create=True) as db:
        db.executescript('''
        CREATE TABLE locations(
            truck_id TEXT PRIMARY KEY,
            code TEXT UNIQUE NOT NULL CHECK(length(code) BETWEEN 1 AND 40 AND code NOT GLOB '*[^A-Za-z0-9_-]*'),
            display_name TEXT NOT NULL CHECK(length(trim(display_name)) BETWEEN 1 AND 80),
            business_status TEXT NOT NULL CHECK(business_status IN ('ACTIVE','INACTIVE')),
            created_utc TEXT NOT NULL,
            updated_utc TEXT NOT NULL,
            revision INTEGER NOT NULL CHECK(revision>=1)
        );
        CREATE TABLE credentials(subject TEXT PRIMARY KEY, token_hash TEXT NOT NULL, role TEXT NOT NULL, active INTEGER NOT NULL, revision INTEGER NOT NULL, expires_at REAL NOT NULL);
        CREATE TABLE metadata(key TEXT PRIMARY KEY, value TEXT NOT NULL);
        CREATE TABLE devices(device_id TEXT PRIMARY KEY, truck_id TEXT UNIQUE NOT NULL REFERENCES locations(truck_id), label TEXT UNIQUE NOT NULL, last_success TEXT, pending INTEGER, pending_at TEXT, failed INTEGER, highwater INTEGER, source_sales_total INTEGER, source_sales_count INTEGER);
        CREATE TABLE events(event_id TEXT PRIMARY KEY, device_id TEXT NOT NULL REFERENCES devices(device_id), sequence INTEGER NOT NULL, truck_id TEXT NOT NULL, reference TEXT NOT NULL, type TEXT NOT NULL, schema_version INTEGER NOT NULL, occurred_utc TEXT NOT NULL, payload TEXT NOT NULL, payload_hash TEXT NOT NULL, receipt TEXT NOT NULL UNIQUE, accepted_utc TEXT NOT NULL, UNIQUE(device_id,sequence), UNIQUE(truck_id,type,reference));
        CREATE TABLE entity_claims(truck_id TEXT NOT NULL, entity_key TEXT NOT NULL, event_id TEXT NOT NULL UNIQUE REFERENCES events(event_id), PRIMARY KEY(truck_id,entity_key));
        CREATE TABLE errors(id INTEGER PRIMARY KEY, utc TEXT NOT NULL, subject TEXT NOT NULL, code TEXT NOT NULL);
        CREATE TABLE audit(id INTEGER PRIMARY KEY, utc TEXT NOT NULL, subject TEXT NOT NULL, action TEXT NOT NULL);
        CREATE TRIGGER immutable_event_update BEFORE UPDATE ON events BEGIN SELECT RAISE(ABORT,'IMMUTABLE'); END;
        CREATE TRIGGER immutable_event_delete BEFORE DELETE ON events BEGIN SELECT RAISE(ABORT,'IMMUTABLE'); END;
        ''')
        db.execute('INSERT INTO metadata VALUES(?,?)', ('admin_salt', secrets.token_hex(32)))
        db.execute('INSERT INTO metadata VALUES(?,?)', ('schema', '4'))
        for code in selected_codes:
            identity = read_local_identity(folder, code)
            display = validate_display_name(names.get(code), code)
            db.execute('INSERT INTO locations(truck_id,code,display_name,business_status,created_utc,updated_utc,revision) VALUES(?,?,?,?,?,?,1)',
                       (identity['truck_id'], code, display, 'ACTIVE', now, now))
            db.execute('INSERT INTO devices(device_id,truck_id,label) VALUES(?,?,?)',
                       (identity['device_id'], identity['truck_id'], code))
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',
                       (now, 'PROVISION', 'REGISTER_LOCATION:' + code + ':' + identity['truck_id']))
        for subject, token in keys.items():
            db.execute('INSERT INTO credentials VALUES(?,?,?,1,1,?)',
                       (subject, digest(token), 'ADMIN' if subject == 'admin' else 'DEVICE', time.time() + (900 if subject == 'admin' else 86400)))
    SESSION_KEYS[str(folder)] = keys


def register_location(folder, code, display_name=None, actor='ADMIN', issue_session_key=False):
    folder = inside(folder)
    validate_code(code)
    display = validate_display_name(display_name, code)
    identity = read_local_identity(folder, code)
    now = utc()
    with connect(folder / 'central.sqlite') as db:
        db.execute('BEGIN IMMEDIATE')
        existing_loc = db.execute('SELECT * FROM locations WHERE code=? OR truck_id=?', (code, identity['truck_id'])).fetchone()
        existing_dev = db.execute('SELECT * FROM devices WHERE label=? OR device_id=? OR truck_id=?', (code, identity['device_id'], identity['truck_id'])).fetchone()
        if existing_loc or existing_dev:
            if (existing_loc and existing_dev and
                    existing_loc['code'] == code and existing_loc['truck_id'] == identity['truck_id'] and
                    existing_dev['label'] == code and existing_dev['device_id'] == identity['device_id'] and
                    existing_dev['truck_id'] == identity['truck_id']):
                return {
                    'created': False, 'idempotent': True, 'code': code,
                    'display_name': existing_loc['display_name'],
                    'truck_id': identity['truck_id'], 'device_id': identity['device_id'],
                    'business_status': existing_loc['business_status'], 'revision': existing_loc['revision']
                }
            raise ValueError('LOCATION_CONFLICT')
        db.execute('INSERT INTO locations(truck_id,code,display_name,business_status,created_utc,updated_utc,revision) VALUES(?,?,?,?,?,?,1)',
                   (identity['truck_id'], code, display, 'ACTIVE', now, now))
        db.execute('INSERT INTO devices(device_id,truck_id,label) VALUES(?,?,?)',
                   (identity['device_id'], identity['truck_id'], code))
        token = secrets.token_urlsafe(32)
        expires = time.time() + 86400 if (issue_session_key and str(folder) in SESSION_KEYS) else 0
        db.execute('INSERT INTO credentials VALUES(?,?,?,1,1,?)', (code, digest(token), 'DEVICE', expires))
        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)',
                   (now, actor, 'REGISTER_LOCATION:' + code + ':' + identity['truck_id']))
        if issue_session_key and str(folder) in SESSION_KEYS:
            SESSION_KEYS[str(folder)][code] = token
    return {
        'created': True, 'idempotent': False, 'code': code, 'display_name': display,
        'truck_id': identity['truck_id'], 'device_id': identity['device_id'],
        'business_status': 'ACTIVE', 'revision': 1
    }


def set_location_status(folder, code, status, actor='ADMIN'):
    folder = inside(folder)
    validate_code(code)
    if status not in ('ACTIVE', 'INACTIVE'):
        raise ValueError('BUSINESS_STATUS')
    now = utc()
    with connect(folder / 'central.sqlite') as db:
        db.execute('BEGIN IMMEDIATE')
        loc = db.execute('SELECT * FROM locations WHERE code=?', (code,)).fetchone()
        if not loc:
            raise ValueError('LOCATION_NOT_FOUND')
        if loc['business_status'] == status:
            return {
                'code': loc['code'], 'display_name': loc['display_name'], 'truck_id': loc['truck_id'],
                'business_status': loc['business_status'], 'revision': loc['revision'], 'changed': False
            }
        db.execute('UPDATE locations SET business_status=?, updated_utc=?, revision=revision+1 WHERE code=?', (status, now, code))
        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)', (now, actor, 'LOCATION_STATUS:' + code + ':' + status))
        updated = db.execute('SELECT * FROM locations WHERE code=?', (code,)).fetchone()
    return {
        'code': updated['code'], 'display_name': updated['display_name'], 'truck_id': updated['truck_id'],
        'business_status': updated['business_status'], 'revision': updated['revision'], 'changed': True
    }


def list_locations(db):
    rows = db.execute('SELECT truck_id, code, display_name, business_status, created_utc, updated_utc, revision FROM locations ORDER BY code').fetchall()
    return [dict(r) for r in rows]


def file_sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for chunk in iter(lambda: f.read(65536), b''):
            h.update(chunk)
    return h.hexdigest().upper()


def backup_central(folder, dest_dir):
    folder = inside(folder)
    dest_dir = inside(dest_dir)
    dest_dir.mkdir(parents=True, exist_ok=True)
    source = folder / 'central.sqlite'
    if not source.is_file():
        raise ValueError('CENTRAL_MISSING')
    name = 'central-backup-' + datetime.now(timezone.utc).strftime('%Y%m%d%H%M%S') + '-' + uuid.uuid4().hex + '.sqlite'
    target = dest_dir / name
    if target.exists():
        raise ValueError('NO_OVERWRITE')
    # Snapshot consistente via SQLite Backup API (nunca copia cruda de archivo activo).
    src_db = sqlite3.connect(source, timeout=1.5)
    dst_db = sqlite3.connect(target, timeout=1.5)
    try:
        dst_db.execute('PRAGMA synchronous=EXTRA')
        src_db.backup(dst_db)
        dst_db.commit()
        if dst_db.execute('PRAGMA quick_check').fetchone()[0] != 'ok':
            raise ValueError('BACKUP_INTEGRITY')
        if dst_db.execute('PRAGMA foreign_key_check').fetchone() is not None:
            raise ValueError('BACKUP_FK')
        schema = dst_db.execute("SELECT value FROM metadata WHERE key='schema'").fetchone()[0]
        locs = dst_db.execute('SELECT count(*) FROM locations').fetchone()[0]
        events = dst_db.execute('SELECT count(*) FROM events').fetchone()[0]
        audits = dst_db.execute('SELECT count(*) FROM audit').fetchone()[0]
    finally:
        dst_db.close()
        src_db.close()
    sha = file_sha256(target)
    manifest_text = '\n'.join([
        'ALFA092_CENTRAL_BACKUP_V1',
        'SHA256=' + sha,
        'SCHEMA=' + str(schema),
        'UTC=' + utc(),
        'LOCATIONS=' + str(locs),
        'EVENTS=' + str(events),
        'AUDIT=' + str(audits),
        ''
    ])
    manifest_path = Path(str(target) + '.manifest.txt')
    manifest_path.write_text(manifest_text, encoding='utf-8')
    return {'backup': str(target), 'manifest': str(manifest_path), 'sha256': sha, 'schema': str(schema), 'locations': locs, 'events': events}


def verify_central_backup(backup_path):
    backup_path = inside(backup_path)
    manifest_path = Path(str(backup_path) + '.manifest.txt')
    if not backup_path.is_file() or not manifest_path.is_file():
        raise ValueError('BACKUP_OR_MANIFEST_MISSING')
    lines = [ln.strip() for ln in manifest_path.read_text(encoding='utf-8').splitlines() if ln.strip()]
    if len(lines) < 6 or lines[0] != 'ALFA092_CENTRAL_BACKUP_V1':
        raise ValueError('MANIFEST_FORMAT')
    meta = dict(ln.split('=', 1) for ln in lines[1:] if '=' in ln)
    actual_sha = file_sha256(backup_path)
    if meta.get('SHA256') != actual_sha:
        raise ValueError('BACKUP_SHA256_MISMATCH')
    with connect(backup_path) as db:
        if db.execute('PRAGMA quick_check').fetchone()[0] != 'ok':
            raise ValueError('BACKUP_INTEGRITY')
        if db.execute('PRAGMA foreign_key_check').fetchone() is not None:
            raise ValueError('BACKUP_FK')
        schema = db.execute("SELECT value FROM metadata WHERE key='schema'").fetchone()[0]
        locs = db.execute('SELECT count(*) FROM locations').fetchone()[0]
        events = db.execute('SELECT count(*) FROM events').fetchone()[0]
    if str(schema) != meta.get('SCHEMA') or str(locs) != meta.get('LOCATIONS') or str(events) != meta.get('EVENTS'):
        raise ValueError('MANIFEST_COUNTS_MISMATCH')
    return {'ok': True, 'sha256': actual_sha, 'schema': str(schema), 'locations': locs, 'events': events}


def restore_central(backup_path, target_folder):
    info = verify_central_backup(backup_path)
    backup_path = inside(backup_path)
    target_folder = inside(target_folder)
    target_db = target_folder / 'central.sqlite'
    if target_db.exists():
        raise ValueError('NO_OVERWRITE_CENTRAL')
    target_folder.mkdir(parents=True, exist_ok=True)
    target_db.write_bytes(backup_path.read_bytes())
    if file_sha256(target_db) != info['sha256']:
        raise ValueError('RESTORE_HASH_MISMATCH')
    with connect(target_db) as db:
        if db.execute('PRAGMA quick_check').fetchone()[0] != 'ok':
            raise ValueError('RESTORE_INTEGRITY')
    return {'restored': str(target_db), 'sha256': info['sha256'], 'locations': info['locations'], 'events': info['events']}


def report_sales(db):
    # Fecha comercial congelada por WinForms con la misma zona de ALFA07.
    result = dict(as_of_utc=utc(), time_basis='Chile: Pacific SA Standard Time, fecha declarada por origen', realtime=False,
                  warning='Datos de ultima sincronizacion. Pendientes offline desconocidos. IVA estimado, no impuesto a pagar ni documento tributario.',
                  locations=list_locations(db),
                  trucks=[], daily={}, monthly={}, total=0, voided_sales=0, voided_gross=0, estimated_vat=0, unclassified=0, taxable=0, exempt=0, non_taxable=0)
    query = '''
        SELECT d.*, l.code, l.display_name, l.business_status, l.revision AS location_revision
        FROM devices d
        JOIN locations l ON l.truck_id = d.truck_id
        ORDER BY l.code
    '''
    for device in db.execute(query):
        item = dict(device)
        item.update(total=0, sales=0, voided_sales=0, voided_gross=0, daily={}, monthly={})
        voided_ids = {
            json.loads(vr['payload'])['sale_id']
            for vr in db.execute("SELECT payload FROM events WHERE device_id=? AND type='SALE_VOIDED'", (device['device_id'],))
        }
        for row in db.execute("SELECT * FROM events WHERE device_id=? AND type='SALE_CONFIRMED'", (device['device_id'],)):
            p = json.loads(row['payload'])
            if row['reference'] in voided_ids:
                item['voided_sales'] += 1
                item['voided_gross'] += p['total']
                result['voided_sales'] += 1
                result['voided_gross'] += p['total']
                continue
            item['total'] += p['total']
            item['sales'] += 1
            day = p['business_date']
            month = day[:7]
            result['daily'][day] = result['daily'].get(day, 0) + p['total']
            result['monthly'][month] = result['monthly'].get(month, 0) + p['total']
            item['daily'][day] = item['daily'].get(day, 0) + p['total']
            item['monthly'][month] = item['monthly'].get(month, 0) + p['total']
            groups = {}
            for line in p['lines']:
                gross = line['price'] * line['quantity']
                if line['treatment'] == 'AFECTA':
                    groups[line['rate_bp']] = groups.get(line['rate_bp'], 0) + gross
                    result['taxable'] += gross
                if line['treatment'] == 'EXENTA':
                    result['exempt'] += gross
                if line['treatment'] == 'NO_AFECTA':
                    result['non_taxable'] += gross
                if line['treatment'] == 'SIN_CLASIFICAR':
                    result['unclassified'] += gross
            for rate, gross in groups.items():
                result['estimated_vat'] += int((Decimal(gross) * rate / Decimal(10000 + rate)).quantize(Decimal(1), rounding=ROUND_HALF_UP))
        result['total'] += item['total']
        result['trucks'].append(item)
    result['errors'] = [dict(r) for r in db.execute('SELECT * FROM errors ORDER BY id DESC LIMIT 100')]
    return result


def report(db):
    return enrich(db, report_sales(db))


PAGE = Path(__file__).with_name('panel.html').read_text(encoding='utf-8')


class Server(ThreadingHTTPServer):
    daemon_threads = True
    allow_reuse_address = False

    def server_bind(self):
        if hasattr(socket, 'SO_EXCLUSIVEADDRUSE'):
            self.socket.setsockopt(socket.SOL_SOCKET, socket.SO_EXCLUSIVEADDRUSE, 1)
        super().server_bind()

    def __init__(self, folder, port=0, tls_cert=None, tls_key=None):
        self.folder = inside(folder)
        chile_today()  # Resolver zona una vez antes de abrir lectores concurrentes.
        with connect(self.folder / 'central.sqlite') as db:
            if db.execute("SELECT value FROM metadata WHERE key='schema'").fetchone()[0] != '4':
                raise ValueError('CENTRAL_SCHEMA')
        # Solo loopback; nunca bind global. Hooks de fallo solo memoria/pruebas.
        self.drop_ack = False
        self.slots = threading.BoundedSemaphore(16)
        self.auth_lock = threading.Lock()
        self.auth_failures = {}
        self.auth_max_failures = 12
        self.auth_window_seconds = 60
        self.use_tls = bool(tls_cert and tls_key)
        super().__init__(('127.0.0.1', port), Handler)
        if self.use_tls:
            ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
            ctx.minimum_version = ssl.TLSVersion.TLSv1_2
            ctx.load_cert_chain(certfile=str(inside(tls_cert)), keyfile=str(inside(tls_key)))
            self.socket = ctx.wrap_socket(self.socket, server_side=True)

    def check_rate_limit(self, client_ip, role):
        now = time.time()
        key = (client_ip, role)
        with self.auth_lock:
            stamps = [t for t in self.auth_failures.get(key, []) if now - t < self.auth_window_seconds]
            self.auth_failures[key] = stamps
            if len(stamps) >= self.auth_max_failures:
                retry = max(1, int(self.auth_window_seconds - (now - stamps[0])))
                return retry
        return 0

    def record_auth_failure(self, client_ip, role):
        now = time.time()
        key = (client_ip, role)
        with self.auth_lock:
            stamps = [t for t in self.auth_failures.get(key, []) if now - t < self.auth_window_seconds]
            stamps.append(now)
            self.auth_failures[key] = stamps

    def clear_auth_failures(self, client_ip, role):
        with self.auth_lock:
            self.auth_failures.pop((client_ip, role), None)

    def process_request(self, request, address):
        if not self.slots.acquire(blocking=False):
            request.close()
            return
        request.settimeout(3)
        try:
            super().process_request(request, address)
        except BaseException:
            self.slots.release()
            raise

    def process_request_thread(self, request, address):
        try:
            super().process_request_thread(request, address)
        finally:
            self.slots.release()


class Handler(BaseHTTPRequestHandler):
    server_version = 'DondeMoninLab/0.9.2'

    def log_message(self, *args):
        pass

    def answer(self, status, data, html=False, extra_headers=None):
        body = data.encode() if html else json.dumps(data).encode()
        self.send_response(status)
        self.send_header('Content-Type', 'text/html; charset=utf-8' if html else 'application/json')
        self.send_header('Content-Length', str(len(body)))
        self.send_header('Cache-Control', 'no-store')
        self.send_header('X-Content-Type-Options', 'nosniff')
        if getattr(self.server, 'use_tls', False):
            self.send_header('Strict-Transport-Security', 'max-age=31536000')
        if extra_headers:
            for k, v in extra_headers.items():
                self.send_header(k, v)
        scripts = re.findall(r'<script>(.*?)</script>', data, re.S) if html else []
        hashes = ' '.join("'sha256-" + base64.b64encode(hashlib.sha256(s.encode()).digest()).decode() + "'" for s in scripts)
        self.send_header('Content-Security-Policy', "default-src 'self'; script-src " + (hashes or "'none'") + "; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'")
        self.end_headers()
        self.wfile.write(body)

    def auth(self, db, role):
        client_ip = self.client_address[0] if self.client_address else '127.0.0.1'
        retry_after = self.server.check_rate_limit(client_ip, role)
        if retry_after > 0:
            return ('RATE_LIMITED', retry_after)
        header = self.headers.get('Authorization', '')
        if not header.startswith('Bearer ') or len(header) > 200:
            self.server.record_auth_failure(client_ip, role)
            return (None, 0)
        candidate = digest(header[7:])
        for r in db.execute('SELECT * FROM credentials WHERE active=1 AND role=? AND expires_at>?', (role, time.time())):
            if hmac.compare_digest(candidate, r['token_hash']):
                self.server.clear_auth_failures(client_ip, role)
                return (r['subject'], 0)
        self.server.record_auth_failure(client_ip, role)
        return (None, 0)

    def require_auth(self, db, role):
        subject, retry_after = self.auth(db, role)
        if subject == 'RATE_LIMITED':
            db.execute('INSERT INTO errors(utc,subject,code) VALUES(?,?,?)', (utc(), role, 'AUTH_RATE_LIMITED'))
            db.commit()
            self.answer(429, {'code': 'RATE_LIMITED', 'retry_after': retry_after}, extra_headers={'Retry-After': str(retry_after)})
            return None
        if not subject:
            self.answer(401, {'code': 'AUTH'})
            return None
        return subject

    def safe_host(self):
        return self.headers.get('Host') == '127.0.0.1:' + str(self.server.server_port)

    def do_GET(self):
        try:
            self.read_get()
        except ValueError:
            self.answer(400, {'code': 'INVALID_QUERY'})
        except (sqlite3.Error, OSError):
            self.answer(503, {'code': 'STORAGE_RETRY'})

    def read_get(self):
        if not self.safe_host():
            self.answer(403, {'code': 'HOST'})
            return
        if self.path == '/':
            with connect(self.server.folder / 'central.sqlite') as db:
                salt = db.execute("SELECT value FROM metadata WHERE key='admin_salt'").fetchone()[0]
            self.answer(200, PAGE.replace('$SALT$', salt), True)
            return
        route = urlsplit(self.path)
        if route.path not in ('/api/report', '/api/monthly.csv', '/api/locations'):
            self.answer(404, {'code': 'NOT_FOUND'})
            return
        with connect(self.server.folder / 'central.sqlite') as db:
            subject = self.require_auth(db, 'ADMIN')
            if not subject:
                return
            if route.path == '/api/locations':
                self.answer(200, {'locations': list_locations(db)})
                return
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)', (utc(), subject, 'REPORT'))
            db.commit()
            db.execute('BEGIN')
            data = report(db)
            params = parse_qs(route.query, keep_blank_values=True)
            if any(k not in ('from', 'to', 'truck', 'include_inactive') or len(v) != 1 for k, v in params.items()):
                raise ValueError('QUERY')
            raw_inc = params.get('include_inactive', ['1'])[0]
            if raw_inc not in ('0', '1'):
                raise ValueError('INCLUDE_INACTIVE')
            include_inactive = raw_inc == '1'
            data['vat_summary'] = summarize(
                db, data,
                params.get('from', [None])[0],
                params.get('to', [None])[0],
                params.get('truck', [None])[0] or None,
                include_inactive=include_inactive
            )
        if route.path == '/api/monthly.csv':
            body = csv_summary(data['vat_summary']).encode('utf-8')
            self.send_response(200)
            self.send_header('Content-Type', 'text/csv; charset=utf-8')
            self.send_header('Content-Disposition', 'attachment; filename="resumen-iva.csv"')
            self.send_header('Content-Length', str(len(body)))
            self.send_header('Cache-Control', 'no-store')
            self.end_headers()
            self.wfile.write(body)
        else:
            self.answer(200, data)

    def do_POST(self):
        if not self.safe_host() or self.path not in ('/api/event', '/api/status', '/api/locations', '/api/locations/status'):
            self.answer(403, {'code': 'ROUTE'})
            return
        try:
            self.connection.settimeout(3)
            size = int(self.headers.get('Content-Length', '0'))
            if not 0 < size <= 131072 or self.headers.get('Transfer-Encoding'):
                raise ValueError('SIZE')
            raw = self.rfile.read(size)
            if len(raw) != size:
                raise ValueError('TRUNCATED')
            body = json.loads(raw)
            if self.path in ('/api/locations', '/api/locations/status'):
                with connect(self.server.folder / 'central.sqlite') as db:
                    subject = self.require_auth(db, 'ADMIN')
                    if not subject:
                        return
                if type(body) is not dict:
                    raise ValueError('BODY')
                if self.path == '/api/locations':
                    if not set(body).issubset({'code', 'display_name'}) or 'code' not in body:
                        raise ValueError('FIELDS')
                    reply = register_location(self.server.folder, body['code'], body.get('display_name'), actor=subject, issue_session_key=True)
                    self.answer(200, reply)
                    return
                else:
                    fields(body, 'code business_status')
                    reply = set_location_status(self.server.folder, body['code'], body['business_status'], actor=subject)
                    self.answer(200, reply)
                    return
            with connect(self.server.folder / 'central.sqlite') as db:
                db.execute('BEGIN IMMEDIATE')
                subject = self.require_auth(db, 'DEVICE')
                if not subject:
                    return
                device = db.execute('SELECT * FROM devices WHERE label=?', (subject,)).fetchone()
                if self.path == '/api/status':
                    if type(body) is not dict:
                        raise ValueError('STATUS')
                    if set(body) == {'pending'}:
                        integer(body['pending'], 0, 10**9)
                        db.execute('UPDATE devices SET pending=?,pending_at=?,last_success=? WHERE label=?', (body['pending'], utc(), utc(), subject))
                    else:
                        fields(body, 'pending failed highwater sales_total sales_count')
                        for key in body:
                            integer(body[key], 0, 2**63 - 1)
                        if body['failed'] > body['pending'] or body['pending'] > body['highwater'] or body['highwater'] < (device['highwater'] or 0):
                            raise ValueError('STATUS_ROLLBACK')
                        db.execute('UPDATE devices SET pending=?,failed=?,highwater=?,source_sales_total=?,source_sales_count=?,pending_at=?,last_success=? WHERE label=?',
                                   (body['pending'], body['failed'], body['highwater'], body['sales_total'], body['sales_count'], utc(), utc(), subject))
                    reply = {'ok': True}
                else:
                    validate_event(body, device)
                    old = db.execute('SELECT * FROM events WHERE event_id=?', (body['event_id'],)).fetchone()
                    if old:
                        if any(old[k] != body[k] for k in body):
                            raise ValueError('CONFLICT')
                        receipt = old['receipt']
                    else:
                        receipt = str(uuid.uuid4())
                        names = list(body)
                        db.execute('INSERT INTO events(' + ','.join(names) + ',receipt,accepted_utc) VALUES(' + ','.join('?' for _ in range(len(names) + 2)) + ')',
                                   [body[k] for k in names] + [receipt, utc()])
                        db.execute('INSERT INTO entity_claims VALUES(?,?,?)', (body['truck_id'], claim(body), body['event_id']))
                        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)', (utc(), subject, 'ACCEPT'))
                    db.execute('UPDATE devices SET last_success=? WHERE label=?', (utc(), subject))
                    reply = {'event_id': body['event_id'], 'payload_hash': body['payload_hash'], 'receipt': receipt}
            if self.path == '/api/event' and self.server.drop_ack:
                self.server.drop_ack = False
                self.close_connection = True
                self.connection.close()
                return
            self.answer(200, reply)
        except (ValueError, KeyError, TypeError, AttributeError, OverflowError, sqlite3.IntegrityError):
            with connect(self.server.folder / 'central.sqlite') as db:
                db.execute('INSERT INTO errors(utc,subject,code) VALUES(?,?,?)', (utc(), locals().get('subject') or 'UNKNOWN', 'REJECTED_CONFLICT_OR_SCHEMA'))
            self.answer(409, {'code': 'REVIEW_REQUIRED'})
        except (OSError, sqlite3.OperationalError):
            self.answer(503, {'code': 'STORAGE_RETRY'})


FIELDS = ('event_id', 'device_id', 'sequence', 'truck_id', 'reference', 'type', 'schema_version', 'occurred_utc', 'payload', 'payload_hash')


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


def request(base, path, token, data=None, cafile=None):
    parsed = urlsplit(base)
    if parsed.scheme not in ('http', 'https') or parsed.hostname != '127.0.0.1' or parsed.username or parsed.password or parsed.path or parsed.query or parsed.fragment or not parsed.port:
        raise ValueError('LOOPBACK_ONLY')
    req = Request(base + path, data=None if data is None else json.dumps(data).encode(),
                  headers={'Authorization': 'Bearer ' + token, 'Content-Type': 'application/json'})
    handlers = [ProxyHandler({}), NoRedirect()]
    if parsed.scheme == 'https':
        from urllib.request import HTTPSHandler
        ctx = ssl.create_default_context(cafile=str(inside(cafile)) if cafile else None)
        ctx.minimum_version = ssl.TLSVersion.TLSv1_2
        handlers.append(HTTPSHandler(context=ctx))
    with build_opener(*handlers).open(req, timeout=3) as r:
        limit = 4 * 1024 * 1024 if path.startswith('/api/report') else 65536
        body = r.read(limit + 1)
        if len(body) > limit:
            raise ValueError('RESPONSE_SIZE')
        return json.loads(body)


def sync(folder, label, base, limit=50):
    validate_code(label)
    keys = load_keys(folder)
    if label not in keys:
        raise ValueError('LABEL_NOT_IN_SESSION')
    token = keys[label]
    path = Path(folder) / label / 'alfa01.sqlite'
    with connect(path) as db:
        rows = db.execute("SELECT * FROM sync_outbox WHERE state='PENDING' AND (next_attempt_utc IS NULL OR CAST(next_attempt_utc AS REAL)<=?) ORDER BY sequence LIMIT ?", (time.time(), limit)).fetchall()
    for row in rows:
        event = {k: row[k] for k in FIELDS}
        try:
            reply = request(base, '/api/event', token, event)
            if reply['event_id'] != row['event_id'] or reply['payload_hash'] != row['payload_hash']:
                raise ValueError('ACK')
            if str(uuid.UUID(reply['receipt'])) != reply['receipt'] or uuid.UUID(reply['receipt']).int == 0:
                raise ValueError('ACK_RECEIPT')
            with connect(path) as db:
                db.execute("UPDATE sync_outbox SET state='ACKNOWLEDGED',acknowledged_utc=?,central_receipt=?,last_error_code=NULL WHERE event_id=?", (utc(), reply['receipt'], row['event_id']))
        except (OSError, ValueError, KeyError) as error:
            review = isinstance(error, HTTPError) and error.code in (400, 401, 403, 409)
            state = 'AUTH_REQUIRED' if isinstance(error, HTTPError) and error.code in (401, 403) else 'FAILED_REVIEW' if review else 'PENDING'
            code = 'REVIEW_REQUIRED' if review else 'TRANSPORT_OR_ACK'
            delay = min(300, 2 ** min(row['attempts'] + 1, 9)) + secrets.randbelow(1000) / 1000
            with connect(path) as db:
                db.execute("UPDATE sync_outbox SET state=?,attempts=attempts+1,next_attempt_utc=?,last_error_code=? WHERE event_id=? AND state='PENDING'", (state, str(time.time() + delay), code, row['event_id']))
            break
    with connect(path) as db:
        db.execute('BEGIN')
        pending = db.execute("SELECT count(*) FROM sync_outbox WHERE state!='ACKNOWLEDGED'").fetchone()[0]
        failed = db.execute("SELECT count(*) FROM sync_outbox WHERE state IN ('FAILED_REVIEW','AUTH_REQUIRED')").fetchone()[0]
        highwater = db.execute('SELECT coalesce(max(sequence),0) FROM sync_outbox').fetchone()[0]
        has_voids = db.execute("SELECT count(*) FROM sqlite_master WHERE type='table' AND name='sale_voids'").fetchone()[0] > 0
        if has_voids:
            sales_total, sales_count = db.execute('SELECT coalesce(sum(total),0),count(*) FROM sales WHERE id NOT IN (SELECT sale_id FROM sale_voids)').fetchone()
        else:
            sales_total, sales_count = db.execute('SELECT coalesce(sum(total),0),count(*) FROM sales').fetchone()
    try:
        request(base, '/api/status', token, {'pending': pending, 'failed': failed, 'highwater': highwater, 'sales_total': sales_total, 'sales_count': sales_count})
    except OSError:
        pass
    return pending


def credential(folder, subject, revoke=False):
    folder = inside(folder)
    keys = load_keys(folder)
    with connect(folder / 'central.sqlite') as db:
        exists = db.execute('SELECT subject FROM credentials WHERE subject=?', (subject,)).fetchone()
        if not exists:
            raise ValueError('SUBJECT')
        if revoke:
            db.execute('UPDATE credentials SET active=0,revision=revision+1 WHERE subject=?', (subject,))
        else:
            keys[subject] = secrets.token_urlsafe(32)
            db.execute('UPDATE credentials SET token_hash=?,active=1,revision=revision+1,expires_at=? WHERE subject=?',
                       (digest(keys[subject]), time.time() + (900 if subject == 'admin' else 86400), subject))
        db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)', (utc(), subject, 'REVOKE' if revoke else 'ROTATE'))


def main():
    p = argparse.ArgumentParser()
    p.add_argument('command', choices=['session', 'serve', 'revoke', 'enroll', 'register-local', 'set-location-status', 'backup-central', 'verify-backup', 'restore-central'])
    p.add_argument('folder', type=inside)
    p.add_argument('--port', type=int, default=18080)
    p.add_argument('--subject', default='admin')
    p.add_argument('--code', default='')
    p.add_argument('--name', default='')
    p.add_argument('--status', default='', choices=['', 'ACTIVE', 'INACTIVE'])
    p.add_argument('--dest', default='')
    p.add_argument('--backup', default='')
    p.add_argument('--tls-cert', default='')
    p.add_argument('--tls-key', default='')
    args = p.parse_args()
    if args.command == 'serve':
        proto = 'https' if (args.tls_cert and args.tls_key) else 'http'
        print('Laboratorio en ' + proto + '://127.0.0.1:' + str(args.port), flush=True)
        Server(args.folder, args.port, tls_cert=args.tls_cert or None, tls_key=args.tls_key or None).serve_forever(poll_interval=0.2)
    elif args.command == 'backup-central':
        res = backup_central(args.folder, args.dest or str(args.folder / 'RespaldosCentral'))
        print(json.dumps(res, ensure_ascii=False), flush=True)
    elif args.command == 'verify-backup':
        res = verify_central_backup(args.backup or args.folder)
        print(json.dumps(res, ensure_ascii=False), flush=True)
    elif args.command == 'restore-central':
        res = restore_central(args.backup, args.folder)
        print(json.dumps(res, ensure_ascii=False), flush=True)
    elif args.command == 'register-local':
        res = register_location(args.folder, args.code, args.name or None, actor='CLI_ADMIN', issue_session_key=False)
        print(json.dumps(res, ensure_ascii=False), flush=True)
    elif args.command == 'set-location-status':
        res = set_location_status(args.folder, args.code, args.status, actor='CLI_ADMIN')
        print(json.dumps(res, ensure_ascii=False), flush=True)
    elif args.command == 'session':
        # Nueva sesion: secretos de dispositivos efimeros, solo hashes en SQLite.
        # Reservar puerto ANTES de rotar: una segunda consola no invalida al servidor activo.
        server = Server(args.folder, args.port)
        with warnings.catch_warnings():
            warnings.simplefilter('error', getpass.GetPassWarning)
            password = getpass.getpass('Clave ADMIN de laboratorio (minimo 20 caracteres, no se guarda): ')
            if len(password) < 20 or len(password) > 128 or password != getpass.getpass('Repetir clave: '):
                raise ValueError('PASSWORD_POLICY')
        codes = registered_codes(args.folder)
        keys = {code: secrets.token_urlsafe(32) for code in codes}
        with connect(args.folder / 'central.sqlite') as db:
            salt = bytes.fromhex(db.execute("SELECT value FROM metadata WHERE key='admin_salt'").fetchone()[0])
        keys['admin'] = hashlib.pbkdf2_hmac('sha256', password.encode(), salt, 200000).hex()
        password = None
        SESSION_KEYS[str(args.folder)] = keys
        with connect(args.folder / 'central.sqlite') as db:
            for subject, token in keys.items():
                db.execute('UPDATE credentials SET token_hash=?,revision=revision+1,expires_at=? WHERE subject=?',
                           (digest(token), time.time() + (900 if subject == 'admin' else 86400), subject))
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)', (utc(), 'SESSION', 'ROTATE_ALL'))
            active = [r[0] for r in db.execute("SELECT subject FROM credentials WHERE active=1 AND role='DEVICE'")]
        for label in active:
            with connect(args.folder / label / 'alfa01.sqlite') as db:
                db.execute("UPDATE sync_outbox SET state='PENDING',next_attempt_utc=NULL,last_error_code=NULL WHERE state='AUTH_REQUIRED'")

        def worker():
            while True:
                try:
                    current_codes = registered_codes(args.folder)
                except (sqlite3.Error, OSError, ValueError):
                    current_codes = []
                for label in current_codes:
                    if label not in SESSION_KEYS.get(str(args.folder), {}):
                        continue
                    try:
                        sync(args.folder, label, 'http://127.0.0.1:' + str(args.port))
                    except (sqlite3.Error, OSError, ValueError):
                        print(utc() + ' WORKER_STORAGE_OR_SESSION ' + label, flush=True)
                time.sleep(2)

        threading.Thread(target=worker, daemon=True).start()
        print('Laboratorio en http://127.0.0.1:' + str(args.port) + ' · Ctrl+C termina servicio y worker', flush=True)
        server.serve_forever(poll_interval=0.2)
    else:
        with connect(args.folder / 'central.sqlite') as db:
            if not db.execute('SELECT subject FROM credentials WHERE subject=?', (args.subject,)).fetchone():
                raise ValueError('SUBJECT')
            if args.command == 'enroll':
                db.execute('UPDATE credentials SET active=1,token_hash=?,expires_at=0,revision=revision+1 WHERE subject=?', (digest(secrets.token_urlsafe(32)), args.subject))
            else:
                db.execute('UPDATE credentials SET active=0,revision=revision+1 WHERE subject=?', (args.subject,))
            db.execute('INSERT INTO audit(utc,subject,action) VALUES(?,?,?)', (utc(), args.subject, 'ENROLL' if args.command == 'enroll' else 'REVOKE'))


if __name__ == '__main__':
    main()
