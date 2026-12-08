# Diagnóstico de automatización de Eleventa — 11/11/2026

La inspección anterior alcanzaba el proceso correcto, pero el **HWND seleccionado no era el formulario que contiene los controles**. La consulta nueva identifica MainWindowHandle=2230040 como clase **TApplication**, minimizada, con rectángulo `[-32000,-32000,-31840,-31972]` y cero descendientes Win32. Las dos entradas UIA eran exactamente esa ventana y su TitleBar. Esta es una explicación comprobada de la cobertura anterior; no demuestra que Eleventa carezca de controles accesibles en su formulario real.

Este documento agrega resultados; DIAGNOSTICO_ELEVENTA y los informes anteriores permanecen como evidencia histórica. PID/handles son efímeros. No se repitieron la consolidación ni las pruebas del POS.

## Métodos anteriores y límites

El inspector original usa Get-Process.Path/MainWindowHandle y TreeWalker.ControlViewWalker. La versión Continuidad verifica ruta mediante OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)/QueryFullProcessImageName, enumera ventanas superiores con EnumWindows, consulta tokens/escritorio y obtiene UIA por handle elegido. Ambas privilegian un árbol Control View y no investigaban las clases de las ventanas candidatas ni EnumChildWindows. El script nuevo reutiliza el diagnóstico nativo original sin modificar sus fuentes.

En el Lenovo sí se midió un escritorio aislado distinto de Default. En el PC actual la consulta nueva informa **WinSta0/Default, sesión 1**, inspector Medium no restringido y Eleventa High. Se pueden consultar sus ventanas y descendientes. Por tanto no atribuir automáticamente el problema actual al antiguo sandbox. No se compararon dos ejecuciones equivalentes dentro/fuera de un sandbox actual; no se afirma ausencia absoluta de otros efectos.

## Alternativas probadas y evidencia

| Consulta | TApplication seleccionado antes | Formulario TfrmPrin, HWND 1378186 | Clasificación |
|---|---|---|---|
| EnumWindows + clases/estado/rectángulo | Minimizado, sin área funcional visible | Existe, maximizado, 1920×1080 pero visible=false en la muestra | Verificado automáticamente |
| EnumChildWindows | 0 descendientes | **108 descendientes**, sin alcanzar límite de 600 | Verificado automáticamente |
| UIA Raw View | 2 nodos: Window/TitleBar | 1 nodo raíz TfrmPrin, sin descendencia expuesta en esa muestra | Verificado automáticamente |
| UIA Control View | 2 nodos | 1 nodo raíz | Verificado automáticamente |
| UIA Content View | 1 nodo raíz | 1 nodo raíz | Verificado automáticamente |
| UIA FromHandle sobre cada HWND hijo | No aplica | 108 anclas consultadas; todas ControlType.Pane, sin errores de consulta | Verificado automáticamente; sin semántica comercial |
| MSAA OBJID_CLIENT/IAccessible | Rol cliente, 0 hijos | Raíz con 2 hijos accesibles; errores COM al ampliar | Verificado automáticamente, cobertura parcial |

El nodo raíz se incluye en todas las vistas por diseño del inspector; no se interpreta como prueba de que cumpla el filtro. Más profundidad de UIA por sí sola no arregla el resultado: no se llegó al límite en estas vistas. La enumeración Win32 aporta estructura que el recorrido UIA no estaba proporcionando.

Evidencias nuevas:

- `Evidencias/Automatizacion_20261111_021415_4abd93`: comparación completa de TApplication.
- `Evidencias/Automatizacion_20261111_021441_a9299b`: formulario TfrmPrin; native/raw/control/content/msaa.
- `Evidencias/Automatizacion_20261111_021531_936f3b/anchors.json`: consulta directa a 108 HWND hijos.
- `Evidencias/Automatizacion_20261111_021610_cb2593/msaa.json`: repetición con HResult y cobertura parcial corregida; `threadDesktop=Default`.
- `Evidencias/Automatizacion_20261111_021650_7ab89f/windows.json`: descubrimiento independiente sin seleccionar automáticamente MainWindowHandle.
- `Evidencias/Automatizacion_20261111_021233`: capacidades locales, subárboles, pruebas de rechazo y hashes de inspectores previos.

La primera salida MSAA del formulario indicaba partial=false aun con errores de nodo. Era un defecto del indicador nuevo: se corrigió en la herramienta nueva y se conserva ese intento. La repetición 021610 marca **partial=true** y registra HResult **0x80004005 (E_FAIL)**, que **no es E_ACCESSDENIED**. No atribuir ese código genérico a permisos como causa demostrada.

## Tecnología y permisos: qué sabemos

Clases observadas: TApplication, TfrmPrin, TfrmVentas, TfrmProductos, TdxButton, TPageControl/TRzPageControl, TFlatEdit, TFlatComboBox, TVirtualStringTree y otras. Sus nombres son consistentes con interfaz de familia VCL y componentes personalizados: **inferencia por estructura observable**, no identificación mediante descompilación ni certificación del compilador, lenguaje o versión de librerías. UIA reporta framework Win32 y paneles genéricos, no 108 controles con roles/nombres útiles.

La [documentación de Microsoft distingue las tres vistas UIA](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-tree-overview); cambiar de vista solo cambia el filtro de elementos expuestos. [EnumChildWindows enumera también descendientes](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumchildwindows), por lo que 108 no significa 108 hijos directos. [GetParent puede devolver owner en una ventana superior](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getparent); TfrmPrin está asociado a TApplication, pero no aparece como hijo de esta última en EnumChildWindows. No confundir ownership con jerarquía de controles.

La diferencia Medium/High sigue siendo una barrera potencial de accesibilidad y una limitación documentada para inyectar entradas: [SendInput solo permite destinos de igual o menor integridad](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput). **No se ejecutó SendInput**, ni una prueba de clics/teclas a ciegas. No se elevó el inspector, no se cambió uiAccess/UAC ni se reinició Eleventa. El resultado no permite separar aún cuánto se debe al estado minimizado/oculto, a los proveedores personalizados o a integridad.

## Herramientas gráficas y vía visual

Inspect.exe ya está instalado en `C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x86\inspect.exe` y variante x64. Su presencia está comprobada; uso gráfico contra Eleventa NO VERIFICADO. [Microsoft documenta modos UIA y MSAA](https://learn.microsoft.com/en-us/windows/win32/winauto/inspect-objects). No se instaló Accessibility Insights. Si el operador usa Inspect normal, debe limitarse a propiedades estructurales del objetivo; no guardar ni transmitir el panel completo, que puede mostrar nombres/valores privados. No elegir acciones, foco programático ni cambios.

WinRT OCR está disponible y anuncia idiomas es-ES y es-MX. Tesseract no aparece en PATH; no se buscó una ausencia absoluta ni se instaló. System.Drawing puede cargarse, condición necesaria para una posible captura local; **no prueba que una captura sea correcta**. No se tomaron imágenes crudas ni se reconocieron productos del catálogo.

La captura/OCR local es una alternativa condicional cuando la ventana esté restaurada y haya un procedimiento para excluir datos personales/comerciales innecesarios. Las coordenadas requieren resolución, DPI, foco, estado modal y validación visual antes/después; no son identificadores estables. Estando minimizada no permiten analizar la pantalla. Además no eluden UIPI. La alternativa útil hoy es **operador navega + inspector nativo registra estructura**, con notas genéricas y referencias oficiales separadas.

## Resultado y límite pendiente

Funciona la identificación nativa, el descubrimiento de la ventana candidata, la jerarquía Win32 y las consultas estructurales acotadas. UIA y MSAA pueden consultarse, pero no ofrecen todavía semántica suficiente para navegación automática segura. TfrmVentas/TfrmProductos existen como estructuras instanciadas; eso no verifica sus operaciones. Falta restaurar manualmente y capturar F1/F3 visibles, sin venta ni edición. El análisis funcional no está completado.
