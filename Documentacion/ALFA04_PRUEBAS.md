# ALFA 0.4 — pruebas, incidencias y evidencia

14/11/2026. Exclusivamente procesos propios y bases ficticias nuevas. No pruebas sobre Excel original, CatalogoMarco, bases manuales previas o Eleventa. PASS significa el resultado acotado descrito, no certificación comercial ni inexistencia universal de excepciones.

## Entrega y protección

Build de entrega: `Alfa04/Builds/20261114_044606_67302fb4d2784aa5be4b5a00f52061ba/`. Ejecutable `Alfa04/Entrega/0.4.0-laboratorio/DondeMonin.Alfa04.exe`, SHA256 `3195A3576D2E5A282D0B468CB2BFC75413EA704FB3E129E8759BDABC83BDC67A`, assembly 0.4.0.0. Los recorridos externos usaron esa entrega, no otro build.

Evidencia base **E**: `Evidencias/A04_701c857d37f545198d648e73e85e7492/`. Hashes individuales antes/después: **658 archivos, cero diferencias** en el alcance de esta sesión (`protegidos.json`, `conservacion_final.json`). Además se revalidó el manifiesto histórico de **671 archivos, cero diferencias** (`conservacion_manifiesto671.json`): son alcances distintos, no una reducción/pérdida de 13 archivos. Excel SHA256 `222763B97F4EA6711324589BE7290A7F0AE602E511E517DD28EF4FAC849E1D3D` y entrega 0.3 SHA256 `CC357F133652FA9095F6C260461A280B156FB053E09D7005CCE8CD220FE58DDE`, sin cambios.

## Regresión inicial y suite definitiva

Inicial 0.3: `Evidencias/Alfa03_Pruebas_20261114_043502_aa63f1f10df84dc1a8641429779e0c60/`, **232 PASS, todos exit 0**, antes de implementar. Nuevos builds únicos, históricos conservados.

Suite definitiva 0.4: **S** = `Evidencias/Alfa04_Pruebas_20261114_044609_7b4f1e68328e4a28a49e8ecedc1aa9d8/`. Cada ejecutable tiene stdout, stderr y `_resultado.json` con PID, build y salida. `resultado.json` global: **exit 0**.

| Suite | Comprobaciones principales | Resultado |
|---|---:|---|
| ReliabilityTests | 83 | PASS, exit 0. Dominio/commit/journal/SQLite y fixture UI 0.1 conservados |
| SalesUiTests | 43 | PASS, exit 0. Fixture UI 0.2 y runner corregido con loop real; no se confunde con un recorrido del exe 0.4 |
| CatalogTests | 64 | PASS, exit 0. Catálogo/importador/migración/rollback/históricos/respaldos |
| CatalogUiTests | 18 | PASS, exit 0. Productos/Ventas actuales, crear/editar/activar/reabrir |
| AuditRecoveryTests | 24 | PASS, exit 0. 1000 ventas/2000 líneas, restauración y procesos propios interrumpidos antes/después de commit |
| ReportsTests | 41 | PASS, exit 0. Casos nuevos enumerados debajo; hijo de reapertura tiene su salida propia |
| ReportsUiTests | 38 | PASS, exit 0. UI actual con Application.Run real y comprobación entre hilos |
| **Total principal** | **311** | **PASS de las aserciones de esta suite**; no incluye ni borra incidencias externas posteriores |

Los hijos de suites heredadas pueden imprimir comprobaciones adicionales; no se sumaron de nuevo. Cantidades son aserciones, no 311 escenarios independientes ni aprobación de cliente.

## Matriz de pruebas nuevas

| Caso | Método/evidencia | Estado |
|---|---|---|
| Sin ventas; múltiples ventas/líneas | ReportsTests; importes esperados independientes | PASS |
| Día/mes/rango inclusivo y rango inválido | Junio 2026, UTC 03:59/04:00 en extremos; límites de rango | PASS |
| DST salto y hora repetida | Zona Windows Chile; medianoche inválida 06/09/2026; dos UTC del 05/04 con fecha local 04/04 y offsets distintos | PASS |
| Totales por producto e históricos | Cambiar nombre/precio/clasificación/tasa actuales después del commit; mantener snapshot | PASS |
| Solo confirmadas / UUID | Fallo antes de commit sin filas; respuesta perdida después de commit; reintento UUID sin duplicación | PASS |
| Afectas/exentas/desconocidas | Asignaciones ficticias explícitas; legado sin metadata permanece desconocido | PASS |
| Neto/IVA/reserva y redondeo | 1190→190; dos líneas de 3→1 por venta/grupo; 50% de reserva; 100% de tasa para empate aritmético; importe 119000000000→19000000000 de IVA | PASS |
| CSV | Detalle completo, tasa congelada, códigos largos/ceros, comillas, saltos/formulas, no sobrescribir ni salir de raíz | PASS |
| Consulta concurrente | 30 commits y 20 lecturas; cada lectura concilia cantidad×importe, sin tickets parciales | PASS |
| Error SQLite | BEGIN EXCLUSIVE ficticio, BUSY visible, recuperación tras liberar | PASS |
| Migración nueva/fallida | Conflicto de tabla en copia ficticia, rollback de DDL y ventas intactas; reintento y legado desconocido | PASS |
| Backup/restore | API nativa + restauración real a archivo nuevo; conserva totales/metadata y verifica integridad | PASS |
| Proceso nuevo | ReportsTests inicia su propio exe con --probe; tres ventas recuperadas y $6950/IVA $570 | PASS |
| Ventanas modeless | Ventas sigue habilitada, confirma ticket mientras Reportes permanece abierto; luego reconsulta | PASS |
| Ciclo DataGridView | 4 aperturas Reportes, 8 alternancias día/mes por ciclo, cantidades, detalle, IVA, cierre y reapertura | PASS acotado |
| Cierre pendiente/error | Ventana y principal cancelan cierre durante consulta bloqueada; timer UI avanza, error registrado, CSV deshabilitado y consulta recuperable | PASS |
| Geometría | Capturas propias 1366×768/800×600; inspección visual de IVA 800 realizada, supuestos con scroll | PASS geométrico; teclado/DPI/hardware humano NO VERIFICADO |

`S/ReportsUiTests_DatosFicticios/excepciones_ui.txt`: tipo/mensaje/pila de BUSY esperado en trabajador y manejo UI. **341 eventos de grid**, cero violaciones de propietario registradas y cero NRE/ObjectDisposed/Unhandled en esa suite. `Perfil/Logs` contiene el registro funcional del fallo esperado. No se ocultaron las excepciones ni se cambió su comportamiento para marcar éxito.

## Ejecutable principal operado desde fuera

El driver usa únicamente los PID que crea, verifica ejecutable y ventanas, opera productos/ventas reales del POS de laboratorio y concilia SQLite después de cerrar y reabrir. Cada caso crea `DiagUi_UUID` nuevo, con tres productos ficticios, sin clasificación tributaria intencional. No son CatalogoMarco ni el perfil Ficticio de la entrega.

Tres ciclos: nueve búsquedas modales, cantidad modificada, TEST-B a 2500/2600/2700, tickets 7260/7360/7460; fallos de escritura provocados en Productos y Ventas, cierre ocupado cancelado y reintento mismo UUID. Abre Reportes e IVA en cada ciclo, consulta día/mes y verifica total acumulado, advertencia desconocidos y pagadero NO DETERMINADO. Finalmente nueva apertura y tres ventas recuperadas: **12 líneas/$22080**, precio B vigente2700, sin pendiente, integridad y UUID únicos. El driver ejecuta comprobación de datos como hijo y rechaza el escenario si falla.

| Evidencia | Resultado |
|---|---|
| `Evidencias/UI4_1264056d31ec45ca865695ce96c7233b/` | Principal independiente, **46 comprobaciones funcionales, exit 0**, sin observador; no permite afirmar ausencia de FirstChance no observadas |
| `Evidencias/UI4_afe9a104d56447eebf543198fd3ece96/` | Primer observado, 46 comprobaciones/exit0 **pero NO se acepta como ejecución limpia de excepciones**; incidencia de accesibilidad detallada debajo |
| `Evidencias/UI4_43bee1fd261f4707be7950fdbd3a8214/` | Observado con controlador ajustado, **46 PASS, exit0**, parada crítica activa, 1457 eventos propios, cero NRE/ObjectDisposed/Unhandled/accesos cruzados registrados |
| `Evidencias/UI4_53b5024a24f84377b8573ce1cba30c1f/` | Segunda repetición ajustada, **46 PASS, exit0**, otros 1457 eventos, mismos contadores críticos cero |
| `E/SmokeFicticio.txt` + resultado | Exe de entrega, **3 aperturas/cierres normales, exit0**; perfil Ficticio preparado sin ventas |
| `E/ReleaseProfileCheck.txt` + resultado | Lectura del perfil de entrega: **3 productos/0 ventas**, A afecta demo, B exenta demo, C sin asignación; reporte inicial vacío, exit0 |

Las dos trazas ajustadas registran en total **2914 eventos de controles** (no todos son Paint). Cada recorrido incluye cinco notificaciones FirstChance StorageException por propagación de los **dos fallos BUSY provocados**, no cinco errores independientes. Sin eventos de operación tras Disposed confirmado de la misma instancia; sin límite de traza alcanzado. Estadísticas reproducibles por `Alfa04/Scripts/AnalizarTrazas.ps1`; JSON con nombre único en cada carpeta.

## Incidencias preservadas y correcciones

1. **Compilación de ReportsTests:** variable local repetida en ámbito anidado, error CS0136. Evidencia `Alfa04/Builds/20261114_044054_b3b1abd649d64ab48a5a837e2bf47940/compilacion_ReportsTests.txt`. Renombrada variable del probe; no fue un fallo del POS ni SQLite.
2. **Readiness del nuevo harness UI:** en `Evidencias/Alfa04_Pruebas_20261114_044242_1617221e73a04933a87968eb98b7447a/`, FAIL «consulta inicial completa ciclo0». El test consultaba `!IsWorking` antes del Shown diferido. No había excepción del servicio. Se detuvo y cambió únicamente la espera para exigir resultado visible además de no estar ocupado, sin eliminar aserciones. Repetición específica `E/UI_r2_407d51d00c3d4307bf0ddfe4400546a6/`:38PASS/exit0; suite definitiva también38PASS.
3. **Resultado inicial de ReportsTests sin exit code recuperado:** `E/ReportsTests_r1_resultado.json` guarda exit=null por captura del supervisor PowerShell. Su stdout no basta para certificar salida; esa ejecución queda **NO VERIFICADA en exit code**. Suite definitiva:41PASS/exit0 comprobado con ProcessStartInfo.
4. **NRE de accesibilidad, nueva y diferente de PaintPrivate:** primer observado `UI4_afe9...`, PID3300/hilo1: siete notificaciones FirstChance a 07:49:33Z con pila `DataGridViewRow.DataGridViewRowAccessibleObject.GetChildCount()`. No hay PaintPrivate, violación de afinidad, ObjectDisposed ni excepción no controlada en esas trazas. No se borraron los siete registros ni se equipararon a siete caídas. La anomalía se detectó al analizar trazas después de que el escenario terminara; se detuvo la aceptación limpia de ese recorrido y no se añadieron funcionalidades después del hallazgo.

**Reproducción y ajuste de la incidencia 4:** `tests/AccessibilityLifecycleProbe.cs`, resultado/pila en E: grid propio sin SQLite; objeto accesible de fila adjunta devuelve2; tras Rows.Clear la fila tiene `DataGridView==null`, consultar su mismo objeto accesible reproduce la **misma firma GetChildCount** en UI con MessageLoop=True e InvokeRequired=False. Nueva fila adjunta vuelve a devolver2. El exit0 de esa sonda significa **excepción esperada reproducida**, NO ausencia de defecto. Confirma un mecanismo de referencia accesible obsoleta reproducible en el runtime local; no identifica por sí sola cada referencia COM del episodio externo.

El driver anterior buscaba botones/estados mediante `FindFirst(TreeScope.Descendants)`, recorriendo también filas virtuales en reconstrucción. Se sustituyó esa localización por enumeración de HWND hijos del **PID propio** y lectura de AutomationId, sin recorrer celdas/filas. No se deshabilitó accesibilidad ni se añadió catch al producto. El observador conserva FirstChance completo y ahora crea una señal de parada ante NRE/ObjectDisposed/InvalidOperation; el driver detiene el escenario y conserva traza, en vez de confiar solo en exit0.

Contraste: **mismo binario de producto** con recorrido anterior y siete notificaciones; dos repeticiones del mismo flujo con localizador ajustado y cero. Mitigación del controlador verificada en ese alcance. **Uso con lectores de pantalla o consumidores externos que retengan objetos accesibles: PENDIENTE/NO VERIFICADO**, no se garantiza que el framework carezca de este riesgo. No se cambia framework ni se parchea la UI para esconderlo. La documentación primaria describe GetChildCount como consulta de hijos accesibles ([Microsoft](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.datagridviewrow.datagridviewrowaccessibleobject.getchildcount?view=windowsdesktop-10.0)); no se presenta esa página de .NET moderno como prueba de un fix en Framework4.8.1.

`UI4_afe9.../estadisticas.json` inicial contaba notificaciones Disposed repetidas de scrollbars como operaciones posteriores; ese contador es **inválido para esa inferencia**. Se conserva y se publica estadística revisada con nombre único: considera Disposed con disposed=True y distingue notificación de operación. El revisado mantiene las siete NRE y muestra cero eventos no-Dispose posteriores a disposición confirmada. No se «corrigió» el registro para quitar excepciones.

## Pendientes y decisión

- **0xE0434352 histórico: NO VERIFICADO causalmente.** Ni la antigua causa de PaintPrivate ni GetChildCount nuevo se le adjudican sin evento/dump correlacionado. No se repitió ni modificó la evidencia antigua.
- **PaintPrivate/acceso cruzado anterior: no reproducido** en suites/casos 0.4 con loop correcto; no significa inexistencia universal. Se conserva el diagnóstico 0.3, runner estable y guardas de regresión.
- **Accesibilidad GetChildCount: reproducible en sonda; mitigada en controlador**, validación de consumidores reales pendiente. No todos los recorridos históricos son «sin excepciones».
- Jornada prolongada, energía/fallo físico, hardware Lenovo, DPI/lector y validación humana/contador: **NO VERIFICADOS** aquí. Pruebas de procesos propios no certifican resistencia a todo fallo eléctrico o disco.
- Longitud de raíces: preflight del journal en inicio; otros destinos deben validarse. No hay soporte universal de rutas largas ni cambios de políticas.

**Entrega autorizada únicamente para evaluación de laboratorio de Reportes/IVA**, con los supuestos explícitos y la incidencia de accesibilidad documentada. Conservar C#/WinForms; no hay evidencia para migración de framework. Antes de otro incremento: ejecutar el recorrido manual prioritario, revisar supuestos con Don Marco/contador y mantener gates actuales y señal crítica. No ampliar alcance comercial ni iniciar módulos adicionales por esta entrega.
