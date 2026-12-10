"""Agente HTTPS de sincronizacion remota para DONDE MONIN (ALFA 0.9.2) hacia Cloudflare Workers + D1.
- Exige HTTPS estricto para cualquier destino que no sea loopback (127.0.0.1/localhost).
- Cifra el token de dispositivo en disco con Windows DPAPI (CryptProtectData, por usuario; nunca texto plano).
- Nunca bloquea la caja local: ante falta de senal reintenta con backoff exponencial conservando outbox durable.
"""
import argparse
import base64
import ctypes
import ctypes.wintypes as wintypes
import getpass
import hashlib
import json
import re
import secrets
import sqlite3
import ssl
import sys
import time
import uuid
from contextlib import contextmanager
from datetime import datetime, timezone
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.parse import urlsplit
from urllib.request import HTTPRedirectHandler, HTTPSHandler, Request, build_opener

ROOT = Path(__file__).resolve().parents[2]
FIELDS = (
    'event_id', 'device_id', 'sequence', 'truck_id', 'reference',
    'type', 'schema_version', 'occurred_utc', 'payload', 'payload_hash'
)


def utc_now():
    return datetime.now(timezone.utc).isoformat()


def inside(path):
    p = Path(path).resolve()
    try:
        p.relative_to(ROOT)
    except ValueError as e:
        raise ValueError('OUTSIDE_PROJECT') from e
    return p


def validate_remote_url(url):
    parsed = urlsplit((url or '').strip())
    host = (parsed.hostname or '').lower()
    if not host or parsed.username or parsed.password or parsed.query or parsed.fragment:
        raise ValueError('INVALID_URL')
    is_loopback = host in ('127.0.0.1', 'localhost', '::1')
    if parsed.scheme == 'http' and not is_loopback:
        raise ValueError('HTTPS_REQUIRED_FOR_REMOTE_HOST')
    if parsed.scheme not in ('https', 'http'):
        raise ValueError('UNSUPPORTED_SCHEME')
    return parsed.scheme + '://' + parsed.netloc


class _DataBlob(ctypes.Structure):
    _fields_ = [('cbData', wintypes.DWORD), ('pbData', ctypes.POINTER(ctypes.c_char))]


def dpapi_protect(secret_text):
    raw = secret_text.encode('utf-8')
    in_blob = _DataBlob(len(raw), ctypes.create_string_buffer(raw, len(raw)))
    out_blob = _DataBlob()
    crypt32 = ctypes.windll.crypt32
    kernel32 = ctypes.windll.kernel32
    if not crypt32.CryptProtectData(ctypes.byref(in_blob), 'DondeMoninCloudSync', None, None, None, 0x01, ctypes.byref(out_blob)):
        raise OSError('DPAPI_PROTECT_FAILED')
    try:
        data = ctypes.string_at(out_blob.pbData, out_blob.cbData)
        return base64.b64encode(data).decode('ascii')
    finally:
        kernel32.LocalFree(out_blob.pbData)


def dpapi_unprotect(b64_text):
    raw = base64.b64decode(b64_text.encode('ascii'))
    in_blob = _DataBlob(len(raw), ctypes.create_string_buffer(raw, len(raw)))
    out_blob = _DataBlob()
    crypt32 = ctypes.windll.crypt32
    kernel32 = ctypes.windll.kernel32
    if not crypt32.CryptUnprotectData(ctypes.byref(in_blob), None, None, None, None, 0x01, ctypes.byref(out_blob)):
        raise OSError('DPAPI_UNPROTECT_FAILED')
    try:
        return ctypes.string_at(out_blob.pbData, out_blob.cbData).decode('utf-8')
    finally:
        kernel32.LocalFree(out_blob.pbData)


class _NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


def http_json(base_url, path, method='GET', token=None, data=None, extra_headers=None, cafile=None, timeout=12):
    base = validate_remote_url(base_url)
    headers = {'Accept': 'application/json', 'User-Agent': 'DondeMoninSync/0.9.2'}
    if token:
        headers['Authorization'] = 'Bearer ' + token
    if extra_headers:
        headers.update(extra_headers)
    body = None
    if data is not None:
        body = json.dumps(data).encode('utf-8')
        headers['Content-Type'] = 'application/json'
    req = Request(base + path, data=body, method=method, headers=headers)
    handlers = [_NoRedirect()]
    if base.startswith('https://'):
        ctx = ssl.create_default_context(cafile=str(cafile) if cafile else None)
        ctx.minimum_version = ssl.TLSVersion.TLSv1_2
        handlers.append(HTTPSHandler(context=ctx))
    with build_opener(*handlers).open(req, timeout=timeout) as resp:
        raw = resp.read(4 * 1024 * 1024 + 1)
        if len(raw) > 4 * 1024 * 1024:
            raise ValueError('RESPONSE_TOO_LARGE')
        return json.loads(raw.decode('utf-8'))


def fetch_admin_salt(base_url, cafile=None, timeout=12):
    base = validate_remote_url(base_url)
    req = Request(base + '/', method='GET', headers={'User-Agent': 'DondeMoninSync/0.9.2'})
    handlers = [_NoRedirect()]
    if base.startswith('https://'):
        ctx = ssl.create_default_context(cafile=str(cafile) if cafile else None)
        ctx.minimum_version = ssl.TLSVersion.TLSv1_2
        handlers.append(HTTPSHandler(context=ctx))
    with build_opener(*handlers).open(req, timeout=timeout) as resp:
        html = resp.read(256 * 1024).decode('utf-8', errors='replace')
    m = re.search(r"Uint8Array\.from\('([0-9a-f]{32})'\.match", html)
    if not m:
        raise ValueError('ADMIN_SALT_NOT_FOUND')
    return m.group(1)


def derive_admin_token(password, salt_hex):
    return hashlib.pbkdf2_hmac('sha256', password.encode('utf-8'), bytes.fromhex(salt_hex), 100000).hex()


@contextmanager
def open_pos_db(profile_dir):
    db_path = inside(Path(profile_dir) / 'alfa01.sqlite')
    if not db_path.is_file():
        raise FileNotFoundError('Base local alfa01.sqlite no encontrada en el perfil')
    db = sqlite3.connect(str(db_path), timeout=5, isolation_level=None)
    db.row_factory = sqlite3.Row
    db.execute('PRAGMA foreign_keys=ON')
    db.execute('PRAGMA busy_timeout=5000')
    try:
        yield db
    finally:
        db.close()


def read_local_identity(profile_dir):
    with open_pos_db(profile_dir) as db:
        row = db.execute('SELECT device_id, truck_id, label FROM sync_installation WHERE id=1').fetchone()
        if not row:
            raise ValueError('SYNC_NOT_ENABLED_IN_PROFILE')
        return {'device_id': row['device_id'], 'truck_id': row['truck_id'], 'label': row['label']}


def config_path(profile_dir):
    return inside(Path(profile_dir) / 'cloud_sync.dpapi.json')


def save_cloud_config(profile_dir, base_url, identity, device_token):
    base = validate_remote_url(base_url)
    cfg = {
        'version': 1,
        'url': base,
        'label': identity['label'],
        'truck_id': identity['truck_id'],
        'device_id': identity['device_id'],
        'token_dpapi_b64': dpapi_protect(device_token),
        'configured_utc': utc_now()
    }
    dest = config_path(profile_dir)
    tmp = inside(str(dest) + '.' + uuid.uuid4().hex + '.tmp')
    tmp.write_text(json.dumps(cfg, indent=2), encoding='utf-8')
    tmp.replace(dest)
    return dest


def load_cloud_config(profile_dir):
    dest = config_path(profile_dir)
    if not dest.is_file():
        raise FileNotFoundError('Perfil no enrolado en la nube (falta cloud_sync.dpapi.json)')
    cfg = json.loads(dest.read_text(encoding='utf-8'))
    if cfg.get('version') != 1 or not cfg.get('token_dpapi_b64'):
        raise ValueError('INVALID_CLOUD_CONFIG')
    cfg['url'] = validate_remote_url(cfg['url'])
    cfg['token'] = dpapi_unprotect(cfg['token_dpapi_b64'])
    return cfg


def bootstrap_remote(base_url, bootstrap_secret, admin_password, cafile=None):
    if len(bootstrap_secret) < 20 or len(admin_password) < 20 or len(admin_password) > 128:
        raise ValueError('PASSWORD_POLICY')
    return http_json(
        base_url, '/api/admin/bootstrap', method='POST',
        data={'password': admin_password},
        extra_headers={'X-Bootstrap-Secret': bootstrap_secret},
        cafile=cafile
    )


def enroll_profile(base_url, profile_dir, admin_password, display_name=None, cafile=None):
    identity = read_local_identity(profile_dir)
    salt = fetch_admin_salt(base_url, cafile=cafile)
    admin_token = derive_admin_token(admin_password, salt)
    payload = {
        'code': identity['label'],
        'display_name': display_name or identity['label'],
        'truck_id': identity['truck_id'],
        'device_id': identity['device_id']
    }
    reply = http_json(base_url, '/api/locations/register', method='POST', token=admin_token, data=payload, cafile=cafile)
    device_token = reply.get('device_token')
    if not device_token:
        # Local ya existia: rotar credencial para emitir nuevo token DPAPI para este equipo
        rot = http_json(
            base_url, '/api/credentials/manage', method='POST',
            token=admin_token, data={'subject': identity['label'], 'action': 'rotate'},
            cafile=cafile
        )
        device_token = rot['device_token']
    dest = save_cloud_config(profile_dir, base_url, identity, device_token)
    return {'ok': True, 'config': str(dest), 'label': identity['label'], 'url': validate_remote_url(base_url)}


def sync_once(profile_dir, limit=50, cafile=None):
    cfg = load_cloud_config(profile_dir)
    identity = read_local_identity(profile_dir)
    if cfg['truck_id'] != identity['truck_id'] or cfg['device_id'] != identity['device_id']:
        raise ValueError('CLOUD_CONFIG_IDENTITY_MISMATCH')

    base = cfg['url']
    token = cfg['token']
    sent = 0
    errors = 0

    with open_pos_db(profile_dir) as db:
        rows = db.execute(
            "SELECT * FROM sync_outbox WHERE state='PENDING' AND (next_attempt_utc IS NULL OR CAST(next_attempt_utc AS REAL)<=?) ORDER BY sequence LIMIT ?",
            (time.time(), limit)
        ).fetchall()

    for row in rows:
        event = {k: row[k] for k in FIELDS}
        try:
            reply = http_json(base, '/api/event', method='POST', token=token, data=event, cafile=cafile)
            if reply.get('event_id') != row['event_id'] or reply.get('payload_hash') != row['payload_hash']:
                raise ValueError('ACK_MISMATCH')
            receipt = reply.get('receipt', '')
            if str(uuid.UUID(receipt)) != receipt or uuid.UUID(receipt).int == 0:
                raise ValueError('ACK_RECEIPT')
            with open_pos_db(profile_dir) as db:
                db.execute(
                    "UPDATE sync_outbox SET state='ACKNOWLEDGED', acknowledged_utc=?, central_receipt=?, last_error_code=NULL WHERE event_id=?",
                    (utc_now(), receipt, row['event_id'])
                )
            sent += 1
        except (HTTPError, URLError, OSError, ValueError, KeyError) as err:
            errors += 1
            is_http = isinstance(err, HTTPError)
            review = is_http and err.code in (400, 401, 403, 409)
            state = 'AUTH_REQUIRED' if (is_http and err.code in (401, 403)) else ('FAILED_REVIEW' if review else 'PENDING')
            code = 'REVIEW_REQUIRED' if review else 'TRANSPORT_OR_ACK'
            delay = min(30, 2 ** min(row['attempts'] + 1, 5)) + secrets.randbelow(1000) / 1000
            with open_pos_db(profile_dir) as db:
                db.execute(
                    "UPDATE sync_outbox SET state=?, attempts=attempts+1, next_attempt_utc=?, last_error_code=? WHERE event_id=? AND state='PENDING'",
                    (state, str(time.time() + delay), code, row['event_id'])
                )
            break

    with open_pos_db(profile_dir) as db:
        db.execute('BEGIN')
        pending = db.execute("SELECT count(*) FROM sync_outbox WHERE state!='ACKNOWLEDGED'").fetchone()[0]
        failed = db.execute("SELECT count(*) FROM sync_outbox WHERE state IN ('FAILED_REVIEW','AUTH_REQUIRED')").fetchone()[0]
        highwater = db.execute('SELECT coalesce(max(sequence),0) FROM sync_outbox').fetchone()[0]
        has_voids = db.execute("SELECT count(*) FROM sqlite_master WHERE type='table' AND name='sale_voids'").fetchone()[0] > 0
        if has_voids:
            sales_total, sales_count = db.execute('SELECT coalesce(sum(total),0), count(*) FROM sales WHERE id NOT IN (SELECT sale_id FROM sale_voids)').fetchone()
        else:
            sales_total, sales_count = db.execute('SELECT coalesce(sum(total),0), count(*) FROM sales').fetchone()
        db.execute('COMMIT')

    status_ok = False
    try:
        http_json(
            base, '/api/status', method='POST', token=token,
            data={'pending': pending, 'failed': failed, 'highwater': highwater, 'sales_total': sales_total, 'sales_count': sales_count},
            cafile=cafile
        )
        status_ok = True
    except (HTTPError, URLError, OSError, ValueError):
        pass

    return {
        'ok': errors == 0 and status_ok,
        'label': identity['label'],
        'sent': sent,
        'pending': pending,
        'failed': failed,
        'status_reported': status_ok,
        'utc': utc_now()
    }


def _safe_print(text):
    if sys.stdout is not None:
        try:
            print(text, flush=True)
        except Exception:
            pass


def _append_watch_log(profile_dir, entry):
    try:
        log_dir = inside(Path(profile_dir) / 'Logs')
        log_dir.mkdir(parents=True, exist_ok=True)
        log_file = inside(log_dir / 'cloud_sync.log')
        if log_file.is_file() and log_file.stat().st_size > 262144:
            backup = inside(log_dir / 'cloud_sync.prev.log')
            if backup.is_file():
                backup.unlink()
            log_file.replace(backup)
        with log_file.open('a', encoding='utf-8') as fh:
            fh.write(json.dumps(entry, ensure_ascii=False) + '\n')
    except Exception:
        pass


def _acquire_watch_mutex(profile_dir):
    # Evita duplicar vigilantes sobre el mismo perfil cuando corre la tarea al inicio y al abrir el POS.
    digest = hashlib.sha256(str(Path(profile_dir).resolve()).lower().encode('utf-8')).hexdigest()[:24]
    kernel = ctypes.WinDLL('kernel32', use_last_error=True)
    kernel.CreateMutexW.argtypes = [wintypes.LPVOID, wintypes.BOOL, wintypes.LPCWSTR]
    kernel.CreateMutexW.restype = wintypes.HANDLE
    handle = kernel.CreateMutexW(None, False, f'Local\\DondeMoninWatch_{digest}')
    err = ctypes.get_last_error()
    if not handle:
        return None
    if err == 183:  # ERROR_ALREADY_EXISTS
        kernel.CloseHandle(handle)
        return None
    return handle


def main():
    p = argparse.ArgumentParser(description='Agente HTTPS de sincronizacion DONDE MONIN -> Cloudflare Workers + D1')
    sub = p.add_subparsers(dest='cmd', required=True)

    pb = sub.add_parser('bootstrap')
    pb.add_argument('--url', required=True)
    pb.add_argument('--cafile', default=None)

    pe = sub.add_parser('enrolar')
    pe.add_argument('--url', required=True)
    pe.add_argument('--profile', required=True)
    pe.add_argument('--display-name', default=None)
    pe.add_argument('--cafile', default=None)

    ps = sub.add_parser('sincronizar')
    ps.add_argument('--profile', required=True)
    ps.add_argument('--limit', type=int, default=50)
    ps.add_argument('--cafile', default=None)

    pw = sub.add_parser('vigilar')
    pw.add_argument('--profile', required=True)
    pw.add_argument('--interval', type=int, default=15)
    pw.add_argument('--cafile', default=None)

    args = p.parse_args()
    if args.cmd == 'bootstrap':
        bsec = getpass.getpass('BOOTSTRAP_SECRET de Cloudflare (min 20 caracteres): ')
        pwd1 = getpass.getpass('Clave ADMIN nueva para el panel (20-128 caracteres): ')
        pwd2 = getpass.getpass('Repetir clave ADMIN: ')
        if pwd1 != pwd2:
            raise ValueError('PASSWORD_MISMATCH')
        res = bootstrap_remote(args.url, bsec, pwd1, cafile=args.cafile)
        print(json.dumps(res, ensure_ascii=False))
    elif args.cmd == 'enrolar':
        pwd = getpass.getpass('Clave ADMIN del panel web: ')
        res = enroll_profile(args.url, args.profile, pwd, display_name=args.display_name, cafile=args.cafile)
        print(json.dumps(res, ensure_ascii=False))
    elif args.cmd == 'sincronizar':
        res = sync_once(args.profile, limit=args.limit, cafile=args.cafile)
        print(json.dumps(res, ensure_ascii=False))
        return 0 if res['ok'] else 2
    elif args.cmd == 'vigilar':
        mutex = _acquire_watch_mutex(args.profile)
        if not mutex:
            _safe_print(json.dumps({'ok': True, 'already_running': True, 'utc': utc_now()}, ensure_ascii=False))
            return 0
        interval = max(5, min(300, args.interval))
        _safe_print(f'Vigilando outbox local cada {interval}s (Ctrl+C para detener; POS opera 100% offline si no hay red)...')
        _append_watch_log(args.profile, {'event': 'WATCH_START', 'interval': interval, 'utc': utc_now()})
        last_ok = None
        while True:
            try:
                res = sync_once(args.profile, cafile=args.cafile)
                _safe_print(json.dumps(res, ensure_ascii=False))
                if res.get('sent', 0) > 0 or res.get('ok') != last_ok:
                    _append_watch_log(args.profile, res)
                    last_ok = res.get('ok')
            except Exception as err:
                err_obj = {'ok': False, 'error': type(err).__name__, 'utc': utc_now()}
                _safe_print(json.dumps(err_obj))
                if last_ok is not False:
                    _append_watch_log(args.profile, err_obj)
                    last_ok = False
            time.sleep(interval)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
