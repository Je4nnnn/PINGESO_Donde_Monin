# Estructura tecnica observada

Solo se enumeraron archivos .exe/.dll/.pdf/.chm del primer nivel, leyendo nombres y VersionInfo. No se recorrio contenido comercial ni subcarpetas.

| Archivo o grupo | Version publica | Interpretacion limitada |
|---|---|---|
| Abarrotes.exe | 5.0.29.18 | Ejecutable principal identificado |
| ConfiguraFirewall.exe, eleventa911.exe, RespaldoAutomatico.exe | 5.0.29.18 | Utilidades distribuidas, no ejecutadas |
| RestaurarAnterior.exe | Sin version | Utilidad por nombre, funcion no verificada |
| CSDispatcher.exe | 5.2.1.0 | CodeSite segun ProductName |
| DrHouse.exe | 1.0.0.0 | Funcion no verificada |
| fbclient.dll, gds32.dll, ib_util.dll | WI-V2.0.3.12981 | Metadatos Firebird SQL Server; no prueba motor activo |
| libeay32.dll, ssleay32.dll | 1.0.2s | The OpenSSL Toolkit; uso efectivo no verificado |
| PSFTP.EXE | Release 0.67 | PuTTY suite, no ejecutado |
| quricol32.dll | 2,0,0,0 | Biblioteca QR segun ProductName |
| IssSurvey.dll / psvince.dll | 1.0.1 / 1.0.0.0 | Bibliotecas auxiliares |
| unins000.exe / wyUpdate.exe | 51.1052.0.0 / 2.6.18.4 | Desinstalador / actualizador por metadatos, no ejecutados |

No aparecieron PDF/CHM en este primer nivel. No se afirma que no existan manuales en otros lugares. No se copiaron archivos propietarios al proyecto. Estructura completa y dependencias cargadas quedan pendientes; no son necesarias para implementar nuestro dominio original.
