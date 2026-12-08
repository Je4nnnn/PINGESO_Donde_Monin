# DONDE MONIN — ALFA 0.8.4 de laboratorio

Versión independiente sobre las fuentes de 0.8.3, conservando `Alfa083` intacta. Incorpora **cardinalidad variable de locales (`LOC-03` / `LOC-04`)**, registro dinámico central con estado de negocio separado de sincronización y credenciales, e inclusión configurable de locales inactivos. Datos exclusivamente ficticios. No apta para producción ni para determinar el F29. No abrir perfiles o bases de versiones anteriores (`sync_schema` v3 / `central.sqlite` schema 3).

Desde la raíz del proyecto:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\Ejecutar.ps1 -Perfil DemoMarco
```

F9 abre IVA mensual; F7 abre Reportes. Ejecutables en `Alfa084\Entrega\0.8.4-laboratorio`. Requiere Windows con `.NET Framework 4.8.1` existente y `winsqlite3`, sin instalar dependencias. La central usa Python estándar existente. No se certifica macOS, Brave ni otros equipos sin pruebas reales.

Pruebas reproducibles (ejecutar secuencialmente; crean carpetas nuevas sin reutilizar laboratorios históricos):

```powershell
node .\Alfa084\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\ProbarSincronizacion.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\ProbarAperturaUI.ps1
```

Abrir un POS de laboratorio para **cualquier código de local registrado** (sin recompilar el POS):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\IniciarFoodTruck.ps1 -Laboratorio NOMBRE_IMPRESO -Local CarroNorte
```

Abrir panel administrativo loopback (`http://127.0.0.1:18080`):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa084\Scripts\IniciarIntegracion.ps1 -Laboratorio NOMBRE_IMPRESO
```

Comandos CLI administrativos de locales en `Alfa084\Integracion\lab.py` (sin remotos ni datos reales):

```powershell
python -B .\Alfa084\Integracion\lab.py register-local .\Alfa084\Laboratorios\NOMBRE_IMPRESO --code CarroPlaya --name "Food Truck Playa"
python -B .\Alfa084\Integracion\lab.py set-location-status .\Alfa084\Laboratorios\NOMBRE_IMPRESO --code CarroSur --status INACTIVE
```

El comando `session` ofrece acceso administrativo temporal de laboratorio. No copiar credenciales a informes. Mantener abierta esa consola; servidor restringido a loopback. No hay sincronización remota ni conexión al SII. No compartir carpetas `Laboratorios` ni `Perfiles`.

Ver [entrega y pruebas](../Documentacion/ALFA084_ENTREGA_Y_PRUEBAS.md) y [continuidad](../Documentacion/CONTINUIDAD_ALFA084.md).
