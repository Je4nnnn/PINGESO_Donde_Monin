# Mapa de controles Eleventa

Revision estructural 11/11/2026. Roles candidatos por clase nativa, sin semantica comercial confirmada. Arbol completo de TfrmPrin y sus 167 descendientes; no es inventario completo de toda la aplicacion.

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

## Clasificacion

Los recuentos incluyen los formularios en Otros. Campos/combo/editores son candidatos de entrada; no se leyo si admiten escritura. Radios y casillas se agrupan con botones de seleccion. TRzCheckList es lista candidata y TVirtualStringTree tabla/lista candidata; no se verificaron columnas. No aparece clase de menu en este arbol: su ausencia no demuestra que no existan menus dibujados o emergentes.

| Subarbol | Categoria | Cantidad |
|---|---|---:|
| TfrmVentas | Botones / seleccion | 17 |
| TfrmVentas | Campos de entrada candidatos | 2 |
| TfrmVentas | Otros controles | 1 |
| TfrmVentas | Paneles / contenedores | 11 |
| TfrmVentas | Pestanas / contenedores | 1 |
| TfrmVentas | Tablas / listas candidatas | 1 |
| TfrmProductos | Botones / seleccion | 15 |
| TfrmProductos | Campos de entrada candidatos | 15 |
| TfrmProductos | Otros controles | 2 |
| TfrmProductos | Paneles / contenedores | 15 |
| TfrmProductos | Pestanas / contenedores | 5 |
| TfrmProductos | Tablas / listas candidatas | 1 |
| Comun | Botones / seleccion | 12 |
| Comun | Paneles / contenedores | 10 |
| TfrmClientesNuevo | Botones / seleccion | 8 |
| TfrmClientesNuevo | Campos de entrada candidatos | 23 |
| TfrmClientesNuevo | Otros controles | 7 |
| TfrmClientesNuevo | Paneles / contenedores | 16 |
| TfrmClientesNuevo | Pestanas / contenedores | 2 |
| TfrmClientesNuevo | Tablas / listas candidatas | 3 |
| Todo el arbol | Menus identificados por clase | 0 |

## Clases por formulario

| Formulario | Clase | Cantidad |
|---|---|---:|
| TfrmVentas | TBambuCodigoBarras | 1 |
| TfrmVentas | TdxButton | 17 |
| TfrmVentas | TEdit | 1 |
| TfrmVentas | TFlatPanel | 7 |
| TfrmVentas | TfrmVentas | 1 |
| TfrmVentas | TGPanel | 4 |
| TfrmVentas | TRzTabControl | 1 |
| TfrmVentas | TVirtualStringTree | 1 |
| TfrmProductos | Edit | 2 |
| TfrmProductos | TBambuCodigoBarras | 1 |
| TfrmProductos | TcuadProducto | 1 |
| TfrmProductos | TdxButton | 10 |
| TfrmProductos | TEdit | 1 |
| TfrmProductos | TFlatCheckBox | 1 |
| TfrmProductos | TFlatComboBox | 3 |
| TfrmProductos | TFlatEdit | 1 |
| TfrmProductos | TFlatPanel | 11 |
| TfrmProductos | TFlatRadioButton | 3 |
| TfrmProductos | TFlatSpinEditFloat | 6 |
| TfrmProductos | TfrmProductos | 1 |
| TfrmProductos | TGPanel | 3 |
| TfrmProductos | TPageControl | 1 |
| TfrmProductos | TRzCheckList | 1 |
| TfrmProductos | TRzPageControl | 1 |
| TfrmProductos | TRzSpinButtons | 1 |
| TfrmProductos | TRzSpinEdit | 1 |
| TfrmProductos | TRzTabSheet | 2 |
| TfrmProductos | TScrollBox | 1 |
| TfrmProductos | TTabSheet | 1 |

## Cotejo con captura historica

Referencia: [native historico](../Evidencias/Automatizacion_20261111_021441_a9299b/native.json). Se comparan handles de la misma maquina como correlacion local, sin asumir identidad permanente.

| Formulario | Nodos actuales | Handles coincidentes historicos | Misma clase | Mismos bounds |
|---|---:|---:|---:|---:|
| TfrmVentas | 33 | 33 | 33 | 33 |
| TfrmProductos | 53 | 53 | 53 | 53 |

Coincidencias de geometria/tipo respaldan continuidad estructural; no certifican identidad funcional de cada campo ni transicion en la captura historica oculta.

## Arbol jerarquico completo

Orden por HWND para lectura; no representa orden Tab, Z ni secuencia de acciones. Cada linea contiene clase, HWND, V=A/B y E=A/B, rectangulo de B. En este par todos los bounds y padres coinciden. La jerarquia se reconstruye por parent, no por orden de EnumChildWindows. TfrmPrin esta asociado a TApplication 2230040 como parent/owner reportado; no se representa TApplication como contenedor visual. Ventanas superiores auxiliares de topWindows no se mezclan con los descendientes.

~~~text
TfrmPrin #1378186 V=True/True E=True/True rect=[0,0,1920,1080]
  TFlatPanel #330024 V=True/True E=True/True rect=[0,1053,1920,1080]
    TFlatPanel #395312 V=True/True E=True/True rect=[1638,1054,1733,1079]
    TFlatPanel #395396 V=True/True E=True/True rect=[1733,1054,1752,1079]
    TFourthHintPanel #395562 V=True/True E=True/True rect=[1,1054,1638,1079]
  TFlatPanel #526470 V=True/True E=True/True rect=[0,0,1920,1053]
    TFlatPanel #395384 V=True/True E=True/True rect=[1,107,1919,1052]
      TfrmVentas #395286 V=True/False E=True/True rect=[2,108,1918,1051]
        TRzTabControl #395534 V=True/False E=True/True rect=[2,211,1918,239]
          TFlatPanel #591914 V=True/False E=True/True rect=[0,209,1,210]
        TVirtualStringTree #460950 V=True/False E=True/True rect=[2,239,1918,930]
        TFlatPanel #526434 V=True/False E=True/True rect=[2,108,1918,211]
          TFlatPanel #395288 V=True/False E=True/True rect=[3,209,1917,210]
          TBambuCodigoBarras #460860 V=True/False E=True/True rect=[154,139,769,169]
            TFlatPanel #395392 V=True/False E=True/True rect=[154,139,769,169]
              TEdit #1246982 V=True/False E=True/True rect=[185,143,765,165]
          TGPanel #723052 V=True/False E=True/True rect=[3,109,1917,135]
          TGPanel #1116078 V=True/False E=True/True rect=[3,173,1917,209]
            TdxButton #460850 V=True/False E=True/True rect=[6,174,115,204]
            TdxButton #460894 V=True/False E=True/True rect=[896,174,1018,204]
            TdxButton #591942 V=True/False E=True/True rect=[418,174,539,204]
            TdxButton #788458 V=True/False E=True/True rect=[117,173,276,203]
            TdxButton #919536 V=True/False E=True/True rect=[282,174,414,204]
            TdxButton #1050630 V=True/False E=True/True rect=[657,174,769,204]
            TdxButton #2492574 V=True/False E=True/True rect=[773,174,891,204]
            TdxButton #5178760 V=True/False E=True/True rect=[543,174,653,204]
          TdxButton #1509376 V=True/False E=True/True rect=[773,139,1018,169]
        TFlatPanel #985108 V=True/False E=True/True rect=[2,930,1918,1006]
          TFlatPanel #460956 V=True/False E=True/True rect=[3,931,1644,1005]
            TdxButton #329874 V=True/False E=True/True rect=[232,971,342,996]
            TdxButton #395268 V=True/False E=True/True rect=[6,971,116,996]
            TGPanel #460840 V=True/False E=True/True rect=[4,932,1643,965]
            TdxButton #461038 V=True/False E=True/True rect=[345,971,554,996]
            TdxButton #1640312 V=True/False E=True/True rect=[119,971,229,996]
          TdxButton #524346 V=True/False E=True/True rect=[1450,940,1637,997]
          TFlatPanel #985330 V=True/False E=True/True rect=[1644,931,1917,1005]
        TGPanel #1116446 V=True/False E=True/True rect=[2,1006,1918,1051]
          TdxButton #395536 V=True/False E=True/True rect=[1450,1013,1637,1045]
          TdxButton #526534 V=True/False E=True/True rect=[307,1016,342,1041]
          TdxButton #526586 V=True/False E=True/True rect=[1645,1013,1913,1045]
      TfrmClientesNuevo #395820 V=False/False E=True/True rect=[2,108,1918,1051]
        TGPanel #133754 V=False/False E=True/True rect=[2,108,1918,132]
        TGPanel #133760 V=False/False E=True/True rect=[2,177,1918,183]
        TGPanel #133762 V=False/False E=True/True rect=[2,132,1918,177]
          TdxButton #133746 V=False/False E=True/True rect=[9,139,221,169]
        TFlatPanel #854392 V=False/False E=True/True rect=[2,183,1918,1051]
          TPageControl #525962 V=False/False E=True/True rect=[3,184,1917,1050]
            TTabSheet #592314 V=False/False E=True/True rect=[7,190,1913,1046]
              TFlatPanel #133736 V=False/False E=True/True rect=[10,253,352,1043]
                TVirtualStringTree #133764 V=False/False E=True/True rect=[11,304,351,997]
                TGPanel #133772 V=False/False E=True/True rect=[11,254,351,303]
                  TFlatPanel #199302 V=False/False E=True/True rect=[20,260,342,295]
                    TFlatEdit #199304 V=False/False E=True/True rect=[51,264,341,288]
                TGPanel #199306 V=False/False E=True/True rect=[11,998,351,1042]
                  TdxButton #133738 V=False/False E=False/False rect=[17,1004,151,1034]
              TFlatPanel #199222 V=False/False E=True/True rect=[360,253,1910,1043]
                TGPanel #330304 V=False/False E=True/True rect=[361,254,1909,303]
                  TdxButton #199340 V=False/False E=True/True rect=[368,260,502,294]
                  TdxButton #264766 V=False/False E=False/False rect=[508,260,638,294]
                  TdxButton #2296042 V=False/False E=False/False rect=[644,260,777,294]
                TAdvScrollBox #2688994 V=False/False E=True/True rect=[361,303,1909,1042]
                  TRzFlowPanel #264730 V=False/False E=True/True rect=[362,304,1908,782]
                    TFlatPanel #198328 V=False/False E=True/True rect=[363,734,1043,773]
                      TdxButton #198330 V=False/False E=False/False rect=[487,739,661,773]
                    TFlatGroupBox #199324 V=False/False E=True/True rect=[363,684,1043,725]
                      TFlatComboBox #199270 V=False/False E=True/True rect=[485,730,589,752]
                      TFlatCheckBox #395868 V=False/False E=True/True rect=[485,704,678,721]
                    TFlatPanel #330406 V=False/False E=True/True rect=[363,344,1043,683]
                      TAdvListEditor #133744 V=False/False E=True/True rect=[815,501,949,524]
                      TFlatEdit #199362 V=False/False E=True/True rect=[485,541,771,563]
                      TFlatEdit #329136 V=False/False E=True/True rect=[485,599,625,621]
                      TFlatEdit #329138 V=False/False E=True/True rect=[485,430,771,452]
                      TFlatEdit #330296 V=False/False E=True/True rect=[485,374,771,396]
                      TFlatEdit #394676 V=False/False E=True/True rect=[485,346,625,366]
                      TFlatComboBox #394924 V=False/False E=True/True rect=[485,569,625,593]
                        Edit #461286 V=False/False E=True/True rect=[488,572,609,590]
                      TFlatEdit #394954 V=False/False E=True/True rect=[485,402,771,424]
                      TFlatMemo #395836 V=False/False E=True/True rect=[485,627,1001,676]
                      TFlatEdit #461194 V=False/False E=True/True rect=[485,458,771,480]
                      TFlatEdit #461358 V=False/False E=True/True rect=[485,513,771,535]
                      TFlatComboBox #527098 V=False/False E=True/True rect=[631,569,773,593]
                        Edit #1313236 V=False/False E=True/True rect=[634,572,757,590]
                      TFlatEdit #657950 V=False/False E=True/True rect=[485,486,771,508]
                    TFlatGroupBox #395824 V=False/False E=True/True rect=[363,763,1043,796]
                      TFlatCheckBox #393404 V=False/False E=True/True rect=[485,781,843,798]
                      TframeFacturacionCliente #592416 V=False/False E=True/True rect=[366,793,1040,793]
                        TGPanel #1836866 V=False/False E=True/True rect=[366,796,1040,796]
                          TframeCatalogoCFDI #264732 V=False/False E=True/True rect=[487,891,1009,1038]
                            TFlatPanel #461232 V=False/False E=True/True rect=[487,891,1009,926]
                              TFlatEdit #657870 V=False/False E=True/True rect=[518,895,1004,917]
                            TVirtualStringTree #1181988 V=False/False E=True/True rect=[487,926,1009,1038]
                          TFlatEdit #393402 V=False/False E=True/True rect=[487,861,773,883]
                          TFlatMemo #394670 V=False/False E=True/True rect=[487,1203,844,1256]
                          TFlatEdit #395986 V=False/False E=True/True rect=[488,804,615,828]
                          TFlatEdit #592620 V=False/False E=True/True rect=[487,833,1005,855]
                          TframeCatalogoCFDI #854294 V=False/False E=True/True rect=[487,1046,844,1197]
                            TFlatPanel #264688 V=False/False E=True/True rect=[487,1046,844,1081]
                              TFlatEdit #459786 V=False/False E=True/True rect=[518,1050,740,1072]
                            TVirtualStringTree #2097270 V=False/False E=True/True rect=[487,1081,844,1197]
      TfrmProductos #657568 V=False/True E=True/True rect=[2,108,1918,1051]
        TGPanel #330092 V=False/True E=True/True rect=[2,108,1918,132]
        TGPanel #395538 V=False/True E=True/True rect=[2,173,1918,179]
        TGPanel #461008 V=False/True E=True/True rect=[2,132,1918,173]
          TdxButton #330046 V=False/True E=True/True rect=[704,138,816,166]
          TdxButton #330052 V=False/True E=True/True rect=[210,138,302,166]
          TdxButton #395518 V=False/True E=True/True rect=[7,138,109,166]
          TdxButton #395576 V=False/True E=True/True rect=[590,138,700,166]
          TdxButton #460936 V=False/True E=True/True rect=[448,138,586,166]
          TdxButton #461056 V=False/True E=True/True rect=[113,138,206,166]
          TdxButton #919700 V=False/True E=True/True rect=[820,138,933,166]
          TdxButton #1247078 V=False/True E=True/True rect=[306,138,444,166]
        TFlatPanel #657602 V=False/True E=True/True rect=[2,179,1918,1051]
          TPageControl #592178 V=False/True E=True/True rect=[3,180,1917,1050]
            TTabSheet #919800 V=False/True E=True/True rect=[7,186,1913,1046]
              TcuadProducto #723252 V=False/True E=True/True rect=[7,221,1913,1046]
                TFlatPanel #330056 V=False/True E=True/True rect=[7,1005,1913,1046]
                  TdxButton #395496 V=False/True E=True/True rect=[1729,1011,1909,1042]
                  TdxButton #461130 V=False/True E=True/True rect=[8,1011,250,1042]
                TRzPageControl #461116 V=False/True E=True/True rect=[7,221,1913,1005]
                  TRzTabSheet #526524 V=False/False E=True/True rect=[8,250,1912,1004]
                    TFlatPanel #395522 V=False/False E=True/True rect=[15,256,483,583]
                      TRzCheckList #461000 V=False/False E=True/True rect=[23,289,315,400]
                  TRzTabSheet #526638 V=False/True E=True/True rect=[8,250,1912,1004]
                    TScrollBox #985120 V=False/True E=True/True rect=[8,250,1912,1004]
                      TFlatPanel #264412 V=False/True E=True/True rect=[8,399,1895,991]
                        TFlatPanel #329954 V=False/True E=True/True rect=[14,519,794,672]
                          TFlatSpinEditFloat #461064 V=False/True E=True/True rect=[118,579,233,603]
                          TFlatCheckBox #461182 V=False/True E=True/True rect=[118,523,634,540]
                          TFlatPanel #592148 V=False/True E=True/True rect=[20,525,29,540]
                          TFlatSpinEditFloat #657600 V=False/True E=True/True rect=[118,549,233,573]
                          TFlatPanel #919514 V=False/True E=True/True rect=[20,617,29,632]
                          TFlatSpinEditFloat #1246274 V=False/True E=True/True rect=[118,610,233,634]
                        TFlatComboBox #461006 V=False/False E=True/True rect=[117,492,297,515]
                        TFlatSpinEditFloat #461184 V=False/True E=True/True rect=[117,404,232,428]
                        TFlatComboBox #657508 V=False/False E=True/True rect=[117,492,427,517]
                          Edit #461156 V=False/False E=True/True rect=[120,495,411,514]
                        TFlatSpinEditFloat #723248 V=False/True E=True/True rect=[117,433,232,457]
                        TFlatComboBox #1246018 V=False/True E=True/True rect=[117,462,427,487]
                          Edit #329942 V=False/True E=True/True rect=[120,465,411,484]
                      TFlatPanel #330060 V=False/True E=True/True rect=[8,991,1895,1055]
                      TFlatPanel #395612 V=False/True E=True/True rect=[8,373,1895,399]
                        TRzSpinEdit #395610 V=False/True E=True/True rect=[117,377,233,398]
                          TRzSpinButtons #657648 V=False/True E=True/True rect=[215,379,232,397]
                      TFlatPanel #461158 V=False/True E=True/True rect=[8,250,1895,373]
                        TFlatRadioButton #461168 V=False/True E=True/True rect=[119,324,240,341]
                        TBambuCodigoBarras #526466 V=False/True E=True/True rect=[117,261,423,287]
                          TFlatPanel #264364 V=False/True E=True/True rect=[117,261,423,287]
                            TEdit #395606 V=False/True E=True/True rect=[148,265,419,283]
                        TFlatEdit #592062 V=False/True E=True/True rect=[117,293,612,316]
                        TFlatRadioButton #592222 V=False/True E=True/True rect=[238,323,406,340]
                        TFlatRadioButton #788534 V=False/True E=True/True rect=[425,323,607,345]
                        TFlatSpinEditFloat #853134 V=False/True E=True/True rect=[117,348,232,372]
    TGPanel #460862 V=True/True E=True/True rect=[1,1,1919,66]
      TGPanel #526448 V=True/True E=True/True rect=[1729,2,1918,65]
        TdxButton #198838 V=True/True E=True/True rect=[1897,5,1915,25]
    TGPanel #460910 V=True/True E=True/True rect=[1,66,1919,107]
      TdxButton #395428 V=True/True E=True/True rect=[832,70,912,101]
      TdxButton #460858 V=True/True E=False/True rect=[3,70,96,101]
      TdxButton #460878 V=True/True E=True/True rect=[915,70,1015,101]
      TdxButton #460906 V=True/True E=True/True rect=[1846,70,1914,101]
      TdxButton #460962 V=True/True E=True/True rect=[626,70,742,101]
      TdxButton #526462 V=True/True E=True/True rect=[745,70,829,101]
      TdxButton #591858 V=True/True E=True/True rect=[99,70,197,101]
      TdxButton #657480 V=True/True E=True/False rect=[297,70,410,101]
      TdxButton #722996 V=True/True E=True/True rect=[200,70,294,101]
      TdxButton #723008 V=True/True E=False/False rect=[525,70,623,101]
      TFourthHintPanel #1181958 V=True/True E=True/True rect=[1816,74,1841,99]
      TdxButton #1245802 V=True/True E=True/True rect=[413,70,522,101]
~~~

TfrmClientesNuevo y auxiliares son presencia estructural; no se verifico su acceso funcional ni se amplia el alcance del producto. Los roles no justifican copiar controles, recursos o implementacion de Eleventa.
