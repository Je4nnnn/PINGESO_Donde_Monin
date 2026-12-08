# ALFA 0.3 — auditoría de advertencias e incidentes de UI

Fecha: 14/11/2026. Alcance: revisión de informes, registros y código existentes, conciliación de advertencias y repetición focalizada de pruebas ya compiladas. **No se implementaron funcionalidades, no se recompiló ni modificó el producto y no se usaron bases comerciales en pruebas.**

## Dictamen

**No recomiendo dar por cerrada la auditoría ni aprobar todavía el paso a nuevas funcionalidades.** El tratamiento técnico de las advertencias está comprobado y no impide por sí solo el laboratorio, pero queda pendiente confirmar la causa exacta del fallo de pintura de DataGridView y verificar la correlación del incidente identificado como `0xE0434352`.

Puede continuarse el diagnóstico y las correcciones en laboratorio, conservando la versión actual. Esto no es una declaración de fallo en producción ni una aprobación comercial. Los 232 PASS anteriores no cierran automáticamente los dos incidentes.

| Asunto | Estado | Alcance del dictamen |
|---|---|---|
| Conteo y clasificación de las 101 advertencias | **RESUELTO** | Conciliación exacta por causa y ubicación, sin categorías residuales |
| Tratamiento técnico de mayoreo cero y existencias desconocidas | **RESUELTO** | No se usan como venta gratuita o inventario operativo |
| Significado comercial de esos valores y del identificador de 11 dígitos | **PENDIENTE** | Validación de Don Marco; no corrección automática del Excel |
| Acceso de UI desde ThreadPool en el harness | **RESUELTO**, en el recorrido ensayado | Violación identificada en traza; runner corregido y regresión focalizada satisfactoria |
| Orden de SetCompatibleTextRenderingDefault | **RESUELTO** | Configuración trasladada antes de crear ventanas; pruebas posteriores pasan |
| Causa exacta de NullReferenceException en DataGridView.PaintPrivate | **PENDIENTE** | No hay prueba causal directa que permita cerrar esa excepción individual |
| Incidente concreto `0xE0434352` y su relación con los anteriores | **NO VERIFICADO** | Falta registro correlacionable; el exit histórico comprobado es otro código |
| Ausencia universal de futuras recurrencias | **NO VERIFICADO** | Las repeticiones finitas solo acreditan los recorridos ejecutados |

## Evidencias y conservación

Se usan estas abreviaturas, con rutas relativas a la raíz del proyecto:

- **D:** `Evidencias/Alfa03_Desarrollo_20261114_020345_402b6b1f7fcc4a2f9790559106011be4/`.
- **F:** `Evidencias/Alfa03_Pruebas_20261114_022631_06a4a0bc2d5042c483d438c7bab4368c/`.
- **A (esta auditoría):** `Evidencias/Alfa03_AuditoriaPendientes_20261114_025634_baea1df9ffa04f55a7a158efd65a997b/`.

Informes anteriores revisados: ALFA03_CATALOGO_ANALISIS, ALFA03_IMPORTACION_RESULTADOS, ALFA03_PRUEBAS y continuidad. Se preservan sus conclusiones históricas; este informe **matiza** la afirmación general anterior de que todos los errores estaban corregidos: hay corrección del runner y no recurrencia observada, pero no cierre causal completo de PaintPrivate/0xE0434352.

A contiene hashes previos/finales, conciliación de advertencias, referencias de filas sin identificadores comerciales, consultas de eventos y resultados nuevos. No se modifica Excel original, perfiles anteriores, catálogo preparado, fuentes, binarios ni evidencias históricas. La verificación final de hashes está en A/conservacion_final.json. No hubo interacción con Eleventa.

## 1. Las 101 advertencias

La conciliación se hizo leyendo todas las líneas ADVERTENCIA del informe privado existente `Alfa03/DatosPrivados/analisis_catalogo_validado.txt`, contrastándolas con la lectura estructurada privada y con las condiciones del lector. Resultado en A/advertencias_conciliadas.json: **82 + 6 + 6 + 6 + 1 = 101**, otras causas 0.

Son 101 eventos sobre 82 productos, no 101 productos inválidos. Los 82 ya tienen el aviso de mayoreo; las otras categorías se superponen a ese conjunto. No se reproducen en este informe códigos, descripciones ni precios comerciales completos.

| Causa | Cantidad y ubicación en Sheet1 | Gravedad para ALFA 0.3 | Acción y estado |
|---|---|---|---|
| P. Mayoreo igual a cero | **82**, E2:E83 | **Baja/informativa**: no existe cobro a mayoreo y no se sustituye P. Venta | Tratamiento **RESUELTO**. Significado del cero **PENDIENTE** del cliente; no asumir «sin configurar» ni «venta gratis» |
| Existencia desconocida '-' | **6**, G28:G33 | **Baja para venta simulada**, media si se usara como stock | Conservación histórica **RESUELTA**; significado y futura regularización **PENDIENTES** |
| Inv. Mínimo desconocido '-' | **6**, H28:H33 | **Baja ahora**, media para futuras alertas de inventario | Igual: mantener desconocido; no convertir a cero. **PENDIENTE** del cliente |
| Inv. Máximo desconocido '-' | **6**, I28:I33 | **Baja ahora**, media para futuras reglas de inventario | Igual: no inventar máximos. **PENDIENTE** del cliente |
| Identificador numérico de 11 dígitos no compatible con longitudes GTIN admitidas | **1**, A38 | **Baja como código interno TEXT**; media antes de exigir lectura/validación GTIN | Conservación literal **RESUELTA**. Naturaleza del código **PENDIENTE** del cliente. Se debe precisar la interpretación del aviso, no corregir el dato sin fuente |

Las seis filas 28–33 tienen guion en los tres campos: **18 celdas desconocidas de seis productos**, no 18 existencias negativas. A/filas_observadas_sin_identificadores.json documenta esa comprobación. El registro de A38 es textual y tiene longitud 11; no se publica su valor aquí.

### Qué está efectivamente resuelto por código

- En `Alfa03/src/Catalog/XlsxImport.cs:53`, HistoricalQuantity devuelve null para vacío/guion. Las líneas 138–141 generan las categorías conciliadas. Stock/mínimo/máximo se conservan en import_rows como texto histórico; no se descuentan en ventas.
- El mayoreo cero conserva el valor opcional 0, pero `SaleStore.Catalog` consulta **p.price**, no wholesale (`Alfa03/src/Persistence/SaleStore.cs:107`). El dominio exige precio de venta positivo. Esto explica por qué el aviso no implica una venta a cero.
- BarcodeChecksum solo admite longitudes 8/12/13/14. El disparador del aviso admite códigos numéricos de 8 a 14 dígitos. Por eso un código de **11** dispara la advertencia aun cuando **no es posible evaluar un checksum GTIN de ese formato**. No se demostró un dígito de control erróneo en un GTIN válido.

La frase del aviso «sin checksum GTIN válido» mezcla longitud no aplicable con checksum incorrecto. **Corrección documental necesaria:** describir A38 como identificador de 11 dígitos cuyo formato GTIN no está establecido. Se recomienda distinguir esas causas en una futura corrección del aviso; en esta auditoría no se cambió código ni dato. No rellenar ceros, recalcular un dígito o cambiar A38 por conjetura.

### Qué exige al cliente y qué no debe corregirse automáticamente

1. Confirmar si P. Mayoreo=0 tiene un significado comercial o carece de configuración; hasta entonces se conserva y no se utiliza para cobrar.
2. Aclarar qué representa '-' en G/H/I28:33 y qué fuente fechada podría sustituirlo si se incorpora Inventario en otro incremento. El Excel original permanece intacto; cualquier corrección posterior debe quedar trazada en una copia/revisión autorizada.
3. Confirmar si A38 es un código interno o un código de barras que deba contrastarse con otra fuente/lector. La auditoría no demuestra que esté mal.

Las 19 existencias numéricas cero, los 24 productos Insumos y los siete departamentos **no son nuevas categorías dentro de las 101 advertencias**. Tampoco prueban disponibilidad actual, exclusión o permiso de venta comercial. No hay una corrección obligatoria de los 82 registros que pueda inferirse solo de esos avisos.

## 2. Incidentes de SalesUiTests

### 2.1 Separación de registros y códigos

| Registro histórico | Hecho verificable | Estado |
|---|---|---|
| D/baseline_ui_timeout.json y Alfa02_SalesUiTests_resultado.json | Harness original bloqueado; proceso propio finalizado y exit -1. Ese -1 no identifica una excepción CLR | Terminación documentada; causa de ese bloqueo **NO VERIFICADA** individualmente |
| D/SalesUiTests_v2_2_resultado.json y SalesUiTests_v2_2_error.txt | PID 18824, build 021219_8dbcf861e9b94b1aa03ba0507bdba3e0; NullReferenceException en DataGridViewTextBoxCell.PaintPrivate; exit **-1073740771**, convertido sin signo a **0xC000041D** | Fallo confirmado; cierre causal **PENDIENTE** |
| D/ui_thread_error.txt y ui_thread_resultado.json | InvalidOperationException: acceso a SearchProduct desde otro hilo; UpdateControls → ConfirmSale.MoveNext → ThreadPool; también timeout; exit 1 | Violación confirmada; corrección del harness **RESUELTA en pruebas** |
| D/SalesUiTests_inicial_error.txt y resultado | SetCompatibleTextRenderingDefault se invocó después de crear IWin32Window; exit 1 | **RESUELTO** mediante orden de inicialización |
| Código `0xE0434352` señalado en el encargo | No se encontró literal ni equivalente decimal de 32 bits en los archivos revisados; no se obtuvo un evento correlacionable del proceso | Incidente concreto **NO VERIFICADO** |

`0xE0434352` es un código genérico de excepción CLR; no identifica por sí mismo el tipo administrado ni su causa. Microsoft indica examinar objeto, tipo, mensaje y pila para diagnosticarlo ([documentación oficial](https://learn.microsoft.com/en-us/shows/inside/e0434352)). No demuestra por sí solo un Framework faltante, una base corrupta ni un defecto de DataGridView.

El exit 0xC000041D y un eventual evento CLR 0xE0434352 **podrían pertenecer al mismo episodio**, pero no son numéricamente el mismo código. No hay evidencia suficiente para afirmar o negar esa correlación aquí. La consulta de Application/Error 1000 se restringió a AppName=SalesUiTests.exe: devolvió «no se encontraron eventos». Está registrada en A/consulta_eventos_resultado.json. Esto no demuestra que el evento nunca existiera: no cubre otros nombres, registros .NET 1026 no aportados, eventos eliminados o fallos sin registro conservado.

### 2.2 Causa identificada y corrección real

La traza de acceso cruzado sí identifica una operación incorrecta: la continuación de ConfirmSale terminó modificando controles desde ThreadPool. El harness previo ejecutaba formularios y DoEvents sin mantener un Application.Run exterior. La hipótesis de pérdida del contexto de sincronización alrededor de los diálogos es coherente con ese código y con el resultado al cambiar el runner.

La corrección aplicada previamente está en `Alfa03/tests/LegacyUiEntry.cs`:

- STA y Application.Run(new ApplicationContext()) con ejecución de la suite en Idle del hilo UI.
- Configuración de render antes de crear ventanas.
- CheckForIllegalCrossThreadCalls=true y UnhandledExceptionMode.ThrowException: **no se desactivó la detección ni se suprimió el error**.
- La copia de SalesUiTests mueve únicamente la inicialización de render al runner; la comparación con Alfa02 muestra las mismas aserciones. El fixture Program.cs de Alfa02 conserva su hash respecto de la fuente original.

No hubo un parche específico en DataGridView.PaintPrivate, ni captura de NullReferenceException para ocultar la pintura. El ejecutable de producto ya utiliza Application.Run(form) (`Alfa03/src/UI/Program.cs:333`); el cambio principal descrito corresponde al entorno de pruebas, no a una nueva funcionalidad o una reparación demostrada del framework.

### 2.3 Qué no permite cerrar la causa de DataGridView

La pila de PaintPrivate conservada contiene marcos de pintura de Windows Forms, pero no identifica el objeto/celda que estaba nulo ni la escritura concurrente que lo produjo. La excepción de acceso cruzado se capturó **en otra ejecución**. No hay dump, traza de hilos/contextos del mismo fallo ni reproducción controlada que conecte ambos eventos.

Por tanto, **el acceso cruzado es una causa probable del fallo de pintura, no una causa exacta demostrada**. La pérdida del contexto exactamente al salir de un diálogo tampoco fue trazada paso por paso. Las formulaciones previas de «errores corregidos» deben entenderse con este límite. El asunto individual PaintPrivate queda **PENDIENTE**, aunque no haya recurrido en los recorridos posteriores.

## 3. Pruebas específicas de no recurrencia observada

No se usó el total 232 como argumento de cierre. Se comprobaron estos escenarios y límites:

| Evidencia | Recorrido relevante | Resultado y alcance |
|---|---|---|
| D/LegacyUiBaseline.txt y resultado | Fuentes históricas 0.2 + runner corregido; F3 modal, búsqueda, edición/capturas, fallo controlado, reintento y respuesta perdida | 43 principales PASS, exit 0. Aísla la corrección del runner sin requerir cambiar la UI anterior |
| F/SalesUiTests.txt y resultado | Mismas aserciones con servicios evolucionados; commit perdido y reconciliación, tres reaperturas y pendiente en otro proceso | 43 principales PASS, exit 0; es la **UI histórica como fixture**, no toda la pantalla 0.3 |
| A/SalesUiTests_1, _2 y _3 | Tres ejecuciones independientes del mismo binario final, con tres árboles de datos ficticios nuevos; mismos casos anteriores | **43 PASS en cada ejecución, exit 0 y stderr vacío en las tres** |
| F/CatalogUiTests y A/CatalogUiTests_1 | UI real 0.3: importación, edición/estado, abrir/cerrar Productos modal F6, venta simulada, captura y reapertura | **18 PASS** anteriores y **18 PASS** repetidos, exit 0; no hay acceso cruzado detectado |

En SalesUiTests se incluyen explícitamente «F3 abre búsqueda modal», mensajes UI durante espera de escritura, reintento después de fallo y «commit con respuesta perdida», seguidos de reconstrucción de filas/historial. Hay DrawToBitmap durante pruebas geométricas. **No equivalen a una reproducción dirigida del objeto nulo dentro de PaintPrivate**, ni a una prueba prolongada de repintado bajo carga.

CatalogUiTests verifica la UI 0.3 con detección de accesos cruzados y loop real, pero **no combina exactamente F3 de búsqueda con todos los fallos asíncronos/repintados del harness histórico**. Esa cobertura específica sigue **NO VERIFICADA** en la ventana 0.3. No se modificó un test para aparentar que ya existía.

Las repeticiones de A usan el build `Alfa03/Builds/20261114_022628_0026b3f815164e67ba2ee1f1facdb130`, sin recompilar. SHA256 de SalesUiTests.exe: `E100549859B1FFDCECD097D261D47576C0EAB26B7320330F270FB532BDA70A49`. A/repeticiones_focalizadas.json registra PID, fecha, código y stderr de cada proceso. Se ejecutaron solamente procesos propios con datos ficticios; no se finalizó ninguno por fallo en estas cuatro ejecuciones.

## 4. Condiciones para cerrar la aprobación de laboratorio

1. **Incidente CLR:** obtener el registro seleccionado con fecha/PID/ruta/versión y pila administrada, y correlacionarlo con los logs. Si no existe, mantener NO VERIFICADO; no sustituirlo por un PASS global ni recomendar instalaciones/cambios de Windows a partir del código genérico.
2. **PaintPrivate:** conseguir una reproducción/traza acotada del fallo y demostrar su relación con la afinidad de hilo u otra causa. Instrumentar solo pruebas propias si se autoriza continuar ese diagnóstico; conservar el caso que fallaba y una regresión que lo cubra.
3. **UI 0.3:** ejecutar de forma dirigida búsqueda F3, cierre modal, guardado fallido, commit sin respuesta y repintado/reconstrucción sobre la ventana actual, con loop real y control de hilos activado. Pasar ese caso mejora evidencia, pero no reemplaza por sí solo la identificación causal del incidente original.
4. **Cliente:** documentar el significado de los seis grupos de guiones, mayoreo y A38 antes de darles un uso comercial nuevo. Esas validaciones no exigen alterar ahora el catálogo histórico ni bloquear los ensayos ficticios existentes.

**Decisión final: aprobación global PENDIENTE.** Las advertencias están conciliadas y su manejo actual es seguro dentro del alcance ensayado; la corrección del runner está verificada en sus casos. No está justificado declarar completamente resueltos PaintPrivate y 0xE0434352. Continuar únicamente diagnóstico/verificación de laboratorio antes de aprobar nuevos incrementos. **ALFA 0.3 no se declara apta para producción.**
