"""Sonda DPAPI CurrentUser: solo datos aleatorios de prueba en memoria, sin secretos operativos."""
import ctypes
import json
import secrets


class Blob(ctypes.Structure):
    _fields_=[('cbData',ctypes.c_ulong),('pbData',ctypes.POINTER(ctypes.c_ubyte))]


def probe():
    data=secrets.token_bytes(32)
    memory=ctypes.create_string_buffer(data)
    source=Blob(len(data),ctypes.cast(memory,ctypes.POINTER(ctypes.c_ubyte)))
    protected=Blob();plain=Blob()
    crypt=ctypes.WinDLL('crypt32',use_last_error=True)
    kernel=ctypes.WinDLL('kernel32',use_last_error=True)
    kernel.LocalFree.argtypes=[ctypes.c_void_p]
    for name in ('CryptProtectData','CryptUnprotectData'):
        fn=getattr(crypt,name)
        fn.argtypes=[ctypes.POINTER(Blob),ctypes.c_void_p,ctypes.c_void_p,ctypes.c_void_p,ctypes.c_void_p,ctypes.c_ulong,ctypes.POINTER(Blob)]
        fn.restype=ctypes.c_int
    result={'scope':'CurrentUser','ui_forbidden':True,'persisted_secret':False}
    try:
        ctypes.set_last_error(0)
        ok=crypt.CryptProtectData(ctypes.byref(source),None,None,None,None,1,ctypes.byref(protected))
        result.update(protect_ok=bool(ok),protect_win32_error=0 if ok else ctypes.get_last_error())
        if ok:
            ctypes.set_last_error(0)
            success=crypt.CryptUnprotectData(ctypes.byref(protected),None,None,None,None,1,ctypes.byref(plain))
            result.update(unprotect_ok=bool(success),unprotect_win32_error=0 if success else ctypes.get_last_error(),roundtrip_equal=bool(success) and ctypes.string_at(plain.pbData,plain.cbData)==data)
        return result
    finally:
        if protected.pbData: kernel.LocalFree(protected.pbData)
        if plain.pbData:
            ctypes.memset(plain.pbData,0,plain.cbData);kernel.LocalFree(plain.pbData)
        ctypes.memset(memory,0,len(data))


if __name__=='__main__':
    print(json.dumps(probe(),indent=2))
