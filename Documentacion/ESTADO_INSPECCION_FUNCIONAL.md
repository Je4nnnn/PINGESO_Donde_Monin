# Estado de inspeccion funcional

Revision aditiva 11/11/2026. Complementa los informes historicos sin reescribir sus resultados.

| Comprobacion | Estado | Alcance |
|---|---|---|
| Inspecciones A/B | PASS tecnico corroborado | exitCode 0, JSON presente, sin timeout; no PASS comercial |
| Mismo PID/ruta/sesion Windows/formulario | VERIFICADO | PID 20648, sesion 1, TfrmPrin 1378186 |
| Misma instancia sin reinicio | Compatible; no certificada | Falta hora de inicio/identificador de instancia |
| Ventas presentada en primera captura | VERIFICADO estructuralmente | TfrmVentas visible=true; Productos false; principal visible y no minimizada |
| Productos presentada en segunda captura | VERIFICADO estructuralmente | TfrmProductos visible=true; Ventas false |
| Foco de teclado en F1 / pulsacion F1 o F3 | NO VERIFICADO | No hay foco/evento de entrada; Screen es declaracion |
| Transicion Ventas → Productos | VERIFICADO entre instantaneas | Inversion de visibilidad y 2 botones comunes cambian enabled; no cronologia continua |
| Etiquetas, acciones y reglas comerciales | NO VERIFICADO | Roles por clase; sin lectura de datos o ejecucion de acciones |
| Comparacion visual con imagenes originales | NO VERIFICADO | No hay png/jpg/jpeg locales inventariados; V01/V02 solo antecedentes |
| Otros modulos | Pendiente | Presencia de clase no prueba acceso ni funcionalidad |

La condicion solicitada de marcar F1 como NO VERIFICADO si solo existe la etiqueta no aplica a la visibilidad estructural: A contiene evidencia independiente de TfrmVentas visible y TfrmProductos oculto. Si «activa» exige foco/seleccion visual confirmada por operador, esa acepcion sigue NO VERIFICADA. Falta una nota contemporanea del operador que confirme pantalla Ventas y foco, correlacionada con el ID/hora de captura, sin datos comerciales. No es necesario ejecutar ventas ni abrir cobro para ello.

## Decision para continuar

SI hay evidencia suficiente para continuar la exploracion estructural de otros modulos mediante navegacion manual del operador y el inspector existente. No hay evidencia suficiente para cerrar el inventario funcional, automatizar operaciones ni convertir candidatos del proyecto en requisitos aprobados.

Para cada modulo siguiente: operador presenta manualmente una vista sin operacion en curso; registra nota generica de modulo/ruta y hora, luego captura con herramienta existente desde consola normal. Correlacionar PID, ruta, HWND, sesion y estado principal visible/no minimizado; contrastar formulario visible y ocultamiento del anterior. Repetir captura de retorno permite reforzar reversibilidad. Para certificar continuidad estricta falta un registro autorizado de hora de inicio de proceso; no se creo otro inspector. No elevar permisos ni eludir aislamiento. Si una vista exige editar o ejecutar operacion comercial, dejar pendiente.

Conservar dos niveles separados: mapa tecnico verificable por clases/padres/rectangulos/estados y ficha funcional por etiquetas genericas observadas con seguridad. No asignar «precio», «costo», «guardar» o «cobrar» a un HWND solo por ubicacion o tipo. No leer filas ni valores privados.

## Restricciones vigentes

Los indicadores visible=false de controles inactivos o pestanas ocultas no indican errores automaticamente; visible=true no garantiza foco ni ausencia de oclusion. La integridad sigue Medium para inspector y High para Eleventa: la enumeracion nativa funciona, la cobertura UIA/MSAA previa sigue limitada y no se demostro una causa unica. PASS tecnico no acredita funcionamiento comercial. No se altero Eleventa, productos, bases, configuracion o fuentes del prototipo; no se hicieron ventas ni nuevas inspecciones en esta revision.

Detalle completo: [analisis](ANALISIS_COMPARACION_F1_F3.md) y [mapa y arbol](MAPA_CONTROLES_ELEVENTA.md).

## Evidencias y procedencia

- A (F1 declarada): [native.json](../Evidencias/Automatizacion_20261111_024544_5b98a9/native.json), [resumen.json](../Evidencias/Automatizacion_20261111_024544_5b98a9/resumen.json).
- B (F3 declarada): [native.json](../Evidencias/Automatizacion_20261111_024602_0c9c38/native.json), [resumen.json](../Evidencias/Automatizacion_20261111_024602_0c9c38/resumen.json).
- C: [comparacion de 82 cambios](../Evidencias/Automatizacion_cambio_20261111_024614_8a404f.json), registrada 02:46:14 -03:00.
- Metodo revisado: [InspectorAvanzado.cs](../Herramientas/InspectorEleventa/Diagnostico/InspectorAvanzado.cs) y [CompararCapturas.ps1](../Herramientas/InspectorEleventa/Diagnostico/CompararCapturas.ps1). Solo se leyeron archivos existentes; no se ejecuto ninguno de estos inspectores ni el comparador.

SHA256 de las fuentes principales (calculados para esta revision):

| Archivo | SHA256 |
|---|---|
| Evidencias/Automatizacion_20261111_024544_5b98a9/native.json | 7B9EB08902CB72ED5C60BA75B9CE9C9F1E5ABAF96B0FD65C166D0E3457F185B9 |
| Evidencias/Automatizacion_20261111_024602_0c9c38/native.json | 8291426A64ABBC8A2364F2622C740AF16EA3E644B57DD0FED36D056C800F2618 |
| Evidencias/Automatizacion_cambio_20261111_024614_8a404f.json | E7E0D7D7029D779CD354F22F15EE68D900243CABC0EE3CD49F286C3D7BFD18CA |

## Anexo de continuidad F3/F4 — 11/11/2026

La revisión posterior incorpora evidencia estructural de Inventario: TfrmInventario 1114974 visible bajo TfrmPrin 1378186, PID 20648, sesión Windows 1. F3 más reciente válida: Automatizacion_20261111_024602_0c9c38; F4: Automatizacion_20261111_030146_973966. CompararCapturas.ps1 terminó con salida 0 y 73 diferencias: 21 altas, 47 controles de Productos que pasan a ocultos, 2 cambios de habilitación y 3 de geometría; sin bajas o cambios de padre/clase entre controles conservados. Inventario tiene 21 nodos (16 visibles y 5 ocultos); no se verificaron sus acciones comerciales.

Este anexo actualiza el estado estructural previo; conserva el alcance histórico de los apartados anteriores. EF08 ahora tiene vista local estructural verificada, mientras agregar/ajustar, bajos, reportes, movimientos/kardex, permisos y reglas siguen pendientes. No cambia la aprobación de requisitos del POS.

Detalle y siguiente procedimiento: [ANALISIS_COMPARACION_F3_F4](ANALISIS_COMPARACION_F3_F4.md), [MAPA_INVENTARIO_ELEVENTA](MAPA_INVENTARIO_ELEVENTA.md) y [ESTADO_MODULOS_ELEVENTA](ESTADO_MODULOS_ELEVENTA.md). No se modificaron evidencias anteriores ni se consultó Eleventa en esta revisión.