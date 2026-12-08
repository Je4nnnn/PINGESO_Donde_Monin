# ALFA 0.8.1 — contratos, autoridad y conciliación

16/11/2026. Incremento sobre 0.8.0, sin modificación remota de datos locales. Validación semántica de laboratorio: reglas existentes de ALFA07, SQL local, driver de fallos y conciliación independiente con SalesReports C#. No equivale a aprobación comercial de Don Marco.

## Autoridad y conflictos

| Dato | Autoridad en este laboratorio | Tratamiento central y conflicto |
|---|---|---|
| Venta/pago/clasificación histórica | Local de origen, operación confirmada | Inmutable. UUID/referencia repetida con contenido distinto: 409 y revisión. Ningún precio remoto cambia su snapshot. |
| Kardex y existencias | Cada local y producto local UUID | Recibir movimientos, reconstruir en orden de secuencia del emisor y verificar saldo declarado. Ninguna transferencia/suma entre carros. Descuadre con stream completo: discrepancia visible, sin corrección automática. |
| Apertura/caja/corte | Origen + turno UUID | Apertura, entradas/salidas y cierre inmutables. Corte se concilia con ventas/pagos/movimientos del mismo turno y origen. Diferencia contado–esperado se conserva, no se convierte en ingreso. |
| Producto y precio actual | Catálogo de cada establecimiento | Consulta de snapshots por origen/UUID/revisión. Igual código no prueba misma identidad global. Última secuencia local prevalece en vista del MISMO producto/origen; llegada invertida no revierte el catálogo. No hay last-write-wins entre locales. |
| Futuro catálogo compartido | Pendiente de autoridad aprobada | Requerirá correspondencia global explícita, revisión base, aprobación administrativa y rechazo de concurrencia conflictiva. Actualmente ninguna orden remota de precios. |
| Clasificación tributaria | Snapshot de cada venta | IVA según tasas/tratamiento históricos. Producto actual solo informativo; nunca reclasificar ventas recibidas. Configuración tributaria real pendiente de validación. |
| Configuración, usuarios y periféricos | Cada establecimiento/equipo | No se exportan preferencias, usuarios, hashes/sales, rutas, claves, dispositivos ni backups. Política de mínimos/seguimiento no es saldo central. |
| Restauración/clonación | Procedimiento manual futuro | No regenerar origen/secuencia silenciosamente. Referencia/secuencia/claim reutilizada con otro evento se rechaza. Recuperar en cuarentena y reconciliar antes de habilitar. |

Estas reglas limitan el envío implementado. No existe inbox descendente ni aplicación remota sobre los POS.

## Captura atómica y contratos

El adaptador SQLite conserva C# WinForms y sus transacciones existentes. Nueva outbox de laboratorio con marcador `sync_schema=2`; no se migra una base 0.8/v1 existente ni se modifican perfiles históricos. La habilitación exige perfil nuevo, sin ventas, caja ni vínculo de inventario. Asigna UUID de dispositivo/local una vez, captura catálogo inicial explícito y exige que BIND use el mismo local/etiqueta. Después, operación y evento comparten el mismo COMMIT.

| Evento | Versión | Payload admitido / punto de captura |
|---|---:|---|
| SALE_CONFIRMED | 2, lectura compatible v1 | Total, líneas código/precio/cantidad/tasa/tratamiento, fecha Chile y payment opcional (turno, efectivo, tarjeta, transferencia, recibido). SaleStore después de stock/pago/impuesto/auditoría, antes de COMMIT. |
| STOCK_MOVEMENT | 1 | UUID movimiento/local/producto, código, delta, saldo, tipo, referencia comercial, venta/posición si corresponde. StockSchema.Movement, tanto manual como descuento de venta. Sin motivos libres/operadores. |
| CASH_OPEN | 1 | Turno y fondo. CashService antes de commit; identidad de etiqueta debe coincidir con instalación. |
| CASH_MOVEMENT | 1 | Turno, IN/OUT e importe. Sin motivo ni datos personales. |
| CASH_CLOSE | 1 | Turno, fondo, ventas/bruto/pagos/entradas/salidas, esperado, contado y diferencia congelados. Conciliación central independiente, no sustitución del corte. |
| PRODUCT_SNAPSHOT | 1 | UUID producto, código/nombre/precio, revisión, activo/unidad/clasificación actual observada. Inicial al habilitar y al insertar/guardar mediante el servicio local. Costos/márgenes y datos de importación comerciales no se exportan. |

Un fallo de insertar cualquiera de estos eventos revierte también el cambio local correspondiente. La venta puede generar varios movimientos de stock y su propio evento; todos comparten el commit. Reintentar un comando ya confirmado devuelve su resultado y no genera eventos nuevos. Actualizaciones SQL ajenas a estos servicios no son una API admitida ni se detectan mediante un timer.

Integridad al abrir/verificar: esquema/triggers, procedencia, venta/movimiento/caja sin evento y SHA-256 del payload. Triggers impiden cambiar/borrar identidad y envelope/payload. ACK exige recibo y fecha persistidos. No se promete resistencia frente al propietario capaz de reescribir ejecutables/SQLite; fixtures alterados intencionalmente comprueban rechazo de inconsistencias, no seguridad física completa.

## Ingestión, duplicados y desorden

Envelope: event_id UUID, device_id, truck_id, sequence durable, reference UUID, type, schema_version, occurred_utc, payload UTF-8 y SHA-256. Validadores de lista cerrada, enteros CLP, rangos, UUID canónicos/no vacíos, UTC, total/pago, tipo/movimiento y aritmética del corte. Sin consultas a internet.

Central SQLite de laboratorio con marcador 2: UNIQUE(event_id), UNIQUE(device_id,sequence), UNIQUE(truck_id,type,reference) y claims de entidad (un corte por turno, INIT por producto, descuento por venta/posición y snapshot por producto/revisión). Evento + claim + recibo/auditoría en una transacción central. Conflicto revierte todo y se registra código técnico; no se actualiza el original. Mismo envelope/payload devuelve el mismo recibo incluso después de reiniciar el proceso.

Se acepta llegada fuera de orden: almacenar no equivale a certificar una proyección completa. Inventario y catálogo se reconstruyen por secuencia local, no fecha/orden de recepción. Una línea SALE de kardex se compara con venta/posición/código/cantidad recibidos. Cierre se compara con apertura y sumas de pagos/entradas/salidas del turno. Los eventos parciales permanecen conservados y se completan con siguientes envíos, sin alterar historia.

Worker fuera del proceso de venta, lotes hasta 50, timeout de red 3s, backoff durable por EVENTO con jitter y techo 300s; otros eventos elegibles pueden avanzar mientras uno espera. Nunca mantener transacción SQLite durante HTTP. ACK valida event_id/hash/UUID recibo antes de escribir. Un fallo tardío de otro worker no degrada ACKNOWLEDGED a pendiente. Respuesta acotada: ACK/estado 8 KiB; consultas del cliente técnico 4 MiB. No hay red ni espera de internet en el commit del POS.

Estados: PENDING para red/503/ACK inválido; AUTH_REQUIRED para 401/403; FAILED_REVIEW para 400/409; ACKNOWLEDGED con recibo/fecha. Renovación explícita de sesión reanuda AUTH_REQUIRED solo para instalaciones activas. Nunca reanuda conflictos automáticamente ni genera UUID nuevo para evitarlos. Resolución/reenvío auditado de conflictos de negocio sigue pendiente; editar SQLite no es procedimiento operativo.

## Estado conocido y consultas simultáneas

El heartbeat lee en un snapshot local: pendientes, fallos/revisión, última secuencia, cantidad y total de ventas. Central conserva fecha de recepción y última conexión exitosa. Un highwater inferior al conocido se rechaza (restauración/clonación requiere revisar). La secuencia admite detectar huecos sin enumerar rangos gigantes.

Stream completo conocido exige: highwater informado igual a máximo recibido, secuencias contiguas, pendientes/revisión cero y cantidad/total de ventas conciliados. Un heartbeat anterior al último evento no certifica inventario. Saldo solo se muestra verificado si además toda su cadena concilia; en otro caso quantity=null y panel dice Parcial. Cero pendientes conocido no prueba que no existan ventas offline posteriores.

Estados del panel: sin información, información antigua (>120s desde heartbeat), pendientes/parcial, requiere revisión, credencial revocada/vencida, discrepancia de entidades o al día SEGÚN ÚLTIMO INFORME. Nunca se afirma que el equipo está encendido ni conectado en tiempo real. UI con filtro por local, totales, diario/mensual Chile, pagos, turnos/cortes, inventario, catálogo e IVA. IVA consolidado está identificado como tal aunque se filtre un local.

Conexiones Python ahora se cierran explícitamente al terminar cada contexto. Consultas centrales usan snapshot de lectura y auditoría en transacción separada previa, evitando upgrade de un lector antiguo a escritor. Operaciones de ingestión y revocación autentican dentro de la transacción de escritura. Concurrencia verificada con consultas y duplicados simultáneos, sin afirmar una capacidad de producción o carga ilimitada.

## Límites y siguiente paso

Offline sin caducidad artificial de ventas; condicionado a capacidad de disco, energía y backups. Un ensayo de minutos no acredita años de operación. Sincronización no sustituye respaldos independientes ni prueba de desastre físico. Recuperación de proceso/journal sí ensayada, restauración completa de instalaciones/clones todavía pendiente.

No se implementaron autorización comercial de políticas, catálogo global, descarga, ajustes remotos, preferencias compartidas, exportación de errores offline a central, PostgreSQL, TLS remoto ni servidor endurecido. Los cambios de clasificación del producto hechos fuera de servicios no generan snapshot nuevo automáticamente; la clasificación histórica de ventas sí viaja siempre. Mac/Safari, tres equipos físicos, larga jornada y fallos físicos quedan NO VERIFICADOS. No desplegar el servidor de laboratorio.
