# ALFA 0.4.1 — interfaz administrativa y entrega

14/11/2026. Incremento independiente en Alfa041. Alcance: navegación, Reportes e IVA. No se inició ALFA 0.5. No se modificaron Eleventa, Excel original, reglas comerciales, persistencia ni modelos tributarios.

## Ejecución

Inicio exacto en este equipo:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa041\IniciarLaboratorio.cmd`

Ejecutable:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa041\Entrega\0.4.1-laboratorio\DondeMonin.Alfa041.exe`

Assembly 0.4.1.0. Mantener dentro del árbol completo del proyecto; las rutas de scripts y perfiles son relativas a la raíz copiada. Perfil propio `Alfa041/Perfiles/Ficticio`: verificado con tres productos y cero ventas después de tres inicios/cierres. Se conserva Framework 4.8.1/x86 y SQLite nativo existente. Sin instalaciones, red, servicios, pagos ni documentos tributarios. NO APTO PARA PRODUCCIÓN.

## Protección y auditoría

Evidencia de protección **P**: `Evidencias/A041_8a95c5575e8247728f404547ea6c741b/`. `protegidos.json` registra 998 archivos anteriores de Alfa01–Alfa04 y Documentacion, incluidos perfiles y reportes de esos árboles. `conservacion_final.json`: 998 archivos, cero diferencias. Los históricos de Evidencias permanecieron en su lugar; solo se crearon carpetas nuevas y el puntero nuevo de esta revisión.

`P/Alfa04Recuperable` conserva una copia completa de Alfa04 anterior a la regresión: fuentes, pruebas, ejecutables, exportaciones y perfiles. No ejecutar esa copia sobre sus perfiles de evidencia: recuperar en una carpeta nueva si fuera necesario. Es copia local en el mismo disco, no respaldo físico independiente. Manifiestos de copia y entrega quedan en P. No se copiaron los perfiles anteriores a Alfa041.

La comparación SHA256 de las 19 fuentes de producto (`P/comparacion_fuentes.json`) identifica cuatro archivos diferentes: Version.cs y UI/Program.cs, UI/ProductsForm.cs, UI/ReportsForm.cs. Las otras 15 fuentes, incluidas dominio, checkout, SQLite, backups, catálogo, SalesReports y TaxSnapshot, son idénticas. No hubo cambio de esquema, tasa, clasificación, algoritmo, precio histórico ni exportador CSV.

## Resultado de interfaz y composición

Se conservan los formularios existentes como vistas incrustadas: `TopLevel=false`, sin borde, `Dock=Fill` en un contenedor común. Es una composición incremental de WinForms; evitó convertir masivamente formularios a UserControls y conservó Shown, carga asíncrona y las pruebas anteriores. La barra común permanece visible. Ventas conserva su borrador, Productos su editor y Reportes/IVA sus fechas/resultados al alternar. Una instancia por módulo; cerrar explícitamente una vista permite recrearla. No se abren ventanas administrativas superpuestas. Los diálogos de búsqueda/importación/confirmación siguen siendo modales cuando la operación lo requiere.

F1 Ventas; F6 Productos; F7 Reportes; F9 IVA. F1 desde Reportes, IVA y Productos vuelve al ticket; Esc desde Reportes/IVA hace lo mismo. Los atajos comerciales de la principal no operan mientras Ventas está oculta. El cierre de la principal se rechaza durante almacenamiento, consulta/exportación o trabajo de Productos. Se mantiene un loop UI real; solo consulta/exportación se ejecutan en trabajadores y la continuación actualiza controles en UI.

Reportes presenta total vendido y conteo de operaciones, filtros de día/mes/rango, tablas de operaciones, producto/precio y detalle histórico, exportación CSV y estado vacío explícito. Montos es-CL, fechas legibles e identificador corto en la tabla principal. El UUID completo permanece en el detalle y CSV; el corto no es clave única. No se ocultan líneas por cambiar el catálogo. Se conserva el límite visual de 500 filas por tabla; totales y CSV son completos dentro del límite del servicio de 100000 líneas.

IVA presenta bruto, afectas, exentas, sin clasificación, base neta imponible estimada, IVA contenido estimado y reserva administrativa estimada. Impuesto definitivo NO DETERMINADO siempre visible. Advertencias de laboratorio y clasificación incompleta permanecen fuera de las pestañas; zona, UTC, fecha de solicitud, tasas congeladas, redondeo y reserva están en Detalles del cálculo. No se asignó clasificación a productos reales ni se trataron desconocidos como exentos. Consultar nuevamente tras vender o modificar fechas; no hay actualización automática.

Consultas con error eliminan el resultado exportable, vacían las tablas y muestran un mensaje comprensible; los detalles de excepción quedan en logs. No se publican nombres internos de excepciones de consulta en el estado principal.

## Pruebas y evidencia

Regresión inicial sobre Alfa04: `Evidencias/Alfa04_Pruebas_20261114_150214_a188ef676b784dfbb722161ba82575f1/`: 311 comprobaciones principales PASS, todos exit 0. Los scripts generaron otro build y bases ficticias únicas, conservando la entrega previa.

Suite final **S**: `Evidencias/Alfa041_Pruebas_20261114_150852_6fb8deda94cc406c8c281eb5e9d4065f/`. Build exacto entregado: `Alfa041/Builds/20261114_150849_aa57687d69b14b2494d4c84b84d8d8f6/`. Stdout, stderr y exit code por ejecutable; resultado global exit 0.

| Suite | Aserciones principales | Resultado |
|---|---:|---|
| ReliabilityTests | 83 | PASS / exit 0 |
| SalesUiTests | 43 | PASS / exit 0; fixture 0.2 con runner real |
| CatalogTests | 64 | PASS / exit 0 |
| CatalogUiTests | 18 | PASS / exit 0; integración actual adaptada |
| AuditRecoveryTests | 24 | PASS / exit 0; 1000 ventas, 2000 líneas y recuperación |
| ReportsTests | 62 | PASS / exit 0 |
| ReportsUiTests | 246 | PASS / exit 0 |
| Total | 540 | PASS en este alcance |

Los 246 de UI incluyen 200 aserciones de alternancia repetida: no representan 246 escenarios independientes. Los tests 0.1–0.4 se conservan; solo se adaptó en pruebas de UI la localización de vistas, la navegación y el nuevo estado vacío. Los hijos heredados no se suman dos veces.

ReportsTests conserva casos independientes de vacío, múltiples operaciones, límites UTC/día/mes y DST de Chile, históricos tras editar catálogo/tasa, clasificaciones mixtas/desconocidas, redondeo decimal AwayFromZero, reserva, idempotencia, commit incierto, CSV completo y protegido contra fórmulas/rutas externas/sobrescritura, BUSY, concurrencia, migración y backup/restore. Añade 20 pares de consultas del mismo servicio para Reportes/IVA y compara los bytes completos de SQLite antes y después de 40 consultas: idénticos. No hay ventas añadidas por consultar.

ReportsUiTests usa Application.Run y CheckForIllegalCrossThreadCalls, registra FirstChance y detiene ante NRE/ObjectDisposed. Verifica cuatro aperturas/cierres de Reportes, 32 alternancias Hoy/Mes con DataGridView, venta ficticia confirmada al volver a Ventas, cierre ocupado rechazado, heartbeat durante BUSY, CSV deshabilitado tras error y recuperación posterior. Verifica composición sin TopLevel, F1/F6/F7/F9/Esc, 100 vueltas Ventas/IVA sin acumular formularios y reapertura con venta/IVA intactos. Resultado: 341 eventos de grid, cero violaciones de propietario y cero excepción crítica detectada por esas guardas. BUSY esperado se conserva con pila y log; no es una ejecución sin excepciones de ningún tipo.

Capturas propias en `S/ReportsUiTests_DatosFicticios/`: Reportes e IVA a 1366×768 y 800×600; Productos integrado a 1366×768, 1024×768 y 800×600; Ventas a 800×600. Inspección visual realizada de Reportes 1366 y las tres vistas a 800. A 800 los filtros se distribuyen en dos líneas y Productos conserva desplazamiento horizontal para columnas adicionales. Es comprobación geométrica y visual de laboratorio, no aprobación humana, prueba de todo DPI ni certificación Lenovo.

Métricas de esta ejecución: 40 consultas pequeñas en 31 ms; 200 cambios Ventas/IVA en 1149 ms; working set antes 54849536 bytes (~52,3 MiB), después 55427072 (~52,9 MiB), 510 handles al terminar. No se observa acumulación de formularios en ese recorrido. No es un benchmark de jornada ni prueba de ausencia de fugas a largo plazo. La métrica de inicialización impresa por ReliabilityTests pertenece a su fixture histórico, no se atribuye a esta principal.

Smoke del ejecutable de entrega en `P/smoke_entrega.txt`, resultado exit 0: tres aperturas/cierres normales del binario real, con comprobación de PID/ruta propia. `P/perfil_entrega.txt` y resultado exit 0: tres productos ficticios, cero ventas, demostraciones tributarias esperadas y reporte vacío. `P/entrega_sha256.json` identifica binarios entregados.

Las pruebas se ejecutaron localmente sin llamadas a servicios ni recursos remotos. La revisión de fuentes no encontró clientes de red; las URLs de XlsxImport son identificadores XML. No se desconectó el adaptador ni se cambió firewall: corte físico de conectividad en hardware destino sigue pendiente. Se conserva la operación local por diseño y por pruebas sin uso de internet.

## Incidencias preservadas

En esta revisión hubo fallos de construcción documentados en Builds: un script de edición leído sin BOM no encontró texto acentuado; compilación previa a completar ReportsForm no encontró ReturnToSales; se corrigió el formato del Guid abreviado con ToString antes de Substring. Una ampliación de pruebas repitió una variable local, corregida renombrándola. La primera suite 0.4.1 llegó a 273 aserciones previas a UI y falló en una aserción que todavía exigía Consulta completa para un resultado vacío; se adaptó a Sin ventas confirmadas, conservando la comprobación de resultado listo. Evidencia fallida `Evidencias/Alfa041_Pruebas_20261114_150514_7720ccc8dfbb46dea5c734ed03bc2e76/`. Repetición específica posterior: 38 PASS/exit 0 en `Evidencias/A041_UI_a6abb86ae92c4718b61d27fef588ec36/`; dos suites posteriores también quedan conservadas. El primer comando de compilación de smoke usó una ruta relativa que csc interpretó incorrectamente; se repitió por ruta absoluta y se comprobaron salidas. Ninguno de esos intentos se contó como PASS.

Los antecedentes SalesUiTests.exe, PaintPrivate/acceso cruzado del harness y 0xE0434352 permanecen en sus documentos y evidencias originales. **0xE0434352 no se declara corregido ni explicado causalmente.** La incidencia GetChildCount de accesibilidad de Framework, reproducida en ALFA04, tampoco se declara resuelta por este diseño. Esta suite no recorre objetos accesibles obsoletos ni certifica lectores de pantalla. Ver `ALFA04_PRUEBAS.md` y los antecedentes de estabilidad ALFA03. No se alteró el framework ni se ocultaron excepciones para obtener PASS.

## Decisiones pendientes con Don Marco

- Aceptar legibilidad, nombres de indicadores y recorrido real de teclado en su pantalla, DPI y hardware; probar jornada prolongada.
- Elegir períodos de uso habitual y confirmar que la fecha de solicitud en zona Chile continental corresponde al día administrativo esperado, incluidas confirmaciones tardías.
- Validar con contador afectación/exención, tasa, redondeo, reserva administrativa y cómo comunicar importes desconocidos. No existe determinación del impuesto final.
- Acordar si quiere volver a consultar manualmente o solicita actualización automática futura; no implementada aquí.
- Revisar utilidad del CSV, identificador abreviado y límite visual de 500 filas antes de ampliar funciones.
- Definir respaldo independiente, recuperación operativa, energía y prueba de desconexión física en el equipo destino. No hay aceptación comercial ni autorización de producción.
