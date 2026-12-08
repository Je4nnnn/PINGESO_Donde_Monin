# Analisis de comparacion F1 / F3

Revision aditiva del 11/11/2026. Los informes historicos permanecen intactos.

La evidencia demuestra una transicion estructural de Ventas visible a Productos visible, independientemente de las etiquetas Screen. F1 estaba presentada en A en el sentido de visibilidad Win32 de TfrmVentas; no se registro el foco de teclado ni la pulsacion F1. F3 estaba presentada en B en el mismo sentido. No constituye una prueba de operaciones comerciales ni una grabacion continua de la navegacion.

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

## Seleccion y correlacion

Se buscaron todas las etiquetas en los resumen.json existentes. F1 tambien aparece en 024102_632d0c y 024515_09af12; F3 en 024204_1e58e9. Las capturas A/B son las mas recientes para cada etiqueta y C las referencia expresamente. No se eligieron por nombre de carpeta solamente.

| Dato | A | B |
|---|---|---|
| timestampUtc | 2026-11-11T05:45:45.1932973Z | 2026-11-11T05:46:02.5620662Z |
| Hora Chile (-03:00) | 02:45:45 | 02:46:02 |
| PID / nombre / sesion | 20648 / Abarrotes / 1 | 20648 / Abarrotes / 1 |
| Ejecutable | Program Files (x86)/AbarrotesPDV/Abarrotes.exe | misma ruta |
| Ventana elegida | TfrmPrin 1378186 | TfrmPrin 1378186 |
| Ventana de aplicacion / parent reportado | 2230040 | 2230040 |
| Escritorio / estacion | Default / WinSta0 | Default / WinSta0 |
| Principal | visible=true, enabled=true, maximized=true, minimized=false | igual |
| Rectangulo principal | [0,0,1920,1080] | igual |
| Descendientes / limited | 167 / false | 167 / false |
| Resultado del trabajador | exitCode=0, sin timeout | exitCode=0, sin timeout |

Mismo PID, formulario, ruta y sesion Windows: VERIFICADO en ambos registros. Continuidad de la misma instancia: fuertemente compatible por el intervalo de unos 17 segundos y los mismos 167 handles/clases/padres; no certificada de forma absoluta. Los JSON no incluyen hora de inicio ni identificador de instancia del proceso. sessionId=1 identifica sesion Windows, no una sesion comercial. El comparador solo exige PID y HWND iguales; no valida ruta, inicio o sesion por si mismo. MainWindowHandle apunta a TApplication, no al formulario funcional: no intercambiarlos.

## Resultado de los 82 cambios

| Dimension | Controles afectados |
|---|---:|
| Agregados | 0 |
| Eliminados | 0 |
| Posicion o tamano (bounds) | 0 |
| Visibilidad (visible) | 80 |
| Habilitacion (enabled) | 2 |
| Jerarquia (parent) | 0 |
| Clase | 0 |

Se recalcularon los campos parent/class/visible/enabled/bounds por handle desde A/B y se cotejaron con C. Son 82 controles cambiados, no 82 funciones, pantallas ni operaciones. La enumeracion puede cambiar de orden sin constituir cambio de jerarquia; no se compara orden Z.

Cambios por pertenencia al subarbol (formulario incluido):

| Subarbol | Cambio | Cantidad |
|---|---|---:|
| TfrmProductos | visible | 47 |
| TfrmVentas | visible | 33 |
| Comun | enabled | 2 |

Los cambios de visibilidad de TfrmVentas y sus descendientes frente a TfrmProductos y sus descendientes son los relevantes para identificar el cambio de modulo. No representan 80 acciones independientes: IsWindowVisible depende tambien de la visibilidad de los ancestros. Los controles pueden permanecer creados mientras su modulo esta oculto.

En Productos cambian 47 de sus 53 nodos; los seis restantes permanecen visible=false en A y B: TFlatComboBox 657508 y 461006, Edit 461156, TRzTabSheet 526524, TFlatPanel 395522 y TRzCheckList 461000. Esto es compatible con contenido condicional o una pestana no presentada; su causa funcional no esta verificada.

Los dos cambios enabled estan en botones de la barra comun TGPanel 460910: TdxButton 460858 pasa false a true y TdxButton 657480 true a false. Son compatibles con un indicador de modulo seleccionado/deshabilitado, pero sin etiquetas o observacion manual no se asignan definitivamente a F1/F3 ni se interpretan como permisos.

## Registro completo de cambios

V = visible, E = enabled. Valores de origen y destino extraidos de A/B, no inferidos de la etiqueta. Ver el arbol y clasificacion en [MAPA_CONTROLES_ELEVENTA.md](MAPA_CONTROLES_ELEVENTA.md).

| HWND | Clase | Subarbol | Campo | A → B |
|---|---|---|---|---|
| 264364 | TFlatPanel | TfrmProductos | visible | False → True |
| 264412 | TFlatPanel | TfrmProductos | visible | False → True |
| 329874 | TdxButton | TfrmVentas | visible | True → False |
| 329942 | Edit | TfrmProductos | visible | False → True |
| 329954 | TFlatPanel | TfrmProductos | visible | False → True |
| 330046 | TdxButton | TfrmProductos | visible | False → True |
| 330052 | TdxButton | TfrmProductos | visible | False → True |
| 330056 | TFlatPanel | TfrmProductos | visible | False → True |
| 330060 | TFlatPanel | TfrmProductos | visible | False → True |
| 330092 | TGPanel | TfrmProductos | visible | False → True |
| 395268 | TdxButton | TfrmVentas | visible | True → False |
| 395286 | TfrmVentas | TfrmVentas | visible | True → False |
| 395288 | TFlatPanel | TfrmVentas | visible | True → False |
| 395392 | TFlatPanel | TfrmVentas | visible | True → False |
| 395496 | TdxButton | TfrmProductos | visible | False → True |
| 395518 | TdxButton | TfrmProductos | visible | False → True |
| 395534 | TRzTabControl | TfrmVentas | visible | True → False |
| 395536 | TdxButton | TfrmVentas | visible | True → False |
| 395538 | TGPanel | TfrmProductos | visible | False → True |
| 395576 | TdxButton | TfrmProductos | visible | False → True |
| 395606 | TEdit | TfrmProductos | visible | False → True |
| 395610 | TRzSpinEdit | TfrmProductos | visible | False → True |
| 395612 | TFlatPanel | TfrmProductos | visible | False → True |
| 460840 | TGPanel | TfrmVentas | visible | True → False |
| 460850 | TdxButton | TfrmVentas | visible | True → False |
| 460858 | TdxButton | Comun | enabled | False → True |
| 460860 | TBambuCodigoBarras | TfrmVentas | visible | True → False |
| 460894 | TdxButton | TfrmVentas | visible | True → False |
| 460936 | TdxButton | TfrmProductos | visible | False → True |
| 460950 | TVirtualStringTree | TfrmVentas | visible | True → False |
| 460956 | TFlatPanel | TfrmVentas | visible | True → False |
| 461008 | TGPanel | TfrmProductos | visible | False → True |
| 461038 | TdxButton | TfrmVentas | visible | True → False |
| 461056 | TdxButton | TfrmProductos | visible | False → True |
| 461064 | TFlatSpinEditFloat | TfrmProductos | visible | False → True |
| 461116 | TRzPageControl | TfrmProductos | visible | False → True |
| 461130 | TdxButton | TfrmProductos | visible | False → True |
| 461158 | TFlatPanel | TfrmProductos | visible | False → True |
| 461168 | TFlatRadioButton | TfrmProductos | visible | False → True |
| 461182 | TFlatCheckBox | TfrmProductos | visible | False → True |
| 461184 | TFlatSpinEditFloat | TfrmProductos | visible | False → True |
| 524346 | TdxButton | TfrmVentas | visible | True → False |
| 526434 | TFlatPanel | TfrmVentas | visible | True → False |
| 526466 | TBambuCodigoBarras | TfrmProductos | visible | False → True |
| 526534 | TdxButton | TfrmVentas | visible | True → False |
| 526586 | TdxButton | TfrmVentas | visible | True → False |
| 526638 | TRzTabSheet | TfrmProductos | visible | False → True |
| 591914 | TFlatPanel | TfrmVentas | visible | True → False |
| 591942 | TdxButton | TfrmVentas | visible | True → False |
| 592062 | TFlatEdit | TfrmProductos | visible | False → True |
| 592148 | TFlatPanel | TfrmProductos | visible | False → True |
| 592178 | TPageControl | TfrmProductos | visible | False → True |
| 592222 | TFlatRadioButton | TfrmProductos | visible | False → True |
| 657480 | TdxButton | Comun | enabled | True → False |
| 657568 | TfrmProductos | TfrmProductos | visible | False → True |
| 657600 | TFlatSpinEditFloat | TfrmProductos | visible | False → True |
| 657602 | TFlatPanel | TfrmProductos | visible | False → True |
| 657648 | TRzSpinButtons | TfrmProductos | visible | False → True |
| 723052 | TGPanel | TfrmVentas | visible | True → False |
| 723248 | TFlatSpinEditFloat | TfrmProductos | visible | False → True |
| 723252 | TcuadProducto | TfrmProductos | visible | False → True |
| 788458 | TdxButton | TfrmVentas | visible | True → False |
| 788534 | TFlatRadioButton | TfrmProductos | visible | False → True |
| 853134 | TFlatSpinEditFloat | TfrmProductos | visible | False → True |
| 919514 | TFlatPanel | TfrmProductos | visible | False → True |
| 919536 | TdxButton | TfrmVentas | visible | True → False |
| 919700 | TdxButton | TfrmProductos | visible | False → True |
| 919800 | TTabSheet | TfrmProductos | visible | False → True |
| 985108 | TFlatPanel | TfrmVentas | visible | True → False |
| 985120 | TScrollBox | TfrmProductos | visible | False → True |
| 985330 | TFlatPanel | TfrmVentas | visible | True → False |
| 1050630 | TdxButton | TfrmVentas | visible | True → False |
| 1116078 | TGPanel | TfrmVentas | visible | True → False |
| 1116446 | TGPanel | TfrmVentas | visible | True → False |
| 1246018 | TFlatComboBox | TfrmProductos | visible | False → True |
| 1246274 | TFlatSpinEditFloat | TfrmProductos | visible | False → True |
| 1246982 | TEdit | TfrmVentas | visible | True → False |
| 1247078 | TdxButton | TfrmProductos | visible | False → True |
| 1509376 | TdxButton | TfrmVentas | visible | True → False |
| 1640312 | TdxButton | TfrmVentas | visible | True → False |
| 2492574 | TdxButton | TfrmVentas | visible | True → False |
| 5178760 | TdxButton | TfrmVentas | visible | True → False |

## Geometria y antecedentes

Ambos formularios ocupan [2,108,1918,1051], area 1916 x 943, dentro del mismo contenedor 395384: vistas alternativas sobre la misma zona, sin desplazamiento entre A/B. La barra comun TGPanel 460910 ocupa [1,66,1919,107]; la estructura es compatible con navegacion superior compacta. No se pueden asignar etiquetas por coordenadas. Los rectangulos son left/top/right/bottom de GetWindowRect, no x/y/ancho/alto, ni medidas fisicas independientes de DPI.

[RESULTADOS_INSPECCION_INTERACTIVA](RESULTADOS_INSPECCION_INTERACTIVA.md) ya registro Ventas con 33 nodos y Productos con 53, incluidas sus raices. Se cotejan ahora sus clases y geometria con las muestras historicas en el mapa adjunto. El [diagnostico anterior](DIAGNOSTICO_AUTOMATIZACION_ELEVENTA.md) documento 108 descendientes y principal visible=false; ahora son 167 y principal visible=true. Es una comparacion entre momentos distintos, no 59 altas dentro de estos 82 cambios. El [anexo anterior](ANEXO_CAMBIOS_ESTRUCTURALES_20261111.md) registro solo tres cambios de geometria en otro par, sin probar F1/F3; conserva esa validez historica.

La [especificacion propia](ESPECIFICACION_UI_DONDE_MONIN.md) propone ticket, codigo, campos y navegacion superior: las clases de boton, edicion y lista son compatibles de forma general; no comprueban columnas, nombres, acciones ni reglas propuestas. [FUENTES_Y_EVIDENCIAS](FUENTES_Y_EVIDENCIAS.md) advierte que V01/V02 son referencias de antecedentes, no grabaciones revisadas directamente. No se encontraron archivos png/jpg/jpeg en el arbol local mediante inventario de rutas. Por tanto no se hizo cotejo visual de pixeles o apariencia con capturas originales; la comparacion visual queda NO VERIFICADA. No se recuperaron recursos externos ni imagenes privadas.

## Limites

visible=false significa resultado de IsWindowVisible para esa ventana/cadena de ancestros, no inexistencia, falta de permisos ni modulo inaccesible. visible=true tampoco acredita ausencia de oclusion, foco o contenido correctamente pintado. En A/B la principal esta visible: no debe arrastrarse el diagnostico historico de principal oculta a estas muestras.

El inspector es Medium (RID 8192), no elevado ni restringido; Eleventa High (RID 12288), elevado. La lectura nativa funciono; la diferencia no invalida por si sola estos datos ni prueba que explique toda limitacion UIA/MSAA. No se probo entrada automatica ni se intenta resolver elevando. Estas dos capturas solo son native: no actualizan el resultado historico UIA de Pane genericos ni los errores MSAA E_FAIL.

No hay etiquetas funcionales, valores, filas, columnas, foco, evento de tecla, estado de seleccion de pestanas ni prueba de guardado. Los controles sin HWND pueden faltar. limited=false solo indica que no se alcanzo el limite del enumerador. La enumeracion no es un snapshot atomico. El ejecutable/ruta se verifico por la herramienta existente; no hay hash del binario comercial en A/B para autenticar build. La version 5.50 del contexto no se convierte en metadato medido por estas capturas.