# ALFA 0.1 — auditoría de confiabilidad y recuperación

Fecha: 13/11/2026. Resultado: **persistencia suficientemente validada para continuar el desarrollo de la siguiente alfa en laboratorio**, con los límites y acciones indicados abajo. **No apta para ventas comerciales.**

Se trabajó sobre el código existente, sin modificar fuentes de producción, interfaz ni arquitectura. Se agregó únicamente `Alfa01/tests/AuditRecoveryTests.cs` como complemento automatizado. No hubo instalaciones, conexiones comerciales ni actuaciones sobre Eleventa u otras aplicaciones. Las terminaciones afectaron exclusivamente hijos del ejecutable propio de pruebas con bases nuevas ficticias.

## 1. Antecedente manual y conservación

El usuario informó: inicio correcto, productos ficticios con distintas cantidades, totales correctos, dos ventas de $4.760 confirmadas, cierre normal y posterior apertura con UUID y montos originales visibles antes de pulsar Recuperadas. Es evidencia manual declarada por el usuario; esta auditoría no reproduce ni modifica esas operaciones.

La base `Alfa01/Perfiles/Laboratorio/alfa01.sqlite`, sus solicitudes archivadas y respaldo permanecieron intactos. Se compararon SHA256 antes/después de 24 archivos originales: fuentes, pruebas existentes, scripts y archivos del perfil manual. Resultado: **24 comparados, 0 modificados**. No se abrió esa base con SQLite ni se restauró sobre ella; solo se leyeron bytes para hashes. Informes y evidencias anteriores se conservaron.

## 2. Auditoría del código

### Consulta de inicio y botón Recuperadas

En `Alfa01/src/UI/Program.cs`, `Program.Main` toma un lease exclusivo del perfil y llama a `ProfileData.Open`. Este abre/valida la base y rechaza una base desaparecida de un perfil inicializado; no la sustituye silenciosamente por una vacía. `Checkout` carga `pendiente.json`, si existe.

El constructor de `MainForm` termina con `Render(); RefreshHistory();`. Por ello las ventas ya aparecen automáticamente. `RefreshHistory` llama a `store.Recent(20)`: consulta UUID ordenados por `rowid DESC`, reconstruye líneas y comprueba fingerprint/total. Muestra fecha local, UUID, monto y número de líneas. Son las últimas 20 inserciones, no todo el historial ni necesariamente el orden de fecha declarada.

**Recuperadas llama exactamente a ese mismo `RefreshHistory`.** Solo relee el historial confirmado. No restaura respaldos, no importa solicitudes archivadas, no repara corrupción y no confirma automáticamente una pendiente. La pendiente se muestra en el carrito para reintento con la misma identidad; cargarla no registra una nueva venta. La suite comprueba la consulta persistente; la visualización al reiniciar es además el resultado manual informado, no una nueva certificación visual.

### Transacción y momento de confirmación

En `Persistence/Sqlite.cs`, cada conexión activa claves foráneas y timeout de 1.500 ms. `Db.Durable` solicita `synchronous=EXTRA` y comprueba valor 3, `foreign_keys=1` y `journal_mode=delete`; si no se cumplen, falla explícitamente. No configura WAL ni acepta silenciosamente otro modo.

En `SaleStore.Commit`:

1. Abre la base existente y valida los pragmas.
2. Ejecuta `BEGIN IMMEDIATE`.
3. Busca el UUID; si existe, compara el fingerprint.
4. Para una venta nueva inserta encabezado y todas las líneas dentro de la misma transacción.
5. Ejecuta `COMMIT`; solo después marca `committed=true` y devuelve el recibo.
6. Ante excepción anterior al commit intenta rollback y propaga el error. Si el rollback también falla, su error se omite; se conserva el error original y SQLite debe resolver el journal al reabrir.

`Statement.Row` acepta los códigos SQLite ROW/DONE y convierte los otros en `StorageException`. `Checkout.Confirm` guarda primero la solicitud durable, llama al commit y archiva la pendiente antes de devolver. La UI espera ese resultado antes de vaciar el carrito o anunciar guardado. No se encontró una ruta normal que anuncie éxito antes del commit. El estado «Guardando» es progreso, no confirmación.

En modo rollback SQLite utiliza journal y sincronizaciones para la atomicidad; EXTRA añade protección respecto de FULL al eliminar el journal en modo DELETE. Esto depende de que SO/almacenamiento respeten las operaciones de sincronización. No prueba por sí solo la salud del dispositivo. Fuentes oficiales consultadas con consultas públicas genéricas: [atomicidad SQLite](https://www.sqlite.org/atomiccommit.html), [PRAGMA synchronous](https://www.sqlite.org/pragma.html#pragma_synchronous).

### UUID, solicitudes e idempotencia

`Checkout` crea `Guid.NewGuid()` una sola vez por intento nuevo. `IntentJournal.Save` serializa identidad, fecha UTC y snapshots a un archivo temporal exclusivo, usa WriteThrough/Flush(true) y lo renombra a `pendiente.json` antes de iniciar SQL. Una pendiente existente conserva el mismo contenido. El borrador anterior al primer intento no se guarda.

`Domain/Sale.cs` calcula SHA256 sobre representación binaria canónica con versión, UUID, UTC y todas las líneas en orden (código, nombre, precio y cantidad). La venta es un snapshot inmutable. `sales.id` es clave primaria y `BEGIN IMMEDIATE` serializa escritores: mismo UUID/contenido devuelve la venta previa; mismo UUID/contenido distinto se rechaza. La lectura recalcula fingerprint y total, sin depender del catálogo vigente.

El lease de perfil evita dos instancias normales sobre el mismo perfil. Las pruebas con ocho escritores sobre la misma clave comprueban adicionalmente la idempotencia del repositorio. **Crear otra venta manualmente genera otro UUID y puede duplicar una operación humana**: la protección no compara ventas por similitud.

### Excepciones y almacenamiento

Si falla guardar la solicitud, no se inicia el commit. Si falla SQLite, no se entrega recibo y se conserva la pendiente. Si el commit termina pero se pierde la respuesta o falla archivar la pendiente, la venta puede estar guardada aunque la pantalla no confirme: se debe reintentar la misma solicitud. La UI comunica esa incertidumbre y bloquea edición de una pendiente. Los logs son de mejor esfuerzo y no cambian el resultado de la venta.

La apertura comprueba application_id, versión 1, quick_check, claves foráneas y conciliación encabezado/líneas. `CheckIntegrity` añade integrity_check. Una base corrupta, ajena o de versión desconocida se rechaza; no existe reparación automática. `Validate` no verifica exhaustivamente el DDL ni recalcula todos los fingerprints: estos se comprueban al reconstruir cada venta. No equivale a una auditoría contra modificación maliciosa.

### Respaldos y restauración

`Recovery/SqliteBackup.cs` usa la API nativa SQLite de backup, no una copia del archivo activo. Exige finalización correcta, valida destino y genera manifiesto con SHA256, versión, fecha, cantidad y suma. `RestoreToNew` exige manifiesto/hash/esquema, valida la copia fuente, rechaza destino existente, copia a un destino nuevo, fuerza flush, compara hashes y ejecuta integridad completa. La suite restaura efectivamente; no se limita a verificar que exista un archivo. La técnica corresponde a la [API oficial de backup](https://www.sqlite.org/backup.html).

Los campos SALES/TOTAL/UTC del manifiesto se escriben, pero el restaurador no los concilia explícitamente; valida principalmente hash/esquema y consistencia interna. SHA256 detecta alteraciones accidentales, no autentica al autor. Los respaldos son manuales y locales: no hay política automática de frecuencia/retención ni protección contra pérdida del disco completo. El snapshot excluye una solicitud pendiente todavía no confirmada.

## 3. Ejecuciones y evidencias

Rutas relativas a la raíz del proyecto:

- **S**: `Evidencias/Alfa01_Pruebas_20261113_180616_f740c198bec64a439814827339672bee/`. `pruebas.txt`: **83 PASS**, `resultado.json`: exitCode **0**.
- **A**: `Evidencias/Alfa01_Auditoria_20261113_180609_42295a651edd4fe085b2dbe14fbce080/`. `complementarias.txt`: **24 PASS**, `resultado.json`: exitCode **0**.
- Build compartido: `Alfa01/Builds/20261113_180615_b3f7d96e31ae48c5b74b9eb2870bdcfd/`; compilaciones y `fuentes.json`. El complemento se compiló dentro de A junto a las mismas fuentes, entrypoint AuditRecoveryTests, x86, optimizado y advertencias como errores; config existente copiada sin modificar.
- Conservación: A/`hashes_antes.json`, `hashes_despues_r2.json`, `conservacion_r2.json`. El hash inicial no incluye el nuevo test, que aún no existía.
- Bases, respaldos y perfiles ficticios preservados en S/`DatosFicticios` y A/`DatosFicticios`. Los logs de procesos hijos están en los escenarios correspondientes de S. Ningún destino fue el perfil manual.

La suite se ejecutó con `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa01\Scripts\Probar.ps1`. Bypass fue solo del proceso, conforme al comando autorizado del proyecto, sin cambiar políticas persistentes. Para reproducir el complemento, compilar todos los `Alfa01/src/**/*.cs` más `Alfa01/tests/AuditRecoveryTests.cs`, referencias System.Windows.Forms/System.Drawing/System.Runtime.Serialization y `/main:AuditRecoveryTests /platform:x86`; pasar como argumentos una ruta nueva dentro del proyecto y la ruta absoluta a ReliabilityTests.exe del mismo build. Conservar su App.config como configuración del ejecutable.

Incidencias de ejecución conservadas: el primer intento de invocar directamente Probar.ps1 fue bloqueado por política de scripts; se usó luego el comando autorizado anterior. La primera compilación complementaria falló por pasar la ruta relativa con barras `/` al compilador legado; A/`compilacion.txt` conserva el error. Se corrigió usando ruta absoluta, sin cambiar código: A/`compilacion_r2.txt`, compilación y ejecución exitosas. A/`conservacion.json` contiene un resultado inválido del comparador por enumeración de array JSON en PowerShell; **queda sustituido por conservacion_r2.json**, que compara los 24 elementos individualmente y confirma cero cambios. Esas incidencias de herramientas no son fallos de persistencia ni se presentan como PASS.

## 4. Matriz de resultados

| Caso | Estado | Método y evidencia |
|---|---|---|
| 1.000 ventas ficticias | PASS | A: flujo Checkout completo, solicitud durable/commit/archivo; 1.000 encabezados, 2.000 líneas y sumas de $4.760.000 tanto en encabezados como líneas. Recuperación de los 1.000 UUID/fingerprints. |
| Reintento mismo UUID | PASS | S y A: una venta, sin líneas extra; contenido distinto rechazado. S: ocho escritores, solo uno registra inicialmente. |
| Múltiples líneas | PASS | S: 2 y 100 líneas, snapshot histórico; A: 100 líneas persistidas y recuperadas. |
| Cantidades y totales límite | PASS | S: rechaza cero/negativos, cantidad 1.000, precio fuera de rango, 101 líneas y exceso agregado; cantidad 999 exacta. A: precio/cantidad mínimos y total máximo exacto $1.000.000.000.000 guardado y releído. |
| Excepción entre insertos | PASS | S: inyección después del encabezado, cero encabezados/líneas y pendiente conservada; reintento exitoso. |
| Interrupción antes del commit | PASS | S: after-header y before-commit con 100 líneas/cache pequeña, hijo termina con Environment.Exit(51), sin retorno normal ni Dispose; al reabrir no hay venta parcial. |
| Interrupción después del commit | PASS | S: after-commit, venta completa presente sin respuesta; reintento recupera una sola venta. |
| Preservar ventas ya confirmadas | PASS | A: cada interrupción anterior tiene una venta previa independiente; su UUID y fingerprint siguen idénticos después del fallo y de reconciliar. |
| Recuperación desde proceso nuevo | PASS | S y A: hijo nuevo `resume` carga pendiente y confirma/reconcilia; exit 0. A: finalmente dos ventas íntegras por escenario, sin duplicación. |
| Escritura fallida | PASS | S: base ficticia solo lectura, lock con timeout y excepción inyectada; sin recibo falso y pendiente preservada. SQLITE_FULL real mediante límite de páginas de la base, sin llenar disco físico; cero ventas/líneas parciales. |
| Integridad SQLite | PASS | S y A: integrity_check, foreign_key_check y conciliación de totales; después de fallos, 1.000 ventas y restauración. |
| Restauración real | PASS | S: snapshot anterior a otra venta restaura solo el contenido esperado, activo intacto, destino existente y manifiesto ausente rechazados. A: restaura 1.000 ventas y 2.000 líneas, compara todos los UUID/fingerprints e integridad. |
| UI confirma solo después de almacenar | PASS | S: formulario propio invisible, fallo conserva carrito/pendiente; reintento limpia después del commit; doble confirmación y edición bloqueadas. No prueba apariencia. |
| Rechazo de datos dañados/incompatibles | PASS | S: base inválida conservada byte a byte, ajena/versión desconocida y pendiente corrupta rechazadas; base faltante no regenerada. |
| Fallo de log | PASS | S: no oculta error de almacenamiento ni crea una venta; logger informa Failed sin lanzar. |
| Corte de energía, fallo SO/controlador/disco | NO VERIFICADO | Terminar un proceso propio no reproduce estas condiciones; no se apagó ni alteró el equipo. |
| I/O físico parcial, fallo exacto dentro del COMMIT/fsync | NO VERIFICADO | Los checkpoints están antes/después del COMMIT, no dentro de operaciones del VFS. FULL simula falta de páginas, no todo SQLITE_IOERR. |
| Caída durante renombrado/archivado de solicitud o backup/restore | NO VERIFICADO | Se revisó código, pero no se interrumpió en cada operación de archivos. |
| Uso prolongado, bases grandes y hardware destino | NO VERIFICADO | Esta ejecución no certifica Lenovo, desgaste, salud de disco ni carga sostenida. |

Total de aserciones automatizadas: **107 PASS, 0 FAIL en las ejecuciones completadas**, con ambos exit codes comprobados. Los NO VERIFICADOS anteriores siguen abiertos; no se cuentan como aserciones aprobadas.

## 5. Riesgos detectados y correcciones propuestas

No se reprodujo pérdida de una venta confirmada, duplicación por reintento de la misma clave ni éxito prematuro en los escenarios ejecutados. Persisten estas limitaciones:

1. **Prioridad alta — operaciones entre archivos y SQLite.** No constituyen una transacción conjunta. El diseño resuelve el intervalo commit/respuesta mediante UUID, pero faltan fallos dirigidos en Save/Archive y renombrados. Proponer checkpoints específicos y pruebas de reinicio sin editar la base manual. Flush del archivo no certifica persistencia de metadatos de directorio ante corte eléctrico.
2. **Prioridad alta — respaldo externo y recuperación operativa.** Copias en el mismo disco no sobreviven a su pérdida. Definir frecuencia, retención, destino independiente autorizado y procedimiento ensayado; no se configuró un servicio ni se transfirieron archivos. Cuantificar cuántas ventas posteriores al último backup podrían perderse.
3. **Prioridad media — validación del respaldo.** Conciliar explícitamente SALES/TOTAL y esquema esperado, verificar fingerprints de todo el snapshot y probar manifiesto alterado/backup truncado. Un fallo puede dejar copia parcial o archivo sin manifiesto: se conserva como fallido, sin limpieza ni promoción automática.
4. **Prioridad media — diagnóstico.** El log guarda tipo/HResult, pero no el código SQLite de StorageException; rollback/finalize/close omiten sus códigos de error. Proponer registro técnico acotado de etapa/código y pruebas dirigidas de SQLITE_IOERR, sin payload comercial.
5. **Prioridad media — tamaño y rendimiento.** Inicio valida sumas de toda la base; Recent realiza varias consultas por venta y las lecturas de inicio van por hilo UI. Medir volumen/latencia y crecimiento de archivos de solicitudes/logs antes de ampliar alcance. El límite visual de 20 no significa pérdida del resto.
6. **Operación humana.** Una venta ingresada de nuevo recibe otro UUID. Preservar la instrucción de reconciliar la misma pendiente ante incertidumbre y validar el procedimiento con el usuario. No se implementaron nuevas funciones de interfaz.

## 6. Decisión y siguientes acciones

**Sí: continuar ALFA 0.2 en laboratorio sobre esta base es razonable.** La atomicidad, la idempotencia, la preservación de ventas confirmadas ante interrupción de proceso y la restauración real tienen evidencia automatizada nueva. No hace falta cambiar arquitectura para resolver los pendientes identificados.

Antes de ampliar significativamente el alcance: priorizar fallos dirigidos en journal/archivo/restauración, diagnóstico de I/O y procedimiento de respaldos independientes; repetir en hardware destino y realizar ensayo prolongado con volumen creciente. Mantener estas suites como puerta de regresión. Las pruebas de energía/almacenamiento requieren un laboratorio específico y autorización independiente, no apagar este equipo.

La prueba manual es consistente con la carga automática prevista. No demuestra recuperación ante cualquier avería. Esta decisión autoriza técnicamente continuar el desarrollo experimental; **no constituye aceptación comercial, tributaria ni autorización para cobrar con ALFA 0.1**.
