# ALFA 0.6 — Inventario operativo de laboratorio

15/11/2026. Incremento separado sobre ALFA05. C#, WinForms clásico y SQLite nativo conservados. Repositorio real sin directorio .git; Git está disponible pero no se inicializó un repositorio ni se simularon commits. Se verificaron rutas desde la raíz existente.

Entrega: `Alfa06/Entrega/0.6.0-laboratorio/DondeMonin.Alfa06.exe`, assembly 0.6.0.0. Inicio `Alfa06/IniciarLaboratorio.cmd`. Perfil Ficticio nuevo, tres productos, cero ventas, sin vinculación/carga automática de inventario. Versiones y perfiles anteriores no se migraron ni modificaron. Sin instalaciones, Eleventa, Excel comercial, datos reales o comunicaciones externas.

## Puerta inicial y conservación

Línea base ALFA05 actual: `Evidencias/Alfa05_Pruebas_20261115_213717_dc0430448dda473b86573a0ac9ef5989/`: 658 principales PASS, todos exit 0. Incluye persistencia, turnos, corte, SQLite, backup/restore y recuperación de procesos con pagos antes/después de commit. Los resultados anteriores no sustituyeron esta ejecución.

Protección P: `Evidencias/A06_6678ab6334fd450484995aa5eb61cfbf/`. Manifiesto de archivos previos y copia Alfa05Recuperable con código, tests, scripts, herramientas y ejecutables. Los manifiestos finales de conservación y hashes se guardan en P; no se sobrescriben informes anteriores. No se copiaron perfiles del operador a Alfa06.

## Modelo y migración

Extensión aditiva `stock_migrations=1`, DDL transaccional BEGIN IMMEDIATE/COMMIT y rollback ante conflicto. Se conserva user_version=2 base. Tablas: stock_local (UUID/etiqueta inmutables y slot único por perfil), stock_accounts (producto/local, saldo entero materializado, mínimo, seguimiento, política), stock_sales (origen de venta), stock_commands (UUID/hash/tipo/motivo), stock_movements (UUID/origen/producto/snapshot/UTC/delta/saldo/tipo/referencia/venta/posición) y stock_cancelled (cancelación auditada de comando sin efecto). Índices de historia y carga inicial única por producto/local. Doce triggers impiden UPDATE/DELETE del historial y la identidad; saldo/reglas solo cambian mediante servicios transaccionales.

La validación comprueba tablas/triggers, un INIT por cuenta, saldo igual a suma de movimientos, saldo de cada fila del kardex y relación exacta del movimiento SALE con código/nombre/precio/cantidad de su línea. Foreign keys/integrity_check del validador base se conservan. Una migración fallida no fabrica stock ni borra ventas.

Inicializar local y productos es explícito. No se lee HistoricalStock/import_rows para saldo operativo. Sin inicialización se muestra desconocido, no cero. Una nueva política no reescribe movimientos anteriores. REJECT bloquea disminuciones insuficientes; ALLOW_NEGATIVE requiere selección explícita de laboratorio. Entradas positivas pueden reponer un saldo negativo. Un producto sin seguimiento conserva su cuenta/historia pero no genera descuento por venta.

SaleRequest/IntentJournal añaden origen opcional y hash ligado a la firma de venta, manteniendo pendientes legados sin origen. SaleStore inserta vínculo de origen y movimientos después de impuesto/pagos y antes del MISMO commit. Reintento existente verifica origen/venta/pago y retorna antes del descuento. Unique(venta,posición) evita otro movimiento de la misma línea. La caja vinculada usa la misma etiqueta local; otro carro necesita otro perfil.

Los comandos manuales usan StockJournal durable (CreateNew, WriteThrough, Flush, Move sin reemplazo) con sobre/hash. Respuesta perdida conserva el UUID; reintento no duplica. Cancelar verifica que no exista efecto, registra UUID/hash cancelado y bloquea su ejecución futura; no revierte movimientos confirmados. Ante venta pendiente solo se permite entrada explícita para reponer; cambios de reglas/salidas requieren reconciliarla. No hay cancelación automática de venta incierta.

## Interfaz y reportes

Inventario integrado en la barra clásica, Ventas F1 accesible, búsqueda por código/descripción, carga inicial, entrada, salida, ajuste con motivo, mínimo, seguimiento, política, alertas, productos seguidos sin existencias, kardex y CSV local. Las tablas muestran estados sin inicializar y el historial conserva nombres/precios de cada momento. Consultar refresca explícitamente; vistas de saldos y kardex son lecturas puntuales separadas y pueden representar instantes sucesivos si hay otra venta concurrente. No se afirma un snapshot único de ambas tablas UI.

CSV: máximo 5000 movimientos recientes; UUID/origen/referencias y snapshots completos, UTF-8 con BOM y texto protegido contra fórmulas. Solo archivo nuevo dentro del proyecto. No es documento tributario. Inventario no elimina ni altera catálogo comercial; IVA y reportes de ventas/cortes mantienen servicios anteriores.

## Suite final y evidencia

S: `Evidencias/Alfa06_Pruebas_20261115_214907_c35ee9c17c884122b1bf5f6ab7b073fb/`.

Build entregado: `Alfa06/Builds/20261115_214902_8881a315459d494a98cd65694ae55829/`. Resultado global exit 0, salidas individuales/errores/PID/resultados guardados.

| Suite | Principales PASS, exit 0 |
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
| Total | 720 |

Aserciones, no 720 escenarios independientes. Se conservaron fixtures anteriores y se añadieron pruebas sobre la UI actual. StockTests verifica migración sin inventar origen/saldo, inicialización repetida, mínimo/alertas, políticas, seguimiento opcional, movimiento con motivo, pago/stock atómicos, rollback por insuficiencia, cancelación auditada, pendientes con origen, reposición/reintento, históricos tras editar catálogo, dos trabajadores vendiendo, CSV sin sobrescribir, aislamiento de dos locales, BUSY, respuesta perdida y backup/restore. Interrumpe dos hijos propios en before/after-commit y otro proceso recupera exactamente una venta/descuento. Prueba conflicto DDL y rollback, reintento de migración y conciliación íntegra de saldos/kardex.

StockUiTests recorre vincular/inicializar, abrir caja, vender con pago, descontar solo producto seguido, entrada/salida/ajuste, alerta, cancelar comando rechazado, reportes, IVA y cierre sin diferencia. Reabre una entrada de respuesta perdida sin duplicación. Maneja consulta BUSY con heartbeat y Ventas accesible. Journal ilegible informa error sin cierre no controlado y bloquea venta nueva. Application.Run y CheckForIllegalCrossThreadCalls activos; guardas NRE/ObjectDisposed sin críticos detectados. Errores esperados se conservan en logs, no se presentan como ausencia de excepciones.

Capturas propias StockUiTests_DatosFicticios: Inventario 1366×768, 1024×768 y 800×600; inspección visual a 800 realizada. Ajuste de ancho de descripción y etiquetas de política posterior a captura intermedia conservada en Inventario06_cfbe… . Smoke real de entrega: tres inicios/cierres normales exit 0; perfil tres productos/cero ventas y reporte vacío exit 0, en P.

## Límites y continuidad

No red utilizada ni servidores; desconexión física no ensayada, no se cambió firewall/adaptador. Lenovo, DPI 125/150%, jornada, pérdida eléctrica/disco y lectores de pantalla NO VERIFICADOS. Se conserva la historia DataGridView/0xE0434352/GetChildCount; no se declara resuelta causalmente. Historial UI/CSV limitado a 5000 movimientos, registros completos permanecen en SQLite. Búsqueda no implementa normalización de acentos.

Política real, mínimos, productos seguidos, carga inicial y resolución de solicitudes rechazadas requieren validación de Don Marco. No registrar reposiciones ficticias para desbloquear ventas de producción. No hay autenticación en este incremento; corresponde a 0.7. Respaldos actuales son locales e incluyen SQLite confirmado, no journals pendientes. No escribir bases 0.6 con binarios antiguos. Solo laboratorio, no apto para producción.

La puerta crítica de Inventario pasó; la instrucción autoriza continuar Configuración en Alfa07 separada. Preparación 0.8 sigue documental en ALFA08_DISENO_SINCRONIZACION_DIFERIDA_R1.md, sin outbox ni transmisión.
