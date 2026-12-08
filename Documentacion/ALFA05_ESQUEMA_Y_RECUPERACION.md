# ALFA 0.5 — esquema, atomicidad y recuperación

15/11/2026. Extensión local de laboratorio. No altera las bases anteriores ni cambia el proveedor SQLite, journal DELETE, synchronous EXTRA o foreign_keys ON.

## Migración aditiva

`CashSchema.Ensure` ejecuta BEGIN IMMEDIATE, DDL, validación y COMMIT; ante error revierte el DDL de caja. `cash_migrations(version=1)` identifica la extensión. Se conserva `PRAGMA user_version=2` del catálogo; las extensiones Reportes y Caja tienen sus marcadores propios. Esto no representa un esquema nuevo desconocido para el validador base. La migración de caja está separada de las migraciones históricas ya existentes; no se afirma una sola transacción que abarque las tres extensiones.

| Tabla | Clave y función |
|---|---|
| cash_migrations | Versión única 1 |
| cash_shifts | UUID de turno; food truck, operador de laboratorio, instante UTC de apertura, fondo |
| cash_active | Slot único 1; referencia al turno activo del perfil |
| cash_payments | sale_id PRIMARY KEY/FK; turno, efectivo aplicado, tarjeta, transferencia y recibido |
| cash_movements | UUID de comando; turno, IN/OUT, importe positivo, motivo e instante UTC |
| cash_closures | shift_id PRIMARY KEY; UUID de cierre UNIQUE, instante UTC, contado y snapshot completo de totales/diferencia |
| cash_commands | UUID, fingerprint, tipo, turno y UTC de creación de solicitud para reintentos |

Índices sobre shift_id en pagos/movimientos. Quince triggers: doce impiden UPDATE/DELETE de registros financieros y de la versión; tres requieren turno activo y no cerrado al insertar pagos, movimientos o cierre. `cash_active` es el puntero operativo mutable: se crea al abrir y se elimina al cerrar. El histórico no se borra.

La validación comprueba versión, tablas, presencia de triggers, conciliación venta/pagos, turnos activos no cerrados, snapshot de cierre frente a pagos/movimientos y la integridad/FK del validador base. Ausencia de parte del esquema no dispara una regeneración silenciosa.

No se insertan pagos para ventas anteriores ni se cambian UUID, líneas, precios o tratamiento tributario histórico. La existencia histórica importada del catálogo sigue siendo una fotografía; no hay stock operativo en ALFA 0.5. Los 82 productos históricos permanecen en su perfil anterior, sin ensayos de escritura.

## Transacción de venta

Se conserva ISaleStore y el modo legado. SaleRequest acepta opcionalmente CashPlan inmutable. Sus importes son long CLP; la UI usa NumericUpDown decimal para entrada entera y representación es-CL. No se usa double para dinero.

En el mismo BEGIN IMMEDIATE de SaleStore:

1. Resolver primero el UUID existente y comparar fingerprint de venta y plan de pago completo.
2. Validar catálogo activo/tipo para venta vigente, como antes.
3. Insertar venta y líneas históricas.
4. Capturar impuesto con el servicio anterior, sin cambiar fórmulas.
5. Insertar pagos vinculados al turno activo.
6. COMMIT durable y devolver recibo. Un fallo en cualquier paso revierte venta, líneas, impuestos y pagos.

El recibido se registra para explicar el cambio. Efectivo esperado utiliza **efectivo aplicado**, no recibido: el cambio entregado no se cuenta como ingreso. Efectivo + tarjeta + transferencia debe ser exactamente el total. Recibido ≥ efectivo; si efectivo = 0, recibido = 0. Importes no negativos y límites de laboratorio. Sumas de dominio y diferencias usan checked; SUM entero de SQLite falla ante overflow, no se convierte voluntariamente a precisión binaria.

La firma histórica de venta se mantiene para compatibilidad; el pago se compara por sus campos y el journal añade un SHA256 que vincula fingerprint de venta con turno/importes. La lectura de un pendiente de pago valida esa firma, además de los límites. No es autenticación frente a un atacante con acceso al filesystem; detecta alteraciones accidentales del payload sin sustituir controles administrativos futuros.

## Pendientes y respuestas perdidas

IntentJournal conserva su versión 1 y añade campos opcionales Payment/PaymentFingerprint. Un pendiente legado sin esos campos se recupera sin inventar pago. El plan pagado se publica en el mismo archivo que sus líneas, mediante temporal CreateNew, WriteThrough, Flush(true) y Move que no reemplaza otro pendiente. No existen dos archivos independientes que deban coincidir para reconstruir una venta pagada.

Después de error se conserva el mismo UUID/plan. Confirm con pendiente ignora un carrito o plan nuevo y reintenta el original; el recibo también compara el plan. Después de COMMIT pero antes de archivar, el reintento encuentra el UUID y no agrega otro pago. Los temporales o pendientes ilegibles se conservan para diagnóstico, sin ejecutarlos automáticamente ni borrarlos como solución.

Operaciones de caja usan `caja-pendiente.json`, un sobre versión 1 con CashCommand y SHA256. El comando congela UUID, tipo, turno, valores, actor/local, motivo y UTC de solicitud. Save/Execute/Archive se ejecutan en ese orden; el archivo se publica durablemente antes de modificar SQLite. CashService graba el fingerprint del comando en la misma transacción que apertura, movimiento o cierre. Repetición exacta devuelve el resultado previo; UUID con otro contenido se rechaza.

Si se perdió respuesta, la UI congela campos y ofrece Reintentar pendiente, incluso después de reiniciar. Un comando incierto de caja bloquea ventas nuevas hasta reconciliarse; no impide el reintento de una venta ya pendiente. Un journal ilegible bloquea nuevas operaciones financieras y se maneja sin cierre no controlado. No hay una función que lo borre para continuar.

UTC de solicitud en cash_commands identifica el intento durable. Apertura/movimiento/cierre registran UTC al ejecutar su transacción por primera vez; reintento posterior a commit conserva los instantes ya guardados. Las fechas visibles se convierten a la zona Chile continental ya usada por Reportes. Las ventas conservan su fecha histórica de solicitud, por lo que ventas del período y turnos cerrados en el período son consultas distintas y explícitas.

## Corte

Fondo + efectivo aplicado + entradas − salidas = esperado. Contado − esperado = diferencia. Los pagos no efectivo aparecen separados y no aumentan la caja de efectivo. No se simula conciliación bancaria, liquidación de tarjetas ni pagos efectivos a terceros.

Cierre usa BEGIN IMMEDIATE: calcula snapshot consistente, inserta cierre único y elimina el turno activo dentro de la misma transacción. Un cierre con una venta pagada pendiente del perfil se rechaza hasta reconciliarla. UI impide confirmar una venta mientras está escribiendo el cierre; las consultas de corte son tareas separadas que mantienen Ventas accesible. La prueba concurrente de servicio admite que gane venta o cierre y comprueba coherencia completa en ambos casos.

Un cierre confirmado no se modifica ni se cierra con otro UUID. El reintento exacto de la solicitud durable es reconciliación, no segundo cierre. Una corrección futura tendrá que ser un registro compensatorio explícito y auditado, aún no implementado. Las diferencias no generan ventas ficticias ni alteran las existentes.

Salidas superiores al fondo pueden producir esperado negativo en laboratorio. No se impone como política comercial aprobada ni se altera otra cuenta para ocultarlo; la restricción y permisos reales requieren validación con Don Marco en fases posteriores.

## Backup y compatibilidad

Se conserva Backup API nativa SQLite y validación/hash/manifiesto. El validador ampliado comprueba también caja al crear/restaurar el snapshot. Restauración a base/perfil nuevo exclusivamente. Los backups incluyen operaciones SQLite confirmadas, no pendientes JSON ni borradores previos al primer intento. Conservar el perfil original para reconciliar solicitudes inciertas.

El ejecutable antiguo permanece utilizable con su perfil antiguo. No usar binarios ALFA 0.4.2 o anteriores para escribir sobre una base 0.5: no conocen sus reglas de pagos/turnos. Una futura migración de datos manuales debe hacerse sobre copia consistente y con autorización específica; no se efectuó aquí.

Límites: mismo disco no es respaldo independiente; procesos interrumpidos no equivalen a todos los fallos eléctricos/físicos. Operadores aquí son etiquetas de laboratorio, sin autenticación ni permisos de producción. Un perfil admite un solo turno activo; cada carro debe usar un perfil/base independiente. No hay inventario, autenticación, sincronización ni outbox en esta versión.
