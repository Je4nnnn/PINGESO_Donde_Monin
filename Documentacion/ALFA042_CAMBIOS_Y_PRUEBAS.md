# ALFA 0.4.2 — DONDE MONIN, ESTILO CLÁSICO

14/11/2026. Revisión visual independiente sobre ALFA 0.4.1. El usuario comunica evaluación favorable de Don Marco sobre 0.4.1 y solicita mayor familiaridad visual con Eleventa. No se considera esa evaluación una aprobación tributaria, autorización de producción o aceptación del diseño nuevo. ALFA 0.5 no iniciada.

## Estado de la referencia obligatoria

**Pendiente:** `ReferenciasUI/DondeMonin_Referencia_Eleventa_Clasico.png` no existe en la raíz de trabajo. La búsqueda por nombre en el escritorio tampoco la encontró. Se pidió su ubicación; no se recibió una ruta durante el desarrollo. No se inventó ni sustituyó la imagen, ni se afirmó haberla analizado. El cotejo visual obligatorio y la aceptación final de semejanza quedan pendientes de disponer de ese archivo.

Se aplicaron las características explícitas del pedido: navegación horizontal, barras azules, botones rectangulares grises, tablas compactas, selección azul, acento violeta y estado inferior. Se revisaron los mapas de controles, inventario, resultados UIA/Win32/MSAA e informe estructural consolidado existentes; documentan contenedores, vistas y familias de controles, no colores exactos, etiquetas ni semántica comercial completa. No hubo una nueva inspección de Eleventa.

## Entrega y ejecución

Ejecutable exacto:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa042\Entrega\0.4.2-laboratorio\DondeMonin.Alfa042.exe`

Inicio:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa042\IniciarLaboratorio.cmd`

Fuente: `Alfa042/src`. Assembly 0.4.2.0, x86. Conservar el proyecto completo alrededor del ejecutable: scripts y perfiles se resuelven respecto de la raíz copiada. Dependencias verificadas mediante compilación y ejecución: Framework 4.8.1, Windows Forms, System.Drawing/GDI+ y winsqlite3 del sistema ya existentes. App.config y servicios no cambiaron; no se incorporaron paquetes, DLL comerciales, instalaciones, red o servicios.

Perfil nuevo `Alfa042/Perfiles/Ficticio`: tres productos de demostración y cero ventas, comprobados después del smoke. TEST-A afecta y TEST-B exenta son asignaciones exclusivamente ficticias; TEST-C permanece sin clasificar. El perfil no contiene los 82 productos comerciales. Estos siguen preservados en el árbol histórico de Alfa03, con hashes sin cambios; no se reclasificaron, importaron de nuevo ni se usaron en pruebas. Para esta iteración no se migró automáticamente ninguna base existente.

**Laboratorio. No apto para ventas reales, pagos ni documentos tributarios.** No hay inventario operativo, corte de caja, configuración comercial ni sincronización.

## Protección y trazabilidad

Evidencia de protección **P**: `Evidencias/A042_0589d639490c40f78da3fcfaf6f23b6b/`.

- `protegidos.json` y `conservacion_final.json`: **1246 archivos anteriores, cero diferencias**, en Alfa01, Alfa02, Alfa03, Alfa04, Alfa041 y Documentacion, excluyendo archivos transitorios instancia.lock.
- `Alfa041Recuperable` conserva fuentes, pruebas, herramientas, scripts, documentación local, builds y entrega anteriores; `recuperable_sha256.json`: **229 archivos cotejados, cero diferencias**. Es copia recuperable local, no respaldo físico independiente.
- ALFA 0.4.1 estaba abierta por el operador. El primer intento de hash encontró instancia.lock ocupado y se detuvo antes de modificar código. Se conservaron ese intento y su carpeta incompleta. No se cerró la aplicación del operador, no se intentó abrir su lock ni se copió una base activa como si fuera un backup consistente. `nota_perfil_abierto.txt` explica el alcance. Las bases previas se inventariaron en `bases_previas.json` y no se sobrescribieron.
- Excel original: hash SHA256 `222763B97F4EA6711324589BE7290A7F0AE602E511E517DD28EF4FAC849E1D3D`, coincide con el antecedente histórico; solo se leyó para hash. Sin alteración ni envío externo.
- `comparacion_fuentes.json`: de 19 fuentes existentes, seis cambian (Version.cs y cinco archivos UI) y **13 conservan hashes**. Los servicios de dominio, aplicación, catálogo, SQLite, respaldo, SalesReports y TaxSnapshot son idénticos a 0.4.1. Se añade únicamente `UI/ClassicTheme.cs`. La presentación CLP usa es-CL explícito en Ventas; no cambió la aritmética.
- `entrega_sha256.json`, `verificacion_entrega_final.json` e `incremento_sha256.json` identifican entrega y fuentes; el build conserva `fuentes.json`. Los informes anteriores permanecen intactos.

## Diseño implementado

`ClassicTheme` centraliza paleta, fuentes compartidas, dimensiones comunes, estilos de botones y tablas, barras de sección e íconos. Los íconos son dibujos originales de 16×16 mediante GDI+, compartidos durante la vida del proceso; no se extrajeron recursos de Eleventa ni se descargaron bibliotecas. Las dimensiones particulares de distribución permanecen en cada vista para evitar una reescritura masiva.

La composición sigue siendo WinForms con vistas administrativas incrustadas (`TopLevel=false`, Dock Fill), una instancia por módulo y un hilo UI con Application.Run. Se conserva la separación de tareas: consultar/exportar trabaja en segundo plano y la continuación actualiza controles en UI. No cambió el motor ni el esquema SQLite.

La cabecera muestra DONDE MONIN y PUNTO DE VENTA, versión/laboratorio y línea violeta. Siete posiciones de navegación, en orden: Ventas, Productos, Inventario, Corte, Reportes, IVA, Configuración. Solo Ventas/Productos/Reportes/IVA operan. Los demás están deshabilitados, con ícono e indicación Pendiente; no ejecutan acciones. No se añadieron Clientes, Créditos, Compras o Facturas.

Ventas conserva código/Enter, cantidad, Agregar F2, Buscar F3, modificación F4/Enter, Supr, vaciado con confirmación, cobro ficticio F12, recuperación de ventas y respaldo. Ticket central con cinco columnas visibles; el índice auxiliar anterior sigue interno. Total CLP y cobro tienen zona fija independiente del scroll del ticket. Se mantiene el foco inicial en código. El inicio limita el tamaño a la zona de trabajo disponible, con mínimo de ventana 760×540. La barra inferior conserva mensajes de almacenamiento y recuperación; no se debilitaron pendientes, confirmación incierta, UUID ni reintento idempotente.

Productos conserva Nuevo, Guardar, Importar, selección para modificar, búsqueda, formulario y datos históricos. La fila seleccionada carga el editor; no se creó una operación comercial artificial para añadir otro botón. Código/identidad inmutables, precios, costo, departamento, estado y metadatos se conservan. El tipo de venta continúa en la ficha; se oculta solo su columna redundante del listado para reducir ancho. El editor pequeño usa desplazamiento vertical para identidad y existencias históricas, diferenciadas de stock operativo. Catálogo original y Excel intactos.

Reportes conserva filtros Hoy/Mes/rango, total vendido, operaciones, producto/precio, detalle histórico y CSV. Barras azules, tarjetas con borde y tablas grises reemplazan la apariencia anterior. El UUID corto es solo presentación; el completo sigue en detalle/CSV. Resumen y CSV incluyen todo el resultado validado; cada tabla conserva límite de 500 filas. Cambiar fechas o vender exige volver a consultar. No se añadió actualización automática.

IVA conserva bruto, afectas, exentas, desconocidas, neto imponible estimado, IVA contenido y reserva administrativa. Impuesto definitivo NO DETERMINADO y advertencias siguen visibles. UTC, zona, fecha de solicitud, tasa congelada y redondeo permanecen en Detalles del cálculo. Desconocido no se convierte en exento. No hay determinación oficial del impuesto ni clasificación automática de productos reales.

## Línea base y regresión final

Línea base 0.4.1: `Evidencias/Alfa041_Pruebas_20261114_165952_4366e26b0331422eab8e61058130d15e/`, **540 comprobaciones principales PASS, todos exit 0**, antes del cambio de código. Se generaron build/evidencias nuevos; no se reemplazó la entrega anterior.

Suite final **S**: `Evidencias/Alfa042_Pruebas_20261114_171139_6b144f3b891d4cf4b1132755df32f5b0/`.

Build exacto de entrega: `Alfa042/Builds/20261114_171136_46aa2a847e1544caa8fe9c9d2abc43f1/`. Cada ejecutable tiene stdout, stderr, PID y exit code en su resultado JSON. Global exit 0.

| Suite | Comprobaciones principales | Resultado |
|---|---:|---|
| ReliabilityTests | 83 | PASS / exit 0 |
| SalesUiTests | 43 | PASS / exit 0; fixture histórica 0.2 con runner real |
| CatalogTests | 64 | PASS / exit 0 |
| CatalogUiTests | 18 | PASS / exit 0; Productos/Ventas actuales |
| AuditRecoveryTests | 24 | PASS / exit 0 |
| ReportsTests | 62 | PASS / exit 0 |
| ReportsUiTests | 289 | PASS / exit 0; interfaz actual ampliada |
| Total | **583** | PASS en el alcance descrito |

Son aserciones, no 583 escenarios independientes. Se mantienen las pruebas anteriores; hijos heredados no se cuentan dos veces. SalesUiTests por sí sola no prueba la apariencia actual: las operaciones nuevas sobre la interfaz 0.4.2 se verifican en CatalogUiTests y ReportsUiTests.

La regresión preserva confirmación/commit/pendientes/idempotencia, reapertura y snapshots históricos, catálogo/importación/rollback, recuperación SQLite, respaldo/restauración con 1000 ventas y 2000 líneas, límites UTC y DST, montos mixtos/desconocidos, redondeo y CSV. Las 40 consultas repetidas de ReportsTests mantienen idénticos los bytes completos de SQLite; Reportes/IVA usan el mismo SalesReports sobre ventas confirmadas.

La ampliación de UI verifica botones pendientes deshabilitados, estilos de grid/botón, búsqueda modal actual, agregar, modificar cantidad, quitar línea, ticket de 30 productos ficticios y vaciado sin ventas. La prueba posterior confirma una venta ficticia, consulta Reportes/IVA, cierra y reabre con datos conservados. Prueba F1/F6/F7/F9/Esc, cuatro aperturas/cierres de Reportes, cambios Hoy/Mes, errores BUSY, heartbeat del loop, invalidación de resultado/exportación tras fallo y recuperación posterior. Durante consulta pendiente se rechaza el cierre; no se destruyen controles utilizados por una continuación.

Se verifican explícitamente los siete botones dentro de la ventana y total/cobro visibles con ticket extenso a 1366×768, 1024×768 y 800×600. La prueba adicional compara la altura del total de Reportes con el texto renderizado para detectar recortes. La ficha histórica se desplaza y conserva una altura legible en pantalla pequeña.

ReportsUiTests usa Application.Run, CheckForIllegalCrossThreadCalls y registro FirstChance; detecta NRE/ObjectDisposed como críticos. Final: **843 eventos de grid, cero violaciones de propietario y cero excepción crítica detectada por esas guardas**. BUSY esperado se conserva con pila y log, no se oculta ni se describe la ejecución como libre de toda excepción. El alcance no equivale a validar todos los consumidores de accesibilidad.

Smoke real en P: **tres aperturas/cierres normales del ejecutable de entrega, exit 0**. El runner solo opera su proceso nuevo y verifica PID/ruta. Chequeo de perfil entregado exit 0: tres productos ficticios, cero ventas, clasificaciones demostrativas esperadas y reporte vacío. No se probó sobre el perfil del operador ni el catálogo comercial.

## Resoluciones, rendimiento y límites

Capturas en `S/ReportsUiTests_DatosFicticios`: Ventas con 30 líneas y Productos a 1366×768, 1024×768 y 800×600; Reportes/IVA a 1366×768 y 800×600; ficha histórica desplazada a 800×600. Se revisaron imágenes de Reportes 1366 y Ventas/IVA/Productos pequeños, incluidos los recortes detectados durante desarrollo. Ver `ALFA042_COMPARACION_VISUAL.md` para antes/después.

La sesión actual informa pantalla 1920×1080, área útil 1920×1040 y 96 DPI (`P/pantalla_entorno.json`). Los tamaños de prueba son ventanas renderizadas en esa sesión, no cambios físicos de monitor ni pruebas del Lenovo. No se encontró una resolución real del Lenovo acreditada en los documentos revisados; se usan 1366×768, 1024×768 y 800×600 como referencias conservadoras. **Hardware Lenovo y DPI reales de 125/150%, multimonitor y lectores de pantalla siguen pendientes.** No se modificó el DPI, configuración global o manifiestos del sistema. Se conserva AutoScaleMode.Font y distribución con LayoutPanels, Dock y anclajes.

Mediciones de S: 40 consultas pequeñas en **29 ms**; 200 alternancias Ventas/IVA en **2274 ms**. Working set antes **55504896 bytes (~52,9 MiB)** y después **55701504 (~53,1 MiB)**; 506 handles al terminar, sin acumulación de formularios en esa prueba. No son benchmarks del Lenovo, prueba de jornada ni demostración universal de ausencia de fugas. La métrica de inicialización impresa por ReliabilityTests pertenece a la fixture histórica y no se atribuye a la principal actual.

Las pruebas se ejecutaron localmente sin servicios o acceso a internet. No se desconectó el adaptador ni se cambió firewall; prueba de desconexión física en destino sigue pendiente. No se añadió ningún cliente de red.

## Hallazgos e incidentes conservados

La primera suite clásica pasó 540 aserciones funcionales, pero las capturas mostraron contenedores más anchos que la ventana a 800×600. No se aceptó ese PASS como validación visual. Se corrigió la columna única de contenedores para usar ancho porcentual; se añadieron comprobaciones de límites para los siete botones y el cobro.

La revisión posterior encontró etiquetas de utilidades demasiado bajas, recorte del monto de Reportes y desplazamiento horizontal en la ficha pequeña. Se amplió la zona de utilidades y del resumen; la ficha pasó a un contenedor de scroll vertical. Se añadió aserción del alto real del monto. Se conservan todas las suites y capturas intermedias (170245, 170558, 170744, 170859) y las repeticiones UI A041_UI_1e244… —nombre heredado del runner, no prueba de 0.4.1—, A042_UI_b429… y A042_UI_583b… . Las imágenes intermedias defectuosas no se presentan como entrega visual aprobada.

El historial de SalesUiTests.exe, PaintPrivate, acceso cruzado del harness y **0xE0434352** permanece intacto. **No se declara resuelto definitivamente 0xE0434352 ni identificada su causa.** La incidencia GetChildCount de objetos accesibles obsoletos de Framework descrita en ALFA04 tampoco se declara corregida. No se alteró el framework ni se ocultaron excepciones para aprobar pruebas.

## Pendientes de aceptación

- Aportar la imagen obligatoria y cotejar composición, colores, proporciones y familiaridad con ella. Esta entrega es revisable, pero ese criterio visual no está completado.
- Revisión de Don Marco sobre el estilo nuevo, textos, navegación y teclado; no se inventa aceptación del incremento.
- Probar monitor/resolución real del Lenovo, DPI, teclado/lector y jornada prolongada.
- Validar con contador supuestos de fecha de solicitud/zona, clasificación, tasa, redondeo y reserva. No hay impuesto oficialmente determinado.
- Definir respaldo independiente, recuperación operativa y ensayos de energía/almacenamiento físico. La copia local no cubre pérdida del disco.
- Inventario, Corte y Configuración siguen pendientes; no implementar ni habilitar por esta revisión. Sin ALFA 0.5, sincronización, pagos ni documentos tributarios.
