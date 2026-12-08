# ALFA 0.5 — entrega y pruebas del primer incremento del plan acelerado

15/11/2026. Última versión funcional alcanzada en esta ejecución: **ALFA 0.5.0, laboratorio**. La fase A quedó implementada y verificada. La ejecución se cierra en este punto consistente; ALFA 0.6 y 0.7 quedan pendientes de implementación y verificación, sin migraciones parciales de esas fases. La autorización para continuarlas secuencialmente permanece vigente; no hace falta pedir otra confirmación por rutina. El plan completo 0.5–0.7 no se declara terminado.

## Ejecución exacta

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa05\IniciarLaboratorio.cmd`

Ejecutable:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa05\Entrega\0.5.0-laboratorio\DondeMonin.Alfa05.exe`

Assembly 0.5.0.0. Fuente correspondiente en Alfa05/src; tests/scripts en Alfa05/tests y Alfa05/Scripts. Mantener el proyecto completo. Runtime Framework 4.8.1, WinForms/x86 y winsqlite3 existentes; sin instalaciones ni conexiones externas. Perfil nuevo Alfa05/Perfiles/Ficticio: tres productos demostrativos, cero ventas y ninguna apertura automática de turno. No se importaron datos comerciales al nuevo perfil.

**Solo laboratorio, no apto para producción, ventas reales, pagos bancarios ni documentos tributarios.**

## Funciones listas para evaluación de laboratorio

- Corte integrado en la navegación clásica: apertura con food truck/operador ficticios, fondo y UUID durable. Un turno activo por perfil.
- Cobro simulado con efectivo, tarjeta, transferencia y combinación de los tres. Recibido y cambio explícitos; confirmación modal y cancelación sin venta.
- Venta/líneas/impuesto/pagos en una sola transacción. Reintento conserva UUID, turno y pago; la información de pago forma parte del pendiente durable y se valida.
- Entradas y salidas justificadas e idempotentes; efectivo esperado, contado, diferencia, instante de cierre y consulta del historial. Selección de una fila muestra el detalle del turno, incluidos sus medios de pago.
- Cierre único e inmutable. Diferencia no modifica ventas. Repetir exactamente el comando durable reconcilia una respuesta perdida; otro cierre se rechaza.
- Reportes conserva ventas y agrega cortes del período por fecha de cierre Chile. IVA y CSV mantienen cálculo/exportación existentes; CSV exporta ventas, no cortes.
- Compatibilidad de laboratorio: sin turno la UI pide confirmar explícitamente una venta en modo legado sin pagos/asignación de caja. Las ventas históricas nunca reciben pagos ficticios por migración.
- Respaldo/restauración nativos existentes verifican también los datos de caja. Conservan restauración a perfil nuevo.

Inventario operativo y Configuración permanecen deshabilitados; no se simula que esos módulos estén terminados. No hay descuento de stock, permisos de producción, hardware bancario, outbox o sincronización. El diseño ALFA08 es documental.

## Protección de antecedentes

Evidencia **P**: `Evidencias/A05_58b88fe09bf2462b9010eb9fb8f0f25e/`.

`protegidos.json` y `conservacion_final.json`: **1678 archivos anteriores, cero diferencias**, en Alfa01–Alfa042 y Documentacion; excluye instancia.lock transitorio. Fuentes, perfiles, entregas e informes anteriores permanecen intactos. Las pruebas usaron carpetas ficticias únicas y los builds tienen nombres nuevos.

`P/Alfa042Recuperable`: fuentes, tests, scripts, herramientas, configuración y ejecutables previos. `recuperable_sha256.json`: **54 archivos cotejados, cero diferencias**. Los builds históricos completos permanecen en Alfa042; no se borró ni sustituyó una entrega. Esta copia es local en el mismo disco, no un respaldo físico independiente. No se copiaron perfiles manuales a Alfa05 ni se usaron los 82 productos comerciales en pruebas.

El proveedor SQLite, dominio monetario existente, catálogo, reglas de IVA y backup nativo se conservan. Cambios necesarios para pagos en SaleRequest, Checkout, IntentJournal y SaleStore; nuevos servicios CashModel/CashSchema/CashService. La UI agrega CashForm/PaymentForm e integración en Program/ReportsForm. Cambios de versión/etiquetas y normalización de codificación en algunos archivos de UI no son una nueva identidad visual. Ver comparación de hashes de fuentes en P.

Esquema/recuperación: `ALFA05_ESQUEMA_Y_RECUPERACION.md`. No se cambió esquema innecesariamente: la extensión aditiva versionada crea las tablas de turno, pagos, movimientos, comandos y cierres requeridas. No modifica filas históricas. Las fuentes de cálculo tributario/exportador y el adaptador nativo siguen sin alteraciones funcionales.

## Evidencia y puerta de regresión

Línea base previa a modificar código: `Evidencias/Alfa042_Pruebas_20261115_160346_d4b76bdf713244d98be055bcbc05573a/`: **583 comprobaciones principales PASS, todos exit 0**.

Suite final **S**: `Evidencias/Alfa05_Pruebas_20261115_162221_b27b150da36646faba2ca9dc58e54cdf/`.

Build exacto entregado: `Alfa05/Builds/20261115_162218_1d6ed284e50b439691b33974972087c0/`. Stdout, stderr, PID y exit code por ejecutable; resultado global exit 0. `fuentes.json` permite comprobar que las fuentes actuales corresponden al build probado.

| Suite | Comprobaciones principales | Resultado |
|---|---:|---|
| ReliabilityTests | 83 | PASS / exit 0 |
| SalesUiTests | 43 | PASS / exit 0; fixture 0.2 conservada |
| CatalogTests | 64 | PASS / exit 0 |
| CatalogUiTests | 18 | PASS / exit 0 |
| AuditRecoveryTests | 24 | PASS / exit 0 |
| ReportsTests | 62 | PASS / exit 0 |
| ReportsUiTests | 289 | PASS / exit 0 |
| CashTests | 51 | PASS / exit 0 |
| CashUiTests | 24 | PASS / exit 0 |
| Total | **658** | PASS en el alcance descrito |

Son aserciones, no 658 escenarios independientes. Los hijos de las suites heredadas no se suman dos veces. CashUiTests opera la interfaz actual con caja habilitada; las fixtures antiguas preservan el modo legado y no se presentan como prueba de los nuevos diálogos.

### Casos nuevos y aceptación

| Caso | Resultado acotado |
|---|---|
| Migración desde ventas sin pago | Preserva fingerprint/precios/UUID y deja cero pagos inventados |
| Migración fallida | Conflicto DDL revierte toda la extensión de caja; ventas intactas; reintento válido sin fabricar pagos |
| Apertura | UUID idempotente, fondo/local/operador recuperables, rechaza un segundo turno activo |
| Pago | Recibido insuficiente, montos negativos y suma incorrecta rechazados; efectivo/cambio/mixto/tarjeta/transferencia recuperados |
| UUID | Misma venta/pago no duplica; mismo UUID con otro recibido se rechaza |
| Pendiente | Hash vincula pago a venta; alteraciones válidas de recibido o comando de caja se detectan |
| Corte | Bruto 8330, cuatro operaciones, efectivo 2190, tarjeta 3190, transferencia 2950; fondo 5000, entrada 700/salida 200, esperado 7690, contado 7600, diferencia −90 |
| Cierre repetido/inmutabilidad | Reintento exacto devuelve resultado; otro UUID y UPDATE/DELETE se rechazan |
| Venta contra turno cerrado | Rollback completo sin cabecera/líneas/pago parcial |
| Venta pendiente | Cierre rechazado hasta reconciliar; reapertura conserva recibido/cambio originales |
| Fallo de comando/cierre | Antes de commit revierte; después de commit con respuesta perdida reintenta sin duplicar ni cerrar dos veces |
| Proceso interrumpido | Hijo propio detenido en before-commit y after-commit; otro proceso recupera exactamente una venta y un pago del mismo UUID |
| Concurrencia | Dos trabajadores confirman 20 ventas; suma íntegra. Carrera venta/cierre serializa: corte coincide con ventas/pagos, sin transacción parcial |
| Backup/restore | Snapshot nativo y restauración a archivo nuevo conservan pagos, cierre y diferencia; integridad/FK válidas |
| Reportes vs caja | Reportes incluye venta legada no asignada; corte incluye solo pagos vinculados, sin ocultar la diferencia de alcance |
| UI | Abrir, cobrar mixto/cancelar, entradas/salidas, cierre, reportes/IVA, reapertura y reintento de apertura incierta comprobados |
| Consulta fallida | BEGIN EXCLUSIVE ficticio produce BUSY esperado; heartbeat UI avanza y Ventas sigue accesible; escritura deshabilitada mientras estado de caja sea desconocido |
| Pendiente ilegible | Abrir Corte informa el problema sin cierre no controlado; nuevas ventas financieras se bloquean conservando archivos |

CashUiTests valida jornada ficticia: fondo 5000, venta 3570 (efectivo 1000, tarjeta 2000, transferencia 570, recibido 1500, cambio 500), entrada 700, salida 200, esperado 6500, contado 6400 y diferencia −100. IVA contenido de esa venta sigue 190. Después simula respuesta perdida de una apertura, reinicia UI y reintenta sin duplicar turnos. La corrupción del journal se introduce solo al final en un perfil ficticio de prueba y queda como evidencia, no en el perfil entregado.

Control.CheckForIllegalCrossThreadCalls y Application.Run reales activos. ReportsUiTests registra **840 eventos de grid** y cero violaciones de propietario detectadas; sus guardas críticas y las de CashUiTests no detectaron NRE/ObjectDisposed. Errores BUSY, corrupción de fixture y fallos inyectados se conservaron en logs/FirstChance: PASS significa manejo esperado, no ausencia de toda excepción.

Smoke del binario entregado en P: **tres aperturas/cierres normales, exit 0**, comprobando PID/ruta de hijos propios. Chequeo del perfil entregado: **tres productos y cero ventas, reporte vacío, exit 0**. No se cambió ningún perfil previo ni se ejecutó contra Eleventa.

## Resolución, rendimiento y operación local

Capturas de caja/pagos en `S/CashUiTests_DatosFicticios`: Corte a 1366×768, 1024×768 y 800×600, más diálogo de pagos. Se revisaron capturas 1366 y 800; a 800 el historial usa scroll horizontal con columnas de ancho legible, y el detalle completo del turno sigue en el panel superior. Los botones de cierre permanecen dentro de ventana. Los tests anteriores conservan capturas de Ventas/Productos/Reportes/IVA y verifican total/cobro visibles con ticket de 30 líneas.

Medición de S: 40 consultas pequeñas de reportes en **40 ms**; 200 alternancias Ventas/IVA en **2325 ms**. Working set antes 55668736 bytes (~53,1 MiB), después 56373248 (~53,8 MiB), 516 handles. No es benchmark del Lenovo, prueba de jornada ni demostración universal de ausencia de fugas. La métrica de inicialización impresa por ReliabilityTests corresponde a su fixture histórica.

No hubo llamadas a red, servicios remotos ni dependencias nuevas. Las pruebas son de funcionamiento local sin uso de internet; no se cambió adaptador/firewall ni se hizo un corte físico de conectividad. DPI, hardware Lenovo, lectores, estabilidad de jornada, energía y fallo físico de disco siguen NO VERIFICADOS.

## Incidencias y riesgos residuales

- Revisión visual inicial detectó columnas de corte comprimidas; se fijaron anchos legibles y scroll horizontal a 800 antes de entregar. Captura intermedia en `Evidencias/Caja05_7f2ff4f9ca9b485a841009dae70376fc/`; no se trata como diseño final.
- Revisión de errores detectó que un journal de caja ilegible podía escapar al abrir el formulario; se añadió manejo en la principal, bloqueo financiero y prueba explícita antes de la suite final. No se declara corrección de incidentes históricos ajenos por este cambio.
- Se reforzó el hash de pendientes de pago/caja y se añadieron pruebas de alteración, cierre fallido y carrera cierre/venta. Las suites intermedias se preservaron; la suite final es la referencia de aceptación de esta revisión.
- Dos comandos de edición PowerShell tuvieron errores de escape y se corrigieron antes de aplicarse; no se contaron como compilaciones/pruebas PASS ni cambiaron datos.
- **0xE0434352 histórico no se declara resuelto causalmente.** SalesUiTests.exe, PaintPrivate y GetChildCount de accesibilidad mantienen sus antecedentes. Consumidores que retienen objetos accesibles de filas siguen sin certificarse.
- Operadores son etiquetas ficticias, no autenticación ni permisos comerciales. Una base accesible por otro escritor no autorizado no queda protegida como sistema multiusuario seguro por estos tests.
- Un turno activo por perfil; perfiles/locales independientes. No se distribuye ni mezcla stock/caja de tres equipos mediante red.
- Historial UI y pestaña de cortes limitados a 1000 turnos recientes; datos completos permanecen en SQLite. CSV actual exporta ventas, no cortes ni movimientos de efectivo.
- Cierre irreversible sin corrección compensatoria implementada. Saldo esperado negativo permitido en laboratorio; política real pendiente de Don Marco. No se inventaron restricciones comerciales para ocultarlo.
- Backup en el mismo disco y pruebas de interrupción de proceso no garantizan recuperación ante todo fallo eléctrico/físico. Journals JSON pendientes no se incluyen en backup SQLite.
- La referencia PNG pendiente de 0.4.2 continúa sin cotejo; se preservó el estilo existente y no se inspeccionó Eleventa otra vez.

## Reanudación y validación del cliente

Validar con Don Marco identificadores de carros, operador/roles, apertura opcional/obligatoria, pagos permitidos, contado, movimientos/justificaciones, negativos, correcciones, horarios y política de cierres antes de uso real.

Continuar ALFA 0.6 con inventario por local, carga inicial explícita, seguimiento opcional y descuento atómico en venta. Después ALFA 0.7 con configuración/permisos y respaldos externos. Plan exacto en `ALFA06_07_REANUDACION_AUTORIZADA.md`; continuidad en `CONTINUIDAD_ALFA05.md`. Diseño 0.8 en `ALFA08_DISENO_SINCRONIZACION_DIFERIDA_R1.md`, solo documental.
