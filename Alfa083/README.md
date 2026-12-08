# DONDE MONIN — ALFA 0.8.3 de laboratorio

Versión independiente sobre las fuentes de 0.8.2. Datos exclusivamente ficticios. No apta para producción ni para determinar el F29. No abrir perfiles de versiones anteriores.

Desde la raíz del proyecto:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\Ejecutar.ps1 -Perfil DemoMarco
```

F9 abre IVA mensual; F7 abre Reportes. Ejecutables en `Entrega/0.8.3-laboratorio`. Requiere Windows con el Framework existente y winsqlite3, sin instalar dependencias. La central usa Python estándar existente. No se certifica macOS, Brave ni otros equipos sin pruebas reales.

Pruebas reproducibles (crean carpetas nuevas; no reutilizar laboratorios históricos):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\ProbarSincronizacion.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\ProbarAperturaUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\ProbarIVAMensual.ps1
```

La última prueba genera tres locales nuevos con cuatro tratamientos tributarios y consulta la API real autenticada. El nombre de su laboratorio se imprime al finalizar. Para abrir su panel:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\IniciarIntegracion.ps1 -Laboratorio NOMBRE_IMPRESO
```

El comando `session` ofrece acceso administrativo temporal de laboratorio. No copiar credenciales a informes. Mantener abierta esa consola; servidor restringido a loopback. El panel consulta registros recibidos, con actualización manual y cada 30 segundos mientras esté visible y autorizado. No hay sincronización remota ni conexión al SII. No compartir carpetas `Laboratorios` ni `Perfiles`.

Ver [manual](../Documentacion/ALFA083_MANUAL_DON_MARCO.md), [criterios tributarios y compras](../Documentacion/ALFA083_IVA_Y_COMPRAS.md), [entrega y pruebas](../Documentacion/ALFA083_ENTREGA_Y_PRUEBAS.md) y [continuidad](../Documentacion/CONTINUIDAD_ALFA083.md).
