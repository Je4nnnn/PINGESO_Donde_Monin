"""Copia de recuperacion local: origen ro, nunca migrar/escribir el laboratorio original."""
import argparse
import ctypes
from ctypes import wintypes
import hashlib
import json
from pathlib import Path
import shutil
import sqlite3
import uuid
from contextlib import ExitStack

ROOT=Path(__file__).resolve().parents[2]
LABELS=('FoodTruck01','FoodTruck02','FoodTruck03')
JOURNALS=('pendiente.json','confirmada-*.json','caja-pendiente.json','caja-confirmada-*.json','stock-pendiente.json','stock-ok-*.json')


def journals(folder):
    return sorted({p for pattern in JOURNALS for p in folder.glob(pattern)})


class ReadLease:
    def __init__(self,path):
        kernel=ctypes.WinDLL('kernel32',use_last_error=True)
        kernel.CreateFileW.argtypes=[wintypes.LPCWSTR,wintypes.DWORD,wintypes.DWORD,ctypes.c_void_p,wintypes.DWORD,wintypes.DWORD,wintypes.HANDLE]
        kernel.CreateFileW.restype=wintypes.HANDLE
        kernel.CloseHandle.argtypes=[wintypes.HANDLE];self.kernel=kernel;self.handle=None
        if path.exists():
            # OPEN_EXISTING + GENERIC_READ. No crear ni escribir lock del original.
            h=kernel.CreateFileW(str(path),0x80000000,1,None,3,0,None)
            if h==ctypes.c_void_p(-1).value:raise RuntimeError('ORIGEN_OCUPADO_CIERRE_POS_MANUALMENTE')
            self.handle=h
    def __enter__(self):return self
    def __exit__(self,*unused):
        if self.handle is not None:self.kernel.CloseHandle(self.handle)


def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()


def copy_lab(name):
    if not name.startswith('I_') or any(c not in 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-' for c in name):raise ValueError('NOMBRE_INVALIDO')
    source=(ROOT/'Alfa081/Laboratorios'/name).resolve();source.relative_to(ROOT/'Alfa081/Laboratorios')
    if not (source/'expected.tsv').is_file():raise ValueError('NO_ES_LABORATORIO_GENERADO')
    dest=ROOT/'Alfa083/Laboratorios'/('C_'+uuid.uuid4().hex)
    with ExitStack() as stack:
        for label in LABELS:
            (source/label).resolve().relative_to(source)
            lock=source/label/'instancia.lock';lock.resolve().relative_to(source)
            stack.enter_context(ReadLease(lock))
        sources={}
        for label in LABELS:
            path=source/label/'alfa01.sqlite'
            path.resolve().relative_to(source)
            db=sqlite3.connect(path.as_uri()+'?mode=ro',uri=True);stack.callback(db.close)
            db.execute('PRAGMA query_only=ON')
            if db.execute('PRAGMA quick_check').fetchone()[0]!='ok':raise ValueError('ORIGEN_NO_INTEGRO')
            if db.execute('SELECT count(*) FROM admin_users').fetchone()[0]!=0:raise ValueError('NO_COPIAR_PERFIL_CON_CREDENCIALES')
            identity=db.execute('SELECT label FROM sync_installation').fetchone()
            if not identity or identity[0]!=label:raise ValueError('IDENTIDAD_INCONSISTENTE')
            sources[label]=db
        watched=[source/label/'alfa01.sqlite' for label in LABELS]+[p for label in LABELS for p in journals(source/label)]
        for p in watched:p.resolve().relative_to(source)
        before={str(p.relative_to(source)):sha(p) for p in watched}
        dest.mkdir(parents=True,exist_ok=False)
        for label,db in sources.items():
            folder=dest/label;folder.mkdir()
            target=sqlite3.connect(folder/'alfa01.sqlite')
            try:
                db.backup(target)
                # Solo estados de transporte de LA COPIA: central nuevo reingiere los UUID originales.
                target.execute("UPDATE sync_outbox SET state='PENDING',attempts=0,next_attempt_utc=NULL,last_error_code=NULL,acknowledged_utc=NULL,central_receipt=NULL")
                target.commit()
                if target.execute('PRAGMA integrity_check').fetchone()[0]!='ok':raise ValueError('COPIA_NO_INTEGRA')
            finally:target.close()
            for p in journals(source/label):shutil.copyfile(p,folder/p.name)
            marker=source/label/'perfil-inicializado.txt'
            if marker.exists():
                marker.resolve().relative_to(source);shutil.copyfile(marker,folder/marker.name)
        after={str(p.relative_to(source)):sha(p) for p in watched}
        after_paths={str(p.relative_to(source)) for label in LABELS for p in [source/label/'alfa01.sqlite']+journals(source/label)}
        if before!=after or set(before)!=after_paths:raise RuntimeError('ORIGEN_CAMBIO_COPIA_NO_APROBADA_CONSERVADA')
        manifest={'origin':name,'copy':dest.name,'source_hashes_before':before,'source_hashes_after':after,'source_changed':False,'central_copied':False,'credentials_copied':False,'copied_transport_requeued':True,'use':'FICTICIO_RECUPERACION_LOCAL'}
        (dest/'copia_solo_lectura.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
    from lab import provision
    provision(dest)
    print('COPIA='+dest.name)
    return dest


if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('laboratorio');args=p.parse_args()
    try:copy_lab(args.laboratorio)
    except (OSError,ValueError,RuntimeError,sqlite3.Error) as error:
        # Solo codigos propios y tipo; no texto SQLite, contrasenas ni datos del perfil.
        print('COPIA_NO_CONFIRMADA '+(str(error) if type(error) in (ValueError,RuntimeError) else type(error).__name__))
        raise SystemExit(1)
