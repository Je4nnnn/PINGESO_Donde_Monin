# Resultados de inspección — revisión funcional 11/11/2026

Se realizó inspección automática de lectura, no una sesión de navegación funcional completada. Eleventa permaneció minimizado en las muestras registradas; se solicitó al operador restaurarlo sin operación en curso. No se simularon interacciones supervisadas ni resultados de pantallas visibles.

## Clasificación de evidencia

| Nivel | Qué se puede afirmar |
|---|---|
| Verificado automáticamente | PID/ruta, token, escritorio, clase/estado de ventanas, 108 HWND descendientes de TfrmPrin, tres vistas UIA, anclas directas y consulta MSAA parcial. |
| Verificado mediante interacción supervisada | **Ninguna navegación nueva confirmada** en esta revisión. No hay observación de clics F1/F3 ni de cambio de pantalla. |
| Documentado mediante fuentes oficiales | Definición de vistas UIA, enumeración Win32, MSAA e integridad de entradas. Los flujos comerciales previamente documentados conservan ese nivel, no se convierten en observación actual. |
| No verificado | Pantalla F1/F3 visible, nombres/acciones de botones, columnas reales, reglas, validaciones, mensajes, menús y navegación funcional actual. |

## Ventas: estructura accesible sin datos

Clase **TfrmVentas**, HWND 395286 en la muestra. Subárbol de **33 ventanas incluyendo el formulario**: 17 TdxButton, 7 TFlatPanel, 4 TGPanel, un TRzTabControl, un TVirtualStringTree, un TBambuCodigoBarras y un TEdit, además del formulario. Todos se obtienen siguiendo relaciones nativas bajo TfrmPrin; no por recorrer una pantalla visible.

TdxButton es una clase indicativa de botón, pero no se obtuvieron etiquetas ni acciones verificables. TVirtualStringTree indica una estructura técnica compatible con tabla/lista personalizada; no se leyeron filas, columnas ni valores. TBambuCodigoBarras y TEdit no se atribuyen a un campo funcional concreto solo por su clase. UIA de cada HWND se presenta como Pane. Los 33 no son 33 elementos visibles ni inventario completo de elementos dibujados sin HWND.

Estado de acceso F1: **NO VERIFICADO mediante interacción**. No se agregaron productos, cambiaron cantidades, vaciaron tickets ni abrieron cobros. Los atajos F1 y F12 permanecen referencia documental de familia en [introducción](https://eleventa.com/aprender/conociendo-eleventa) y [cobro](https://eleventa.com/aprender/cobrando-una-venta), no pruebas locales.

## Productos: estructura accesible sin datos

Clase **TfrmProductos**, HWND 657568 en la muestra. Subárbol de **53 ventanas incluyendo el formulario**: 10 TdxButton; paneles; TPageControl/TTabSheet; TRzPageControl y 2 TRzTabSheet; TScrollBox; TRzSpinEdit/TRzSpinButtons; 6 TFlatSpinEditFloat; 3 TFlatRadioButton; TFlatEdit; TBambuCodigoBarras; TEdit; 3 TFlatComboBox; 2 Edit; TFlatCheckBox y TRzCheckList; además de TcuadProducto y formulario.

Las clases permiten preparar una ficha de controles candidatos, pero no asignar «costo», «precio», «mínimo», «impuestos» o una validación específica sin etiquetas/evidencia visual. No se leyeron valores ni composición real. La presencia de tab sheets no prueba su nombre, visibilidad o permiso.

Estado de acceso F3: **NO VERIFICADO mediante interacción**. No se abrió una consulta de producto, cambió selección, guardó formulario, importó/exportó ni alteró catálogo. F3 sigue documentado por [introducción oficial](https://eleventa.com/aprender/conociendo-eleventa), no ejecutado aquí.

## Resultados técnicos y defectos encontrados

Las consultas native/raw/control/content/msaa y anchors generaron salidas 0, sin timeout en las ejecuciones registradas. El éxito indica obtención del diagnóstico, no cobertura completa. MSAA produjo errores COM E_FAIL y su cobertura final está marcada parcial. UIA no alcanzó límites de profundidad/nodos en las vistas medidas.

El inspector nuevo tuvo una primera compilación fallida por doble referencia Accessibility. Se corrigió solo el script nuevo y se compiló después; el log fallido está en `Evidencias/Automatizacion_20261111_021404_332ca7/compilacion.txt`. Ninguna fuente del POS fue compilada ni modificada.

Pruebas de seguridad propias: salida existente rechazada preservando hash; handle ajeno rechazado; PID de otro ejecutable rechazado, con salida 1 esperada. Comparación de la misma instantánea nativa: 0 cambios. Eso comprueba el caso sin cambios; no prueba detección de una transición F1→F3 real. Las evidencias están indexadas en DIAGNOSTICO_AUTOMATIZACION_ELEVENTA y README del inspector.

No hubo acciones comerciales, cambios de configuración, capturas de credenciales/datos personales, lectura de valores o envío de imágenes. No se declararon PASS funcionales. Los demás módulos y todas las reglas observables siguen pendientes.
