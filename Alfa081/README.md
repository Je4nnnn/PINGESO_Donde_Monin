# DONDE MONIN — ALFA 0.8.1 de laboratorio

Continuación independiente de ALFA 0.8.0. Solo datos ficticios, sin conexión con Eleventa ni servicios externos. No apto para cobrar ni desplegar en internet.

## Qué se transmite realmente

| Entidad | Implementado en 0.8.1 |
|---|---|
| Ventas | Confirmadas, líneas/precios/clasificación/tasa congelados; pagos efectivo/tarjeta/transferencia cuando existen. Ventas v1 sin pago quedan sin especificar, nunca como efectivo supuesto. |
| Inventario | INIT, IN, OUT, ADJUST y descuentos SALE, por UUID de local/producto. Saldo central solo verificado si cadena completa concilia. No se suman existencias de carros distintos. |
| Caja | Aperturas, entradas/salidas, cierres/cortes y desglose del turno, separados por local. Conciliación con ventas y pagos recibidos. |
| Productos/precios | Snapshot inicial explícito y altas/ediciones/importaciones que pasan por ProductCatalog.Insert/Save. Identidad y revisión de cada origen; consulta, sin catálogo global impuesto. |
| IVA | Snapshot histórico de venta, afecta/exenta/sin clasificar y tasa. Estimado según regla existente, no impuesto a pagar ni documento tributario. |
| Pendiente | Descarga/aplicación remota, catálogo global compartido, ajustes de stock remotos, preferencias/periféricos, usuarios/credenciales locales, reglas de mínimos/seguimiento y política de stock. |

El panel central consulta información recibida. No escribe ni modifica los POS. No existe sincronización bidireccional.

## Herramientas ya presentes

POS C# WinForms/x86, Framework 4.8.1 y winsqlite3 de Windows. Servicio/simulación con Python 3.14 estándar existente, sin paquetes. Node existente se utiliza solamente para verificar JavaScript/WebCrypto; no es requisito de operación. No se instaló nada. Otros equipos/versiones de runtime requieren validación; copiar la raíz completa del proyecto, sin depender de la ruta de este PC.

## Demostración paso a paso

Desde una consola PowerShell normal, en la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa081\Scripts\ProbarSincronizacion.ps1
```

Crea un laboratorio NUEVO `Alfa081/Laboratorios/I_fecha_uuid`, ejecuta el driver C#, interrupciones de POS, servidor HTTP local, desconexión, duplicados, desorden, concurrencia y seguridad. Conserva bases/resultados y termina sus servidores al finalizar. No reutiliza carpetas existentes. Imprime LABORATORIO y EVIDENCIA. El resultado normal tiene 18 ventas y 87 eventos ficticios, no operaciones comerciales.

Para probarlo manualmente, usar el nombre exacto generado, sin ruta:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa081\Scripts\IniciarIntegracion.ps1 -Laboratorio I_fecha_uuid
```

Solicita dos veces una clave ADMIN nueva de 20–128 caracteres, oculta y no persistida. No reutilice una clave personal ni la escriba como argumento. API y worker se ejecutan en esa consola. Abra `http://127.0.0.1:18080` en un navegador moderno del mismo PC, ingrese la clave y pulse Consultar. La sesión ADMIN vence a los 15 minutos; para renovarla termine esta consola con Ctrl+C y vuelva a iniciarla. Los tokens de instalaciones duran como máximo 24 horas y se renuevan al iniciar una sesión. Ninguna expiración impide vender localmente.

En otra consola:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa081\Scripts\IniciarFoodTruck.ps1 -Laboratorio I_fecha_uuid -Local FoodTruck01
```

Repetir para FoodTruck02 y FoodTruck03. Cada POS abre su SQLite independiente y su propio bloqueo de instancia. La simulación termina los turnos iniciales con corte; abra un turno nuevo en cada local si desea registrar nuevos pagos de caja. Los precios actuales del catálogo difieren deliberadamente de ventas históricas para probar su conservación. El panel se actualiza con el botón Actualizar consulta, no automáticamente.

Para demostrar operación offline: cierre con Ctrl+C únicamente la consola de integración; mantenga los POS y registre operaciones ficticias. Reinicie la integración y consulte pendientes/recibos. No borre ni edite SQLite/journals/outbox. `FAILED_REVIEW` no se reintenta automáticamente. `AUTH_REQUIRED` se reanuda solo para instalaciones activas al iniciar nueva sesión; la revocación se conserva.

Las pruebas de seguridad pueden dejar una instalación explícitamente reinscrita y con credencial vencida al terminar. IniciarIntegracion genera la nueva credencial de sesión para instalaciones activas. Si está revocada, la decisión de reinscribir es manual:

```powershell
python -B .\Alfa081\Integracion\lab.py revoke .\Alfa081\Laboratorios\I_fecha_uuid --subject FoodTruck03
python -B .\Alfa081\Integracion\lab.py enroll .\Alfa081\Laboratorios\I_fecha_uuid --subject FoodTruck03
```

`enroll` invalida cualquier token anterior y exige iniciar otra sesión para obtener uno nuevo. Son herramientas locales para el propietario del laboratorio, no endpoints remotos ni una frontera contra quien controla los archivos.

El ejecutable normal `Alfa081/IniciarLaboratorio.cmd` usa `Alfa081/Perfiles/Ficticio` y NO habilita sincronización automáticamente. Nunca abre bases de versiones anteriores. Los laboratorios de la puerta inicial copiada de 0.8 tienen otro esquema: conservarlos, no abrirlos con el POS final 0.8.1. No hay migración automática de históricos.

## Pruebas y archivos

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa081\Scripts\Probar.ps1
```

Genera build único y ejecuta las trece suites heredadas más SyncIntegrityTests. No reemplaza la entrega automáticamente. `ProbarSincronizacion.ps1 -Build RUTA_BUILD` prueba ese driver. `Integracion/test_legacy_transport.py` permite verificar el contrato v1 usando el binario 0.8 original sobre carpetas nuevas dentro de Alfa081; su uso está registrado en el informe. `test_lab08_referencia.py` y `tools/SyncLab08_Referencia.cs` son referencias de la puerta anterior, no el runner del contrato 0.8.1.

Entrega C#: `Alfa081/Entrega/0.8.1-laboratorio`; servicio/panel: `Alfa081/Integracion`; datos: `Alfa081/Laboratorios` y `Alfa081/Perfiles`; evidencias únicas en `Evidencias`. Conservar todo dentro de la raíz copiada. Fuentes seleccionadas en `Alfa081/Versionado`, Git local sin remotos ni datos; ejecutar GuardarVersionLocal para un snapshot nuevo después de cambios autorizados. Revisar siempre los archivos antes de compartirlos.

El acceso es exclusivamente loopback. **No se ha verificado macOS/Safari ni tres equipos físicos.** No abrir puertos, túneles ni cambiar firewall para convertir esta prueba en servicio remoto. Los informes nuevos de arquitectura, seguridad, entrega y continuidad están en Documentacion con prefijo ALFA081.
