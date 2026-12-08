# DONDE MONIN — ALFA 0.1 de laboratorio

Solo datos ficticios. **No apta para ventas reales ni sustitucion de Eleventa.** No hay conexion al POS comercial. Go descartado definitivamente; no se reutilizo. Prototipo y sus binarios anteriores permanecen intactos.

Decision previa, auditoria y alternativas: [ALFA01_DECISION_TECNOLOGICA](../Documentacion/ALFA01_DECISION_TECNOLOGICA.md). Plan/criterios: [ALFA01_CONFIABILIDAD_Y_ACEPTACION](../Documentacion/ALFA01_CONFIABILIDAD_Y_ACEPTACION.md). Resultados y pendientes: [ALFA01_RESULTADOS](../Documentacion/ALFA01_RESULTADOS.md).

## Implementado

Catalogo TEST-A/TEST-B/TEST-C; carrito ficticio; totales CLP enteros checked; venta y snapshots de lineas en una transaccion SQLite; UUID estable y fingerprint para reintentos; solicitud pendiente persistida antes de guardar; recuperacion tras reinicio; historial de ultimas 20 ventas; logs tecnicos; backup SQLite con manifiesto SHA256; restauracion a perfil nuevo. Una instancia por perfil. Datos, pruebas y logs solo dentro del proyecto.

WinForms es una eleccion **provisional para esta alfa**; Framework/SQLite del SO se probaron x86 en el PC Intel actual. Falta medir y validar el Lenovo C225, su SO/parches y proveedor. No se incluyo SQLite externo ni se instalo SDK/servicio/dependencia. La distribucion de produccion y el mantenimiento del adaptador nativo siguen pendientes.

El Release 533325 medido corresponde a **.NET Framework 4.8.1**, aunque el valor Version empiece por 4.8 y los informes historicos lo llamaran 4.8. Esta alfa exige 4.8.1 ya presente, declarada en App.config y comprobada por los scripts. No certifica un runtime 4.8 limpio ni instala una actualizacion. Ver [identificacion oficial por Release](https://learn.microsoft.com/en-us/dotnet/framework/install/how-to-determine-which-versions-are-installed).

## Ejecutar desde la raiz del proyecto

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\VerificarEntorno.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\Ejecutar.ps1 -Perfil Laboratorio
```

Ejecutar compila en una carpeta de build unica. El perfil Laboratorio se reutiliza para recuperar sus ventas ficticias; otro nombre crea otro perfil, no se usa silenciosamente como respaldo. Solo nombres alfanumericos, guion y guion bajo, maximo 40 caracteres. No necesita elevacion. Bypass afecta solo el proceso PowerShell.

Ventana: F2 agrega el producto seleccionado; F12 confirma la prueba. El carrito queda bloqueado mientras hay una solicitud pendiente. Ante error se conserva el UUID y se reintenta esa misma solicitud; no volver a ingresar otra venta para compensar un resultado desconocido. Al arrancar se muestran las ventas guardadas y cualquier solicitud pendiente. No se confirma automaticamente una venta pendiente al iniciar.

No todos los errores significan que la venta no exista: si el commit termino pero fallo la respuesta o el archivado, la solicitud se reconcilia al reintentar. Solo se muestra confirmacion de guardado tras commit o recuperacion de un recibo previo consistente. Una venta nueva con otro UUID es una operacion distinta: no se deduplican intenciones humanas por similitud de productos/importes.

El borrador del carrito antes del primer intento no persiste. Una solicitud pendiente no se descarta ni edita desde esta alfa; resolver/reintentar antes de otra venta. Si se pierde la base, se corrompe o cambia el esquema, la aplicacion bloquea el perfil y no hace fallback a memoria ni crea otra base sobre su historial. Conservar base, journal, solicitud y logs para diagnostico; no borrar archivos SQLite a mano.

## Respaldar y restaurar

El boton Respaldar crea un snapshot consistente y su archivo `.manifest.txt` dentro del perfil. Ambos deben conservarse juntos; SHA256 detecta alteraciones accidentales, no autentica frente a un atacante. Es una copia en el mismo disco: **no protege de averia fisica del disco**. Retencion/destino independiente y proteccion de datos de produccion no estan definidos.

Para restaurar **un backup propio de alfa**, con ruta real y nombre de perfil destino que todavia no exista:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\Restaurar.ps1 -Backup 'RUTA_DEL_BACKUP.sqlite' -PerfilDestino Recuperacion01
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\Ejecutar.ps1 -Perfil Recuperacion01
```

El comando valida manifiesto, esquema, integridad y sumas; copia solo a otro perfil dentro del proyecto y no reemplaza el activo. Un destino parcial fallido se conserva y debe revisarse; no se vuelve a usar silenciosamente. El snapshot contiene ventas confirmadas hasta su creacion, no cambios posteriores ni borradores. No usar bases/respaldos de Eleventa.

## Medir el Lenovo u otro equipo

Copiar la raiz del proyecto, conservar las evidencias y ejecutar manualmente en ese equipo, con sus herramientas existentes:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\MedirHardware.ps1
```

MedirHardware verifica dependencias, registra equipo/SO, mide 1000 commits ficticios y diez inicios de proceso con formulario invisible. No mide apariencia, pantalla realmente lista, teclado, arranque frio real ni corte electrico. Si falta compilador/runtime/SQLite, bloquear y documentar; no instalar por iniciativa propia. Las metas del documento de aceptacion siguen pendientes en el Lenovo real.

## Estructura y reversion

- `src/Domain`: dinero, productos/snapshots, solicitudes y contrato de ventas; sin UI o SQLite.
- `src/Application`: confirmacion/reconciliacion; depende de contratos y solicitud durable, no de WinForms.
- `src/Persistence`: esquema v1 y adaptador original a winsqlite3 del sistema, transacciones y lecturas.
- `src/Infrastructure`: rutas locales, lease de perfil, solicitud persistida y registro de errores sin payload.
- `src/Recovery`: Backup API, manifiesto y restauracion a destino nuevo; contrato IBackupService.
- `src/UI`: presentacion y composicion; confirmacion/respaldo en trabajador de fondo. Inicio e historial realizan lecturas acotadas sincronas, a medir en hardware destino.
- `tests`, `tools`, `Scripts`: fixtures, fallos controlados, verificacion, build y restauracion propios.
- `Builds`: salidas unicas regenerables y logs; `Perfiles`: datos ficticios persistentes independientes.

No existe servicio/agente/outbox de sincronizacion, red o panel Mac implementado. El futuro servicio debera integrarse mediante contratos y transacciones versionadas; no agregarlo a esta alfa. No se implementaron stock, caja, descuentos, edicion de productos, impuestos reales, pagos externos o documentos tributarios.

Para volver al estado anterior, dejar de ejecutar Alfa01 y conservar sus perfiles/evidencias. Scripts/tareas del prototipo previo no fueron sustituidos. No hay instalador, cambios globales, migracion comercial ni downgrade de esquema. Antes de cambiar esquema, crear revision y backup verificado; un binario antiguo no debe abrir una base de version nueva.
