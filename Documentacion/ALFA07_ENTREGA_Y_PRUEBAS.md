# ALFA 0.7 — Configuración y administración de laboratorio

15/11/2026. Se completó este incremento después de la puerta crítica de ALFA 0.6. Se mantienen C#, Windows Forms, SQLite local y navegación clásica. No se implementó ALFA 0.8 ni comunicación externa. Las dos entregas quedan independientes y recuperables.

## Ejecutar

Inicio exacto:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa07\IniciarLaboratorio.cmd`

Ejecutable:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa07\Entrega\0.7.0-laboratorio\DondeMonin.Alfa07.exe`

Assembly 0.7.0.0. Perfil Ficticio propio: tres productos demostrativos, cero ventas, sin turno/local/usuarios implícitos. Se comprobaron integridad y estado inicial de la entrega. No hay contraseña predeterminada. Mantener el proyecto completo; dependencias existentes Framework 4.8.1 y winsqlite3 x86. Sin instalaciones, servicios, Eleventa, Excel comercial o pruebas sobre datos reales.

**Solo laboratorio; no apto para producción, ventas reales, pagos bancarios ni documentos tributarios.**

## Qué funciona

Configuración integrada: nombre comercial aplicado a cabecera y persistente, CLP y zona Chile continental fijas, fecha/hora local informativa sin cambiar reloj de Windows, preferencia de turno requerido, plantillas de mínimo/política para nueva ficha de Inventario y carpeta inicial para seleccionar respaldos. La identificación UUID/etiqueta del food truck se vincula explícitamente en Inventario y se consulta en diagnóstico; no se puede cambiar para mezclar historiales. El nombre comercial es independiente de ese origen inmutable.

Operadores: alta inicial explícita de administrador, identificación/cierre de sesión y creación/modificación/desactivación de cuentas por administrador. ADMIN administra catálogo/importación, inventario, configuración, usuarios y respaldos/restauración; OPERATOR confirma ventas y operaciones de caja. Es una política básica de laboratorio pendiente de aceptación del cliente, no una matriz comercial definitiva. Consultas de ventas/IVA siguen disponibles como lectura local; no se promete un control completo de lectura ni protección frente al propietario del filesystem.

Antes del primer administrador el perfil permanece explícitamente en modo legado sin restricciones de cuenta, para compatibilidad de laboratorio. Tras el alta, los servicios exigen sesión para escrituras. No presentar ese modo inicial como sistema protegido listo para producción. No se habilitan cuentas automáticamente en perfiles anteriores.

Claves: PBKDF2-HMAC-SHA256, sal aleatoria de 32 bytes, resultado de 32 bytes e iteraciones almacenadas (120000 para cuentas nuevas). Sin texto plano, secretos embebidos ni autenticación remota. Campos de clave ocultos y borrados después del envío a la tarea. Cinco fallos válidos de login producen una espera de dos minutos; identificadores inválidos también cierran la sesión anterior. No hay recuperación por contraseña maestra. Último administrador activo no puede desactivarse o degradarse. Cambios de usuario incrementan revisión y revocan tickets anteriores.

Los permisos se comprueban en los servicios, dentro de la transacción de escritura para venta, caja, stock, catálogo/importación y cambios administrativos. Los botones no son la única barrera. Los tickets son de memoria, por perfil, sin sesión persistida entre procesos. La identidad que autorizó el commit se conserva para auditoría aunque se cierre sesión durante él. Las escrituras financieras auditadas comparten su transacción; un reintento no añade otra venta/movimiento.

Los cambios de preferencias usan revisión optimista y auditoría. Exigir turno se comprueba también en SaleStore para ventas nuevas; reintentos de ventas ya confirmadas retornan antes de aplicar la regla nueva. No se cambia esa preferencia con una venta pendiente del perfil. Moneda/zona incompatibles se rechazan para no reinterpretar históricos. Plantillas de inventario se usan para prellenar nueva vista; cuentas y movimientos existentes no se cambian por guardar una plantilla.

Diagnóstico: SQLite, origen local, CLP, hora convertida de Chile, interfaz de red disponible o no, y límites de plataforma/hardware. Disponibilidad de interfaz **no prueba internet**; no hay ping, HTTP, cloud ni sincronización. Lector de códigos, cajón e impresora son preparación informativa, sin comandos ni integración no probada. Este binario es WinForms/Windows; no se afirma ejecución nativa en macOS. DTO, lógica y adaptador SQLite permanecen separados de las vistas para futuros clientes.

Errores: consulta de registros locales existentes, con límite de tamaño/líneas y datos técnicos de etapa/tipo/HRESULT. No se registra el mensaje/payload de venta ni contraseñas. La prueba explícita introduce texto privado ficticio en una excepción y confirma que no aparece en el visor.

## Respaldos y restauración

La UI permite carpeta local o externa autorizada en disco fijo/extraíble. Se conserva Backup API nativa consistente, verificación de integridad/FK/conciliación, hash y manifiesto. Se amplía únicamente la validación de destino para esta operación explícita: sin UNC/red, redirecciones ni elevación. Los backups creados desde Ventas pasan por la administración y registran resultado igual que Configuración.

Restauración administrada verifica hash/manifiesto y contenido, exige perfil nuevo bajo Alfa07/Perfiles y rechaza cualquier carpeta/perfil existente. Nunca sustituye la base activa. Un backup alterado no se acepta como íntegro. El perfil recuperado mantiene usuarios, ventas/pagos/stock/caja y debe identificarse de nuevo; no hereda el ticket de memoria.

Registros BACKUP_OK/BACKUP_FAILED/RESTORE_OK/RESTORE_FAILED contienen fecha/actor/resultado técnico. Los archivos de destino se crean con nombre único. Un fallo puede dejar un artefacto fallido o carpeta nueva para diagnóstico; no se borran ni se simula éxito. Backup SQLite contiene operaciones confirmadas, no journals JSON pendientes. Conservar el perfil original para reconciliación. El mismo disco no reemplaza un respaldo independiente.

**Probado:** API de selección externa usando carpeta ficticia separada dentro del workspace, backup íntegro, fallo de destino, manifiesto alterado, restauración aislada y no sobrescritura. **NO VERIFICADO:** USB/disco externo físico, permisos fuera del workspace del agente y recorrido humano de los diálogos del sistema. El sandbox no se elevó ni se eludió; un destino denegado debe informarse como fallo. El menú está implementado, pero no se inventa una prueba física de dispositivo ausente.

La herramienta técnica Maintenance conserva la restauración controlada a perfil nuevo del proyecto. No equivale a una frontera de seguridad frente a quien ya controla los archivos o ejecutables. No usar versiones anteriores para escribir en una base 0.7; sus perfiles antiguos siguen independientes.

## Migración SQLite

Extensión aditiva `admin_migrations=1`, transaccional con BEGIN IMMEDIATE/COMMIT y rollback DDL ante conflicto. `user_version=2` base se conserva, igual que los marcadores de caja/inventario/reportes. Tablas nuevas:

| Tabla | Función |
|---|---|
| admin_migrations | Versión única 1 |
| admin_users | Username, rol, sal/hash, iteraciones, activo y revisión; sin contraseña plana |
| admin_preferences | Siete claves admitidas, valor y revisión |
| admin_audit | UUID, UTC, actor, acción y detalle técnico; UPDATE/DELETE rechazados por triggers |
| admin_login_failures | Contador/fecha de fallos de login local |

Se validan marcador/tablas/claves, moneda/zona, existencia de administrador activo si hay usuarios, estructura de credenciales e integridad de auditoría. No se asignan usuarios u origen a ventas históricas. El esquema de stock/caja y sus validadores siguen vigentes. Una copia ficticia con conflicto DDL conserva operaciones y revierte la extensión parcial.

## Pruebas actuales y entrega

Puerta ALFA05 reejecutada antes de desarrollar: 658 PASS/exit 0 en `Evidencias/Alfa05_Pruebas_20261115_213717_dc0430448dda473b86573a0ac9ef5989/`.

Puerta ALFA06 independiente: **720 principales PASS**, todos exit 0, en `Evidencias/Alfa06_Pruebas_20261115_214907_c35ee9c17c884122b1bf5f6ab7b073fb/`; entrega y tres aperturas/cierres verificados antes de crear Alfa07. Ver ALFA06_ENTREGA_Y_PRUEBAS.md.

Suite final ALFA07 **S**: `Evidencias/Alfa07_Pruebas_20261115_224237_ac5a77bd2d9d43618b9dcc5eea0c8a0a/`.

Build exacto entregado: `Alfa07/Builds/20261115_222145_3574e13d31dc4abb8ac4a3928c9fdfad/`. Cada ejecutable tiene stdout, stderr, PID y exit code; trece ejecutables exit 0 y resultado global exit 0. Fuentes comprobables mediante fuentes.json del build y manifiesto final de entrega.

| Suite | Comprobaciones principales PASS, exit 0 |
|---|---:|
| ReliabilityTests | 83 |
| SalesUiTests | 43 |
| CatalogTests | 64 |
| CatalogUiTests | 18 |
| AuditRecoveryTests | 24 |
| ReportsTests | 62 |
| ReportsUiTests | 289 |
| CashTests | 51 |
| CashUiTests | 24 |
| StockTests | 41 |
| StockUiTests | 21 |
| AdminTests | 55 |
| AdminUiTests | 20 |
| Total | **795** |

Aserciones, no 795 escenarios independientes. Los hijos de pruebas no se suman dos veces. Se conserva la regresión de dominio/UI/importación/caja/reportes/IVA/inventario, 1000 ventas y 2000 líneas de recuperación, interrupciones before/after-commit en hijos propios, concurrencia, BUSY y snapshots históricos.

AdminTests agrega bootstrap explícito, longitud de clave, hash/sal/parámetros, sales diferentes para la misma clave, login erróneo y espera, sesión ausente en proceso nuevo, rol desde base, prohibición de admin para operador vía API, revocación/desactivación, último administrador, revisión obsoleta, preferencias incompatibles, turno exigido en backend, reintento histórico, backup autorizado/no autorizado, destino fallido, auditoría de resultado, restauración nueva/corrupta/repetida, credenciales no planas y migración fallida/reintentada. También verifica que la auditoría conserve al actor autorizado si el ticket se cierra durante un commit.

AdminUiTests verifica integración sin ventanas superpuestas, alta admin, campos de clave vacíos al terminar, nombre comercial en cabecera y reinicio, alta operador sin mostrar hashes, plantillas de inventario, turno requerido sin crear una solicitud imposible, restricciones de navegación/escritura, venta y pago de operador con actor auditado, respaldo desde Ventas, diagnóstico/errores, cierre de sesión y ausencia de nuevos pendientes al intentar venta/caja sin identificarse. Configuración a 1366×768, 1024×768 y 800×600; capturas en S/AdminUiTests_DatosFicticios. La suite de stock recorre la jornada apertura→venta→pago→descuento→reportes/IVA→cierre.

Loop real Application.Run y CheckForIllegalCrossThreadCalls activos. ReportsUiTests final: **840 eventos de grid y cero violaciones de propietario detectadas**; guardas críticas NRE/ObjectDisposed no detectaron incidencias en las suites actuales. Las excepciones esperadas de BUSY, permisos, corrupción de fixtures e inyecciones se conservan; no se afirma ausencia de toda excepción ni corrección de consumidores UIA externos.

Smoke del binario final en P07: **tres aperturas/cierres normales, exit 0**, verificando PID/ruta de hijos propios. Perfil entregado: tres productos/cero ventas/reporte vacío, exit 0; verificador adicional confirma integridad y ausencia de local, turno o usuarios implícitos. No se usó el perfil del operador para estas pruebas.

Métricas de S: 40 consultas pequeñas, **50 ms**; 200 alternancias Ventas/IVA, **2340 ms**; working set 55648256→56229888 bytes (~53,1→53,6 MiB), 511 handles. Alta/derivación inicial PBKDF2: **1207 ms** en este equipo, ejecutada en trabajador. No son benchmark Lenovo, garantía de latencia de otra CPU ni prueba de jornada. El login serializa su transacción local; ante contención se conserva el manejo BUSY, sin confirmar escrituras incompletas.

## Conservación y antecedentes

P06: `Evidencias/A06_6678ab6334fd450484995aa5eb61cfbf/`: **2090 archivos anteriores, cero diferencias**; copia recuperable de ALFA05, **62 archivos cotejados, cero diferencias**.

P07: `Evidencias/A07_8f7a797fd92f467e82fc59ed582a521c/`: **314 archivos de ALFA06, cero diferencias**; copia recuperable de esa entrega/código/tests, **68 archivos cotejados, cero diferencias**. Manifiestos `conservacion_verificada_final.json`, `recuperable_verificado.json`, hashes de entrega e inputs en esas carpetas. Los perfiles anteriores y Excel original no se usaron en pruebas de escritura.

La herramienta de ejecución reinició su runtime durante la última verificación. Antes de repetir comandos se inspeccionaron procesos y resultados; el supervisor externo continuó y generó los trece resultados y global exit 0. No se perdió ni se reemplazó evidencia. No se atribuye ese reinicio de herramienta a un fallo del POS. Un error de escritura del comando de auditoría (`text` de JavaScript usado en PowerShell) se corrigió en una nueva salida de verificación; no alteró datos ni se contó como PASS.

Se conserva el intento de compilación 0.6 fallido por declaración múltiple con var (CS0819), corregido antes de pasar su puerta. Revisión de UI amplió paneles explicativos y localizó nombres de preferencias. La entrega candidata anterior 0.7 se preservó en P07 antes de publicar el binario final. Suites/capturas intermedias permanecen.

## NO VERIFICADO y decisiones pendientes

- Hardware Lenovo real, DPI 125/150%, multimonitor, jornada prolongada, energía/fallo físico de disco, lectores de pantalla y dispositivos de caja.
- USB/disco externo real y recorrido manual de selección/restauración; no hay aprobación inventada de hardware o destino fuera del sandbox.
- Política comercial de seguimiento, insuficiencia/negativos, mínimos, fondos, permisos de cada rol, correcciones de cierres y procedimiento de cancelación/reconciliación de ventas inciertas: validar con Don Marco antes de producción.
- Roles básicos no constituyen seguridad completa del equipo: sin cifrado integral de base/backup, control de filesystem, sesión por inactividad ni auditoría de seguridad comercial independiente. No se ofrece protección frente a un escritor SQL/propietario del equipo. Backups con usuarios derivados siguen siendo archivos privados.
- Histórico UI de stock/CSV hasta 5000 movimientos y caja/cortes hasta 1000 turnos recientes; los registros completos se conservan en SQLite. CSV de ventas no se transforma en documento tributario.
- No se declara resuelto causalmente **0xE0434352**, PaintPrivate ni GetChildCount de referencias accesibles obsoletas. Se mantienen informes/evidencias y guardas actuales; PASS es acotado.
- Referencia PNG requerida en 0.4.2 sigue sin cotejo si no se aporta el archivo. Se preservó la apariencia clásica existente y no se inspeccionó Eleventa nuevamente.
- No hay sincronización ni outbox operativa; el diseño 0.8 está en ALFA08_DISENO_SINCRONIZACION_DIFERIDA_R2.md. No contratar ni conectar servicios por inercia.

Última versión funcional de esta ejecución: **ALFA 0.7.0**. ALFA 0.6 permanece ejecutable y recuperable para volver al checkpoint anterior.
