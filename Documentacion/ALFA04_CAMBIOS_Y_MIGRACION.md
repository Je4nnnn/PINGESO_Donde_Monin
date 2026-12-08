# ALFA 0.4 — cambios, arquitectura y conservación

14/11/2026. Alcance: Reportes/CSV y vista administrativa de IVA estimado, exclusivamente laboratorio. No inventario, facturación, pagos, sincronización ni reutilización de Go.

## Protección previa

Evidencia base: `Evidencias/A04_701c857d37f545198d648e73e85e7492/`. `protegidos.json` contiene hashes de ALFA 0.1/0.2/0.3, perfiles, respaldos, documentación anterior y Excel original. `Alfa03Recuperable` conserva fuentes, tests, scripts, tools, config y entrega 0.3. Los originales siguen en sus ubicaciones; no se reemplazaron las bases ni el Excel. La comprobación final se registra en `conservacion_final.json`.

Antes de programar se ejecutó la suite 0.3 intacta: 232 comprobaciones, todos los ejecutables salida 0. Evidencia `Evidencias/Alfa03_Pruebas_20261114_043502_aa63f1f10df84dc1a8641429779e0c60/`. El lanzamiento desde la copia de scripts todavía apuntaba deliberadamente a los componentes originales; no se atribuye esta ejecución a ALFA 0.4. Generó un build/evidencia **nuevos**, sin sobrescribir archivos históricos. Después se ajustaron las rutas de la copia a Alfa04.

El diagnóstico anterior `ALFA03_DIAGNOSTICO_FINAL_ESTABILIDAD.md` permanece como antecedente íntegro. Su evento 0xE0434352 continúa sin asociación causal demostrada. No se afirmó resolverlo por los nuevos PASS.

## Componentes reutilizados

Se copió C#/WinForms x86 y el Framework existente en `Alfa04`, sin copiar perfiles comerciales. Se mantienen dominio, DraftTicket, Checkout, UUID/journal/idempotencia, SQLite del sistema, catálogo/importador y Backup API. Los namespaces técnicos Alfa01/02/03 y nombre `alfa01.sqlite` se conservan por compatibilidad interna, pero la ruta operativa es **Alfa04/Perfiles**. Algunas marcas técnicas de inicialización heredadas no representan la versión del ejecutable; la UI/assembly/entrega identifican 0.4.0.

Las suites anteriores y sus fixtures se conservaron; no se quitaron aserciones. SalesUiTests utiliza el runner corregido con `Application.Run`, comprobación de acceso entre hilos y configuración anterior a crear controles. No se retornó al runner antiguo.

## Cambios de código dentro de Alfa04

| Archivo | Cambio y razón |
|---|---|
| src/Reports/TaxSnapshot.cs (nuevo) | Migración aditiva versionada, configuración validada, asignaciones de demo explícitas y snapshot tributario transaccional |
| src/Reports/SalesReports.cs (nuevo) | Lectura consistente y solo lectura, filtros Chile/DST, validación del fingerprint/importe histórico, agregación por producto/precio/descripción, IVA decimal y CSV |
| src/UI/ReportsForm.cs (nuevo) | Reportes e IVA como ventanas modeless, consultas/CSV en Task.Run, tablas acotadas, advertencias y errores manejados; controles solo en hilo UI |
| src/Persistence/SaleStore.cs | Asegurar/validar extensión y capturar metadata dentro del commit existente, antes de COMMIT; no crear un segundo guardado |
| src/UI/Program.cs | Dos botones de navegación, servicio de reportes, perfil 0.4 independiente y clasificación demo únicamente al crear Ficticio; historial con zona de negocio; guarda de cierre pendiente y preflight de longitud de archivo journal |
| src/Version.cs | Assembly/FileVersion 0.4.0.0 |
| Scripts/Compilar.ps1, Probar.ps1 | Rutas 0.4, compilar pruebas nuevas y conservar logs/exit codes; detener ante fallo |
| Scripts/Ejecutar.ps1, Restaurar.ps1 | Entrega 0.4 y perfil nuevo; nunca reemplazar destino de restore |
| Scripts/ProbarPrincipal.ps1, AnalizarTrazas.ps1 | Diagnóstico externo con procesos propios y análisis auditable de trazas |
| tests/ReportsTests.cs, ReportsUiTests.cs | Regresión funcional, temporal, monetaria, persistencia, consultas simultáneas y UI con loop real |
| tests/ExecutableSmoke.cs, ReleaseProfileCheck.cs | Apertura/cierre del exe y verificación de datos ficticios de entrega |
| tests/AccessibilityLifecycleProbe.cs | Sonda aislada de referencia accesible de fila desacoplada; diagnóstico, no una nueva función del POS |
| tools/Diagnostico/* | Copias de herramientas anteriores, adaptadas a perfiles/entrega 0.4; localización de controles propios sin recorrer filas virtuales y señal de parada ante excepción crítica |
| IniciarLaboratorio.cmd, README.md (nuevos) | Inicio reproducible y guía de laboratorio |

Domain, cálculos del ticket, ProductCatalog/importador, ProfileData, IntentJournal y SqliteBackup mantienen su implementación anterior. La única extensión del guardado es metadata dentro de su transacción; el commit sigue precediendo el recibo. La validez de snapshots monetarios conserva el fingerprint existente; la metadata tributaria es suplementaria y no cambia la identidad UUID.

## Migración de reportes v1

Conserva `sales`, `sale_lines`, `products`, catálogo v2 y `PRAGMA user_version=2`. Registro propio `report_migrations(version,applied_utc)`, versión 1. No se reutiliza ese campo de catálogo para dos historias incompatibles.

- `report_settings`: fila id=1, tasa/factor en puntos base, redondeo definido; CHECK de límites y validación al leer.
- `tax_products`: código único FK a products, tratamiento explícito/evidencia. No se llena a partir de departamentos ni Excel.
- `sale_tax`: PK UUID/posición, FK compuesta a sale_lines, tratamiento/tasa/evidencia históricos.

DDL y registro de versión en una transacción durable. Un conflicto de tabla hace rollback completo, deja las ventas anteriores y requiere diagnóstico; no se borra/regenera silenciosamente. No se rellenan snapshots faltantes con reglas actuales. Ensayado sobre copias ficticias con migración fallida/satisfactoria.

Al confirmar una venta, líneas y metadata se incorporan a la misma transacción existente. Si falla antes de commit desaparecen todos; si falla la respuesta después de commit el UUID previo recupera venta/metadata sin duplicar. El backup nativo copia también estas tablas; restore a destino nuevo conserva clasificación histórica. Validación de extensión se añade si existe su marcador, permitiendo leer/migrar copias anteriores autorizadas sin modificar originales.

## Lectura y respuesta UI

Consulta SQLite READONLY en una transacción de lectura, en trabajador, sin writes sobre ventas. Lectura termina antes de agregación/CSV. Filtra por fecha UTC amplia/local exacta y consulta todas las operaciones del período, no el límite de 20/100 del historial del POS. Máximo 100000 líneas y 3661 días entre 2000–2099; exceso produce error completo, nunca resultados parciales silenciosos. Agrupación mediante índice en memoria por código/descripción/precio; no repite cálculo comercial del carrito.

Cada tabla muestra como máximo 500 filas; resumen y CSV usan todo el resultado. La restricción visual se explica en Supuestos. Las consultas no deshabilitan Ventas; errores BUSY/validación dejan reintentar y no exportan datos obsoletos. La ventana administrativa y el principal posponen cierre normal mientras hay una tarea suya pendiente; no se ejecutan continuaciones sobre controles destruidos. No se fuerza Dispose para simular cierre normal.

CSV UTF-8 con BOM, separador `;`, valores CLP enteros invariantes, comillas/escapes y protección de texto/códigos largos/formulas. Fechas UTC y Chile con offset, UUID, detalles históricos y tratamiento/tasa/evidencia. Solo destino dentro del proyecto; no sobrescribe. Se escribe primero `.incompleto`, flush durable y se publica con Move al terminar; un fallo conserva archivo auxiliar para diagnóstico, sin presentar éxito. Es exportación administrativa local, no documento tributario.

Preflight de inicio protege el presupuesto de longitud del journal antes de operar en una raíz excesivamente larga; no cambia registro/políticas de Windows. Otros destinos auxiliares (CSV/backups) todavía pueden fallar por longitud o almacenamiento: se informa, no se certifica soporte universal de rutas largas.
