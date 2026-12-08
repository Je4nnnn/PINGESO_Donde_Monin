# Plan de análisis sistemático de módulos — revisión 11/11/2026

Prioridad inmediata: confirmar formulario visible y estrategia de observación antes de implementar POS definitivo. No repetir consolidación, prototipo ni pruebas de dominio. Leer el diagnóstico de automatización y `Herramientas/InspectorEleventa/Diagnostico/README.md` para comandos reproducibles.

## Próxima sesión gráfica

1. Operador restaura Eleventa desde su barra de tareas, sin cerrar/reiniciar el proceso. Si hay operación en curso, solicitud de acceso/fondo o diálogo desconocido, dejarlo intacto y detener el recorrido. No elevar nada.
2. Operador deja F1 Ventas solo si es seguro y no hay ticket activo. Ejecutar descubrimiento por PID y elegir formulario verificado por clase/handle, no MainWindowHandle automáticamente.
3. Capturar native/raw/control/content/msaa/anchors con `-Screen F1_VENTAS`. Registrar visibilidad y estado de ventana para contrastar con la muestra minimizada. La etiqueta Screen es declaración del operador.
4. Anotar únicamente etiquetas genéricas de navegación, botones y encabezados; nunca copiar filas, precios, nombres de clientes, importes de caja, credenciales o datos de licencia. Un dato ocultado no cuenta como campo verificado.
5. El operador abre F3 Productos como navegación, sin Nuevo/Guardar/Eliminar, importación/exportación ni edición. Si el acceso abre un formulario o selección que pudiera modificar datos, no actuar y documentar el estado. Capturar de nuevo con `-Screen F3_PRODUCTOS`.
6. Comparar los native.json con CompararCapturas.ps1. Añadir un anexo nuevo con el contexto manual, resultado, límites y evidencia. No considerar un cambio de geometría como prueba de regla comercial. Conservar ambas instantáneas.

El inspector compila y ejecuta en una consola normal, fuera de Codex si hace falta. No cambia desktop ni token, no requiere instalaciones y no inicia Eleventa. Si el árbol sigue sin semántica estando visible, continuar por Win32 + observación manual; no intentar superar High con elevación/uiAccess.

## Ficha por pantalla/estado

Registrar: identificador de revisión y evidencia, versión, PID/handle efímeros, clase/estado visible, módulo declarado y cómo se llegó, etiquetas genéricas verificadas, candidatos de tipo, tabla/encabezados sin contenido, botones/menús, atajos documentales frente a observados, estado anterior/posterior, operación de consulta permitida y límite pendiente. Clasificar cada hallazgo como automático, interacción supervisada, oficial o no verificado. Una clase técnica no certifica un flujo ni el guardado de cambios.

## Orden de cobertura

| Orden | Módulo | Objetivo de lectura | Acciones excluidas en esta instalación |
|---|---|---|---|
| 1 | F1 Ventas | Ticket vacío, acciones, navegación, estructura de tabla; sin seleccionar productos reales | Agregar/cobrar/cancelar operación, cambios de cantidades/precios, movimientos de caja |
| 2 | F3 Productos | Navegación y formulario vacío si ya está presentado; etiquetas genéricas y estados | Guardar/borrar/crear, editar valores, promociones, importar/exportar |
| 3 | Inventario | Accesos, filtros y encabezados sin leer saldos/productos | Agregar/ajustar, cambiar mínimos/máximos o stock |
| 4 | Corte y reportes | Estructura y navegación de consultas autorizadas, sin extraer cifras | Abrir/cerrar turno, enviar/imprimir/exportar información real |
| 5 | Créditos/Clientes | Solo presencia y accesos genéricos si el operador puede evitar datos personales | Abrir cuentas/listados con personas, abonos y modificaciones |
| 6 | Compras/Facturas | Solo presencia, relación funcional documental y uso declarado | Órdenes/recepción, emisión tributaria, timbrado, comunicaciones |
| 7 | Configuración/usuarios/respaldo/servicios | Documentación oficial y etiquetas seguras que no expongan secretos | Cambiar opciones/permisos, ejecutar copia/restauración/actualización, conexiones |

No recorrer módulos por cubrir una tabla si exponen información privada inevitablemente. La negativa o imposibilidad de observar una pantalla se registra sin inferir ausencia funcional.

## Estrategias alternativas y decisión

| Vía | Situación actual | Condición para avanzar |
|---|---|---|
| Win32 nativo | Funciona para clases/jerarquía y geometría | Formulario visible y contexto manual; cobertura de controles sin HWND pendiente |
| UIA Raw/Control/Content | Consultables pero pobres en estado minimizado | Repetir solo tras cambio de visibilidad; no aumentar límites por rutina |
| MSAA | Raíz accesible, errores E_FAIL al ampliar | Evaluar en pantalla visible; no atribuir error a permisos sin evidencia |
| Inspect normal | Instalado, no probado gráficamente | Operador inspecciona objetivo sin acciones ni copia de propiedades privadas |
| Captura/OCR local | OCR/idiomas detectados, sin ensayo de imagen | Zona segura y exclusión de datos antes de persistir; prueba local con contenido ficticio |
| Coordenadas/entrada automática | No probadas, Medium→High con UIPI | No usar a ciegas ni como bypass; mantener navegación humana bajo restricciones actuales |

Registrar cambios estructurales con instantáneas, no con vigilancia continua. El comparador detecta cambios de geometría/estados, no píxeles/texto. Capturas futuras deben ser locales y revisadas; no hay captura automática segura de datos comerciales implementada. Tampoco se garantiza lectura OCR por tener idioma instalado.

## Criterio de cierre

F1/F3 solo se consideran documentados funcionalmente tras una observación supervisada identificada que permita relacionar acciones y estados con evidencia sin datos sensibles. Reglas que impliquen escritura esperan un entorno independiente, ficticio y restauración comprobada. Esta sesión resuelve un error de selección de ventana y aporta estructura; no completa los módulos, validaciones ni mensajes de Eleventa.


## Anexo de continuidad F3/F4 — 11/11/2026

La revisión posterior incorpora evidencia estructural de Inventario: TfrmInventario 1114974 visible bajo TfrmPrin 1378186, PID 20648, sesión Windows 1. F3 más reciente válida: Automatizacion_20261111_024602_0c9c38; F4: Automatizacion_20261111_030146_973966. CompararCapturas.ps1 terminó con salida 0 y 73 diferencias: 21 altas, 47 controles de Productos que pasan a ocultos, 2 cambios de habilitación y 3 de geometría; sin bajas o cambios de padre/clase entre controles conservados. Inventario tiene 21 nodos (16 visibles y 5 ocultos); no se verificaron sus acciones comerciales.

Este anexo actualiza el estado estructural previo; conserva el alcance histórico de los apartados anteriores. EF08 ahora tiene vista local estructural verificada, mientras agregar/ajustar, bajos, reportes, movimientos/kardex, permisos y reglas siguen pendientes. No cambia la aprobación de requisitos del POS.

Detalle y siguiente procedimiento: [ANALISIS_COMPARACION_F3_F4](ANALISIS_COMPARACION_F3_F4.md), [MAPA_INVENTARIO_ELEVENTA](MAPA_INVENTARIO_ELEVENTA.md) y [ESTADO_MODULOS_ELEVENTA](ESTADO_MODULOS_ELEVENTA.md). No se modificaron evidencias anteriores ni se consultó Eleventa en esta revisión.