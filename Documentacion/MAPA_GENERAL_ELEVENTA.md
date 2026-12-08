# Mapa general de Eleventa — consolidacion de nueve capturas

Listado de diez modulos previstos; COMPRAS BLOQUEADO sin arbol verificado. Incluye nodos ocultos. No es un mapa funcional completo. Clases son tecnicas; no se inventan etiquetas de botones. Estados V/E vienen de la captura. Jerarquia por parent; bounds es left/top/right/bottom de pantalla.

Metadatos y conteos: INFORME_ESTRUCTURAL_CONSOLIDADO.md. Inventario completo de 1717 observaciones (incluye comun y ramas inactivas): C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\ConsolidacionEstructural_20261111_034407_fc540bf392854648b38a5f6a9a2e5620\inventario_observaciones.json. Union de 373 HWND: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\ConsolidacionEstructural_20261111_034407_fc540bf392854648b38a5f6a9a2e5620\inventario_handles_distintos.json. Los estados del inventario por handle corresponden a la ultima observacion, no a un unico instante simultaneo.

## F1_VENTAS (declarado)

Formulario visible asociado estructuralmente: TfrmVentas HWND 395286; padre 395384; 33 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024544_5b98a9\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024544_5b98a9\resumen.json

SHA256: 7B9EB08902CB72ED5C60BA75B9CE9C9F1E5ABAF96B0FD65C166D0E3457F185B9

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 395286 | TfrmVentas | 395384 | True | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmVentas HWND=395286 parent=395384 V=True E=True [2,108,1918,1051]
  TRzTabControl HWND=395534 parent=395286 V=True E=True [2,211,1918,239]
    TFlatPanel HWND=591914 parent=395534 V=True E=True [0,209,1,210]
  TGPanel HWND=1116446 parent=395286 V=True E=True [2,1006,1918,1051]
    TdxButton HWND=526586 parent=1116446 V=True E=True [1645,1013,1913,1045]
    TdxButton HWND=395536 parent=1116446 V=True E=True [1450,1013,1637,1045]
    TdxButton HWND=526534 parent=1116446 V=True E=True [307,1016,342,1041]
  TFlatPanel HWND=985108 parent=395286 V=True E=True [2,930,1918,1006]
    TdxButton HWND=524346 parent=985108 V=True E=True [1450,940,1637,997]
    TFlatPanel HWND=985330 parent=985108 V=True E=True [1644,931,1917,1005]
    TFlatPanel HWND=460956 parent=985108 V=True E=True [3,931,1644,1005]
      TdxButton HWND=461038 parent=460956 V=True E=True [345,971,554,996]
      TdxButton HWND=395268 parent=460956 V=True E=True [6,971,116,996]
      TGPanel HWND=460840 parent=460956 V=True E=True [4,932,1643,965]
      TdxButton HWND=1640312 parent=460956 V=True E=True [119,971,229,996]
      TdxButton HWND=329874 parent=460956 V=True E=True [232,971,342,996]
  TVirtualStringTree HWND=460950 parent=395286 V=True E=True [2,239,1918,930]
  TFlatPanel HWND=526434 parent=395286 V=True E=True [2,108,1918,211]
    TGPanel HWND=1116078 parent=526434 V=True E=True [3,173,1917,209]
      TdxButton HWND=460894 parent=1116078 V=True E=True [896,174,1018,204]
      TdxButton HWND=2492574 parent=1116078 V=True E=True [773,174,891,204]
      TdxButton HWND=1050630 parent=1116078 V=True E=True [657,174,769,204]
      TdxButton HWND=5178760 parent=1116078 V=True E=True [543,174,653,204]
      TdxButton HWND=591942 parent=1116078 V=True E=True [418,174,539,204]
      TdxButton HWND=919536 parent=1116078 V=True E=True [282,174,414,204]
      TdxButton HWND=788458 parent=1116078 V=True E=True [117,173,276,203]
      TdxButton HWND=460850 parent=1116078 V=True E=True [6,174,115,204]
    TFlatPanel HWND=395288 parent=526434 V=True E=True [3,209,1917,210]
    TBambuCodigoBarras HWND=460860 parent=526434 V=True E=True [154,139,769,169]
      TFlatPanel HWND=395392 parent=460860 V=True E=True [154,139,769,169]
        TEdit HWND=1246982 parent=395392 V=True E=True [185,143,765,165]
    TGPanel HWND=723052 parent=526434 V=True E=True [3,109,1917,135]
    TdxButton HWND=1509376 parent=526434 V=True E=True [773,139,1018,169]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 395286 | TfrmVentas | Formulario (clase) | True | True |
| 395534 | TRzTabControl | Pagina/pestanas (clase) | True | True |
| 1116446 | TGPanel | Panel/contenedor (clase) | True | True |
| 985108 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 460950 | TVirtualStringTree | Lista/tabla candidata | True | True |
| 526434 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 591914 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 526586 | TdxButton | Boton (clase) | True | True |
| 395536 | TdxButton | Boton (clase) | True | True |
| 526534 | TdxButton | Boton (clase) | True | True |
| 524346 | TdxButton | Boton (clase) | True | True |
| 985330 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 460956 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1116078 | TGPanel | Panel/contenedor (clase) | True | True |
| 395288 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 460860 | TBambuCodigoBarras | Campo/componente candidato | True | True |
| 723052 | TGPanel | Panel/contenedor (clase) | True | True |
| 1509376 | TdxButton | Boton (clase) | True | True |
| 461038 | TdxButton | Boton (clase) | True | True |
| 395268 | TdxButton | Boton (clase) | True | True |
| 460840 | TGPanel | Panel/contenedor (clase) | True | True |
| 1640312 | TdxButton | Boton (clase) | True | True |
| 329874 | TdxButton | Boton (clase) | True | True |
| 460894 | TdxButton | Boton (clase) | True | True |
| 2492574 | TdxButton | Boton (clase) | True | True |
| 1050630 | TdxButton | Boton (clase) | True | True |
| 5178760 | TdxButton | Boton (clase) | True | True |
| 591942 | TdxButton | Boton (clase) | True | True |
| 919536 | TdxButton | Boton (clase) | True | True |
| 788458 | TdxButton | Boton (clase) | True | True |
| 460850 | TdxButton | Boton (clase) | True | True |
| 395392 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1246982 | TEdit | Campo/componente candidato | True | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## F3_PRODUCTOS (declarado)

Formulario visible asociado estructuralmente: TfrmProductos HWND 657568; padre 395384; 53 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024602_0c9c38\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024602_0c9c38\resumen.json

SHA256: 8291426A64ABBC8A2364F2622C740AF16EA3E644B57DD0FED36D056C800F2618

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 657568 | TfrmProductos | 395384 | True | True |
| 395286 | TfrmVentas | 395384 | False | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmProductos HWND=657568 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=395538 parent=657568 V=True E=True [2,173,1918,179]
  TGPanel HWND=461008 parent=657568 V=True E=True [2,132,1918,173]
    TdxButton HWND=919700 parent=461008 V=True E=True [820,138,933,166]
    TdxButton HWND=330046 parent=461008 V=True E=True [704,138,816,166]
    TdxButton HWND=1247078 parent=461008 V=True E=True [306,138,444,166]
    TdxButton HWND=395576 parent=461008 V=True E=True [590,138,700,166]
    TdxButton HWND=460936 parent=461008 V=True E=True [448,138,586,166]
    TdxButton HWND=330052 parent=461008 V=True E=True [210,138,302,166]
    TdxButton HWND=461056 parent=461008 V=True E=True [113,138,206,166]
    TdxButton HWND=395518 parent=461008 V=True E=True [7,138,109,166]
  TGPanel HWND=330092 parent=657568 V=True E=True [2,108,1918,132]
  TFlatPanel HWND=657602 parent=657568 V=True E=True [2,179,1918,1051]
    TPageControl HWND=592178 parent=657602 V=True E=True [3,180,1917,1050]
      TTabSheet HWND=919800 parent=592178 V=True E=True [7,186,1913,1046]
        TcuadProducto HWND=723252 parent=919800 V=True E=True [7,221,1913,1046]
          TFlatPanel HWND=330056 parent=723252 V=True E=True [7,1005,1913,1046]
            TdxButton HWND=395496 parent=330056 V=True E=True [1729,1011,1909,1042]
            TdxButton HWND=461130 parent=330056 V=True E=True [8,1011,250,1042]
          TRzPageControl HWND=461116 parent=723252 V=True E=True [7,221,1913,1005]
            TRzTabSheet HWND=526638 parent=461116 V=True E=True [8,250,1912,1004]
              TScrollBox HWND=985120 parent=526638 V=True E=True [8,250,1912,1004]
                TFlatPanel HWND=395612 parent=985120 V=True E=True [8,373,1895,399]
                  TRzSpinEdit HWND=395610 parent=395612 V=True E=True [117,377,233,398]
                    TRzSpinButtons HWND=657648 parent=395610 V=True E=True [215,379,232,397]
                TFlatPanel HWND=330060 parent=985120 V=True E=True [8,991,1895,1055]
                TFlatPanel HWND=461158 parent=985120 V=True E=True [8,250,1895,373]
                  TFlatSpinEditFloat HWND=853134 parent=461158 V=True E=True [117,348,232,372]
                  TFlatRadioButton HWND=788534 parent=461158 V=True E=True [425,323,607,345]
                  TFlatRadioButton HWND=592222 parent=461158 V=True E=True [238,323,406,340]
                  TFlatRadioButton HWND=461168 parent=461158 V=True E=True [119,324,240,341]
                  TFlatEdit HWND=592062 parent=461158 V=True E=True [117,293,612,316]
                  TBambuCodigoBarras HWND=526466 parent=461158 V=True E=True [117,261,423,287]
                    TFlatPanel HWND=264364 parent=526466 V=True E=True [117,261,423,287]
                      TEdit HWND=395606 parent=264364 V=True E=True [148,265,419,283]
                TFlatPanel HWND=264412 parent=985120 V=True E=True [8,399,1895,991]
                  TFlatComboBox HWND=657508 parent=264412 V=False E=True [117,492,427,517]
                    Edit HWND=461156 parent=657508 V=False E=True [120,495,411,514]
                  TFlatPanel HWND=329954 parent=264412 V=True E=True [14,519,794,672]
                    TFlatSpinEditFloat HWND=1246274 parent=329954 V=True E=True [118,610,233,634]
                    TFlatPanel HWND=592148 parent=329954 V=True E=True [20,525,29,540]
                    TFlatSpinEditFloat HWND=461064 parent=329954 V=True E=True [118,579,233,603]
                    TFlatSpinEditFloat HWND=657600 parent=329954 V=True E=True [118,549,233,573]
                    TFlatCheckBox HWND=461182 parent=329954 V=True E=True [118,523,634,540]
                    TFlatPanel HWND=919514 parent=329954 V=True E=True [20,617,29,632]
                  TFlatComboBox HWND=461006 parent=264412 V=False E=True [117,492,297,515]
                  TFlatSpinEditFloat HWND=461184 parent=264412 V=True E=True [117,404,232,428]
                  TFlatSpinEditFloat HWND=723248 parent=264412 V=True E=True [117,433,232,457]
                  TFlatComboBox HWND=1246018 parent=264412 V=True E=True [117,462,427,487]
                    Edit HWND=329942 parent=1246018 V=True E=True [120,465,411,484]
            TRzTabSheet HWND=526524 parent=461116 V=False E=True [8,250,1912,1004]
              TFlatPanel HWND=395522 parent=526524 V=False E=True [15,256,483,583]
                TRzCheckList HWND=461000 parent=395522 V=False E=True [23,289,315,400]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 657568 | TfrmProductos | Formulario (clase) | True | True |
| 395538 | TGPanel | Panel/contenedor (clase) | True | True |
| 461008 | TGPanel | Panel/contenedor (clase) | True | True |
| 330092 | TGPanel | Panel/contenedor (clase) | True | True |
| 657602 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 919700 | TdxButton | Boton (clase) | True | True |
| 330046 | TdxButton | Boton (clase) | True | True |
| 1247078 | TdxButton | Boton (clase) | True | True |
| 395576 | TdxButton | Boton (clase) | True | True |
| 460936 | TdxButton | Boton (clase) | True | True |
| 330052 | TdxButton | Boton (clase) | True | True |
| 461056 | TdxButton | Boton (clase) | True | True |
| 395518 | TdxButton | Boton (clase) | True | True |
| 592178 | TPageControl | Pagina/pestanas (clase) | True | True |
| 919800 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 723252 | TcuadProducto | Otro control tecnico | True | True |
| 330056 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 461116 | TRzPageControl | Pagina/pestanas (clase) | True | True |
| 395496 | TdxButton | Boton (clase) | True | True |
| 461130 | TdxButton | Boton (clase) | True | True |
| 526638 | TRzTabSheet | Pagina/pestanas (clase) | True | True |
| 526524 | TRzTabSheet | Pagina/pestanas (clase) | False | True |
| 985120 | TScrollBox | Panel/contenedor (clase) | True | True |
| 395522 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 395612 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 330060 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 461158 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 264412 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 461000 | TRzCheckList | Lista/tabla candidata | False | True |
| 395610 | TRzSpinEdit | Campo/componente candidato | True | True |
| 853134 | TFlatSpinEditFloat | Campo/componente candidato | True | True |
| 788534 | TFlatRadioButton | Boton (clase) | True | True |
| 592222 | TFlatRadioButton | Boton (clase) | True | True |
| 461168 | TFlatRadioButton | Boton (clase) | True | True |
| 592062 | TFlatEdit | Campo/componente candidato | True | True |
| 526466 | TBambuCodigoBarras | Campo/componente candidato | True | True |
| 657508 | TFlatComboBox | Campo/componente candidato | False | True |
| 329954 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 461006 | TFlatComboBox | Campo/componente candidato | False | True |
| 461184 | TFlatSpinEditFloat | Campo/componente candidato | True | True |
| 723248 | TFlatSpinEditFloat | Campo/componente candidato | True | True |
| 1246018 | TFlatComboBox | Campo/componente candidato | True | True |
| 657648 | TRzSpinButtons | Campo/componente candidato | True | True |
| 264364 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 461156 | Edit | Campo/componente candidato | False | True |
| 1246274 | TFlatSpinEditFloat | Campo/componente candidato | True | True |
| 592148 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 461064 | TFlatSpinEditFloat | Campo/componente candidato | True | True |
| 657600 | TFlatSpinEditFloat | Campo/componente candidato | True | True |
| 461182 | TFlatCheckBox | Otro control tecnico | True | True |
| 919514 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 329942 | Edit | Campo/componente candidato | True | True |
| 395606 | TEdit | Campo/componente candidato | True | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## F4_INVENTARIO (declarado)

Formulario visible asociado estructuralmente: TfrmInventario HWND 1114974; padre 395384; 21 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_030146_973966\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_030146_973966\resumen.json

SHA256: 2F04E3EFB87E14C1466A7256843367B7F4461BA173A0F5FD0B41D8F1EF14A2CA

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 1114974 | TfrmInventario | 395384 | True | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395286 | TfrmVentas | 395384 | False | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmInventario HWND=1114974 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=2427318 parent=1114974 V=True E=True [2,178,1918,184]
  TGPanel HWND=1902660 parent=1114974 V=True E=True [2,132,1918,178]
    TdxButton HWND=2032750 parent=1902660 V=True E=True [803,140,974,168]
    TdxButton HWND=1182226 parent=1902660 V=True E=True [626,140,797,168]
    TdxButton HWND=461192 parent=1902660 V=True E=True [139,140,239,168]
    TdxButton HWND=1836080 parent=1902660 V=True E=True [456,140,620,168]
    TdxButton HWND=5111882 parent=1902660 V=True E=True [245,140,450,168]
    TdxButton HWND=395660 parent=1902660 V=True E=True [10,140,133,168]
  TGPanel HWND=1116448 parent=1114974 V=True E=True [2,108,1918,132]
  TFlatPanel HWND=1247402 parent=1114974 V=True E=True [2,184,1918,1051]
    TPageControl HWND=395790 parent=1247402 V=True E=True [3,185,1917,1050]
      TTabSheet HWND=788710 parent=395790 V=True E=True [7,191,1913,1046]
        TBambuCodigoBarras HWND=1115940 parent=788710 V=True E=True [161,231,443,258]
          TFlatPanel HWND=395682 parent=1115940 V=True E=True [161,231,443,258]
            TEdit HWND=330242 parent=395682 V=True E=True [192,235,439,254]
      TTabSheet HWND=1247684 parent=395790 V=False E=True [7,191,1913,1046]
        TFlatPanel HWND=658172 parent=1247684 V=False E=True [7,267,1913,269]
        TGPanel HWND=395774 parent=1247684 V=False E=True [7,220,1913,267]
          TdxButton HWND=3147678 parent=395774 V=False E=True [1737,229,1904,257]
        TVirtualStringTree HWND=526772 parent=1247684 V=False E=True [7,269,1913,1046]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 1114974 | TfrmInventario | Formulario (clase) | True | True |
| 2427318 | TGPanel | Panel/contenedor (clase) | True | True |
| 1902660 | TGPanel | Panel/contenedor (clase) | True | True |
| 1116448 | TGPanel | Panel/contenedor (clase) | True | True |
| 1247402 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 2032750 | TdxButton | Boton (clase) | True | True |
| 1182226 | TdxButton | Boton (clase) | True | True |
| 461192 | TdxButton | Boton (clase) | True | True |
| 1836080 | TdxButton | Boton (clase) | True | True |
| 5111882 | TdxButton | Boton (clase) | True | True |
| 395660 | TdxButton | Boton (clase) | True | True |
| 395790 | TPageControl | Pagina/pestanas (clase) | True | True |
| 788710 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 1247684 | TTabSheet | Pagina/pestanas (clase) | False | True |
| 1115940 | TBambuCodigoBarras | Campo/componente candidato | True | True |
| 658172 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 395774 | TGPanel | Panel/contenedor (clase) | False | True |
| 526772 | TVirtualStringTree | Lista/tabla candidata | False | True |
| 395682 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 3147678 | TdxButton | Boton (clase) | False | True |
| 330242 | TEdit | Campo/componente candidato | True | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## REPORTES (declarado)

Formulario visible asociado estructuralmente: TfrmReportes HWND 1182590; padre 395384; 35 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_032913_861085\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_032913_861085\resumen.json

SHA256: F0AFA3BE1B24FEBC50B594D7376F86F3D1B6AE2AC3AE950714B53A14F99E34F2

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 1182590 | TfrmReportes | 395384 | True | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395286 | TfrmVentas | 395384 | False | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmReportes HWND=1182590 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=1706564 parent=1182590 V=True E=True [2,174,1918,180]
  TPageControl HWND=919580 parent=1182590 V=True E=True [2,180,1918,1051]
    TTabSheet HWND=1706692 parent=919580 V=True E=True [6,186,1914,1047]
      TScrollBox HWND=1706152 parent=1706692 V=False E=True [6,275,1914,1047]
        TFlatPanel HWND=1771400 parent=1706152 V=False E=True [6,135,1897,235]
        TFlatPanel HWND=1376360 parent=1706152 V=False E=True [6,-110,1897,115]
          TAdvGDIPChartView HWND=2032986 parent=1376360 V=False E=True [7,-116,819,112]
        TFlowPanel HWND=2425946 parent=1706152 V=False E=True [498,250,978,1005]
          TPanel HWND=2491254 parent=2425946 V=False E=True [498,724,977,1005]
            TAdvGDIPChartView HWND=2688782 parent=2491254 V=False E=True [504,726,973,1001]
          TBambuListadoTotales HWND=983138 parent=2425946 V=False E=True [542,683,975,713]
          TPanel HWND=1114904 parent=2425946 V=False E=True [498,628,978,679]
          TPanel HWND=330202 parent=2425946 V=False E=True [498,346,977,627]
            TAdvGDIPChartView HWND=461270 parent=330202 V=False E=True [502,347,971,622]
          TBambuListadoTotales HWND=395720 parent=2425946 V=False E=True [542,305,965,335]
          TPanel HWND=1181820 parent=2425946 V=False E=True [498,250,843,301]
        TFlowPanel HWND=4459118 parent=1706152 V=False E=True [9,250,496,839]
          TBambuListadoTotales HWND=1443674 parent=4459118 V=False E=True [53,799,493,829]
          TPanel HWND=2164660 parent=4459118 V=False E=True [9,744,489,795]
          TBambuListadoTotales HWND=526852 parent=4459118 V=False E=True [53,703,493,733]
          TPanel HWND=199312 parent=4459118 V=False E=True [9,418,488,699]
            TAdvGDIPChartView HWND=461318 parent=199312 V=False E=True [33,423,464,698]
          TPanel HWND=526802 parent=4459118 V=False E=True [9,366,489,417]
          TPanel HWND=1311544 parent=4459118 V=False E=True [9,330,489,365]
            TFlatPanel HWND=527088 parent=1311544 V=False E=True [353,330,492,331]
          TBambuListadoTotales HWND=3999134 parent=4459118 V=False E=True [53,289,493,319]
          TPanel HWND=1312786 parent=4459118 V=False E=True [9,250,489,285]
      TFlatPanel HWND=2034538 parent=1706692 V=True E=True [6,186,1914,275]
        TFlatPanel HWND=1051234 parent=2034538 V=True E=True [7,187,1913,264]
          TPanel HWND=395662 parent=1051234 V=True E=True [733,187,993,276]
  TGPanel HWND=526760 parent=1182590 V=True E=True [2,132,1918,174]
    TdxButton HWND=526776 parent=526760 V=True E=True [183,138,353,166]
    TdxButton HWND=5243488 parent=526760 V=True E=True [7,138,177,166]
  TGPanel HWND=1182410 parent=1182590 V=True E=True [2,108,1918,132]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 1182590 | TfrmReportes | Formulario (clase) | True | True |
| 1706564 | TGPanel | Panel/contenedor (clase) | True | True |
| 919580 | TPageControl | Pagina/pestanas (clase) | True | True |
| 526760 | TGPanel | Panel/contenedor (clase) | True | True |
| 1182410 | TGPanel | Panel/contenedor (clase) | True | True |
| 1706692 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 526776 | TdxButton | Boton (clase) | True | True |
| 5243488 | TdxButton | Boton (clase) | True | True |
| 1706152 | TScrollBox | Panel/contenedor (clase) | False | True |
| 2034538 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1771400 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 1376360 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 2425946 | TFlowPanel | Panel/contenedor (clase) | False | True |
| 4459118 | TFlowPanel | Panel/contenedor (clase) | False | True |
| 1051234 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 2032986 | TAdvGDIPChartView | Otro control tecnico | False | True |
| 2491254 | TPanel | Panel/contenedor (clase) | False | True |
| 983138 | TBambuListadoTotales | Otro control tecnico | False | True |
| 1114904 | TPanel | Panel/contenedor (clase) | False | True |
| 330202 | TPanel | Panel/contenedor (clase) | False | True |
| 395720 | TBambuListadoTotales | Otro control tecnico | False | True |
| 1181820 | TPanel | Panel/contenedor (clase) | False | True |
| 1443674 | TBambuListadoTotales | Otro control tecnico | False | True |
| 2164660 | TPanel | Panel/contenedor (clase) | False | True |
| 526852 | TBambuListadoTotales | Otro control tecnico | False | True |
| 199312 | TPanel | Panel/contenedor (clase) | False | True |
| 526802 | TPanel | Panel/contenedor (clase) | False | True |
| 1311544 | TPanel | Panel/contenedor (clase) | False | True |
| 3999134 | TBambuListadoTotales | Otro control tecnico | False | True |
| 1312786 | TPanel | Panel/contenedor (clase) | False | True |
| 395662 | TPanel | Panel/contenedor (clase) | True | True |
| 2688782 | TAdvGDIPChartView | Otro control tecnico | False | True |
| 461270 | TAdvGDIPChartView | Otro control tecnico | False | True |
| 461318 | TAdvGDIPChartView | Otro control tecnico | False | True |
| 527088 | TFlatPanel | Panel/contenedor (clase) | False | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## CORTE (declarado)

Formulario visible asociado estructuralmente: TfrmCorte HWND 1772230; padre 395384; 70 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033059_e1e459\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033059_e1e459\resumen.json

SHA256: 199155B124318E2FA005C479407511FF096AFC5168CC7EE0FB875144A772B9EB

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 1772230 | TfrmCorte | 395384 | True | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395286 | TfrmVentas | 395384 | False | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmCorte HWND=1772230 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=526846 parent=1772230 V=True E=True [2,174,1920,180]
  TPageControl HWND=657844 parent=1772230 V=True E=True [2,180,1920,1053]
    TTabSheet HWND=526754 parent=657844 V=True E=True [6,186,1916,1049]
      TScrollBox HWND=526850 parent=526754 V=True E=True [6,186,1916,1049]
        TFlatPanel HWND=657164 parent=526850 V=True E=True [6,186,1899,252]
          TFlatPanel HWND=264012 parent=657164 V=True E=True [1517,187,1898,251]
            TdxButton HWND=1378014 parent=264012 V=True E=True [1778,198,1892,231]
            TdxButton HWND=2884988 parent=264012 V=True E=True [1687,198,1776,231]
          TFlatPanel HWND=853718 parent=657164 V=True E=True [7,187,1517,251]
        TFlowPanel HWND=854780 parent=526850 V=True E=True [380,306,735,1053]
          TBambuListadoTotales HWND=1968196 parent=854780 V=True E=True [424,1013,716,1043]
          TPanel HWND=1181424 parent=854780 V=True E=True [380,958,735,1009]
          TBambuListadoTotales HWND=1181984 parent=854780 V=True E=True [424,917,716,947]
          TPanel HWND=722324 parent=854780 V=True E=True [380,862,735,913]
          TBambuListadoTotales HWND=1181770 parent=854780 V=True E=True [424,821,716,851]
          TPanel HWND=918610 parent=854780 V=True E=True [380,766,735,817]
          TBambuListadoTotales HWND=3344286 parent=854780 V=True E=True [424,725,716,755]
          TPanel HWND=394976 parent=854780 V=True E=True [380,681,725,721]
          TPanel HWND=1181058 parent=854780 V=True E=True [380,650,725,680]
            TFlatPanel HWND=1114642 parent=1181058 V=True E=True [641,650,714,651]
          TBambuListadoTotales HWND=395768 parent=854780 V=True E=True [424,609,716,639]
          TPanel HWND=461036 parent=854780 V=True E=True [380,565,725,605]
          TPanel HWND=394964 parent=854780 V=True E=True [380,342,725,564]
            TFlatPanel HWND=197892 parent=394964 V=True E=True [420,348,719,517]
              TFlatPanel HWND=1050342 parent=197892 V=True E=True [421,469,718,493]
              TFlatPanel HWND=655612 parent=197892 V=True E=True [421,445,718,469]
              TFlatPanel HWND=721596 parent=197892 V=True E=True [421,493,718,517]
              TFlatPanel HWND=984128 parent=197892 V=True E=True [421,421,718,445]
              TFlatPanel HWND=525172 parent=197892 V=True E=True [421,397,718,421]
              TFlatPanel HWND=1181428 parent=197892 V=True E=True [421,349,718,373]
              TFlatPanel HWND=591580 parent=197892 V=True E=True [421,373,718,397]
            TFlatPanel HWND=395026 parent=394964 V=True E=True [646,517,719,518]
          TPanel HWND=853714 parent=854780 V=True E=True [380,306,725,341]
        TFlowPanel HWND=919782 parent=526850 V=True E=True [15,306,360,789]
          TBambuListadoTotales HWND=1509368 parent=919782 V=True E=True [59,749,351,779]
          TPanel HWND=1246928 parent=919782 V=True E=True [15,705,360,745]
          TBambuListadoTotales HWND=854138 parent=919782 V=False E=True [59,749,351,779]
          TBambuListadoTotales HWND=920050 parent=919782 V=True E=True [59,664,351,694]
          TPanel HWND=393604 parent=919782 V=True E=True [15,609,360,660]
          TBambuListadoTotales HWND=1247012 parent=919782 V=True E=True [59,568,351,598]
          TPanel HWND=984238 parent=919782 V=True E=True [15,524,360,564]
          TPanel HWND=1966692 parent=919782 V=True E=True [15,342,360,523]
            TFlatPanel HWND=328540 parent=1966692 V=True E=True [278,493,351,494]
            TFlatPanel HWND=723720 parent=1966692 V=True E=True [56,347,355,494]
              TFlatPanel HWND=393940 parent=723720 V=True E=True [57,396,354,420]
              TFlatPanel HWND=1179736 parent=723720 V=True E=True [57,468,354,492]
              TFlatPanel HWND=460034 parent=723720 V=True E=True [57,444,354,468]
              TFlatPanel HWND=525158 parent=723720 V=True E=True [57,420,354,444]
              TFlatPanel HWND=1968874 parent=723720 V=True E=True [57,348,354,372]
              TFlatPanel HWND=1247554 parent=723720 V=True E=True [57,372,354,396]
          TPanel HWND=1705770 parent=919782 V=True E=True [15,306,295,341]
    TTabSheet HWND=461196 parent=657844 V=False E=True [6,186,1916,1049]
      TScrollBox HWND=5177418 parent=461196 V=False E=True [6,186,1916,1049]
        TFlowPanel HWND=1247762 parent=5177418 V=False E=True [379,306,734,870]
          TBambuListadoTotales HWND=2361240 parent=1247762 V=False E=True [423,830,715,860]
          TBambuListadoTotales HWND=1967936 parent=1247762 V=False E=True [423,734,715,764]
          TBambuListadoTotales HWND=1639268 parent=1247762 V=False E=True [423,638,715,668]
          TBambuListadoTotales HWND=2098286 parent=1247762 V=False E=True [423,542,715,572]
          TBambuListadoTotales HWND=3540094 parent=1247762 V=False E=True [423,457,715,487]
          TBambuListadoTotales HWND=2492854 parent=1247762 V=False E=True [423,361,715,391]
        TFlowPanel HWND=1901616 parent=5177418 V=False E=True [15,306,360,837]
          TBambuListadoTotales HWND=3671460 parent=1901616 V=False E=True [59,797,351,827]
          TBambuListadoTotales HWND=1050636 parent=1901616 V=False E=True [59,797,351,827]
          TBambuListadoTotales HWND=3409626 parent=1901616 V=False E=True [59,681,351,711]
          TBambuListadoTotales HWND=526728 parent=1901616 V=False E=True [59,596,351,626]
  TGPanel HWND=1378474 parent=1772230 V=True E=True [2,132,1920,174]
    TdxButton HWND=1444292 parent=1378474 V=True E=True [183,138,353,166]
    TdxButton HWND=526862 parent=1378474 V=True E=True [7,138,177,166]
  TGPanel HWND=1182186 parent=1772230 V=True E=True [2,108,1920,132]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 1772230 | TfrmCorte | Formulario (clase) | True | True |
| 526846 | TGPanel | Panel/contenedor (clase) | True | True |
| 657844 | TPageControl | Pagina/pestanas (clase) | True | True |
| 1378474 | TGPanel | Panel/contenedor (clase) | True | True |
| 1182186 | TGPanel | Panel/contenedor (clase) | True | True |
| 526754 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 461196 | TTabSheet | Pagina/pestanas (clase) | False | True |
| 1444292 | TdxButton | Boton (clase) | True | True |
| 526862 | TdxButton | Boton (clase) | True | True |
| 526850 | TScrollBox | Panel/contenedor (clase) | True | True |
| 5177418 | TScrollBox | Panel/contenedor (clase) | False | True |
| 657164 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 854780 | TFlowPanel | Panel/contenedor (clase) | True | True |
| 919782 | TFlowPanel | Panel/contenedor (clase) | True | True |
| 1247762 | TFlowPanel | Panel/contenedor (clase) | False | True |
| 1901616 | TFlowPanel | Panel/contenedor (clase) | False | True |
| 264012 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 853718 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1968196 | TBambuListadoTotales | Otro control tecnico | True | True |
| 1181424 | TPanel | Panel/contenedor (clase) | True | True |
| 1181984 | TBambuListadoTotales | Otro control tecnico | True | True |
| 722324 | TPanel | Panel/contenedor (clase) | True | True |
| 1181770 | TBambuListadoTotales | Otro control tecnico | True | True |
| 918610 | TPanel | Panel/contenedor (clase) | True | True |
| 3344286 | TBambuListadoTotales | Otro control tecnico | True | True |
| 394976 | TPanel | Panel/contenedor (clase) | True | True |
| 1181058 | TPanel | Panel/contenedor (clase) | True | True |
| 395768 | TBambuListadoTotales | Otro control tecnico | True | True |
| 461036 | TPanel | Panel/contenedor (clase) | True | True |
| 394964 | TPanel | Panel/contenedor (clase) | True | True |
| 853714 | TPanel | Panel/contenedor (clase) | True | True |
| 1509368 | TBambuListadoTotales | Otro control tecnico | True | True |
| 1246928 | TPanel | Panel/contenedor (clase) | True | True |
| 854138 | TBambuListadoTotales | Otro control tecnico | False | True |
| 920050 | TBambuListadoTotales | Otro control tecnico | True | True |
| 393604 | TPanel | Panel/contenedor (clase) | True | True |
| 1247012 | TBambuListadoTotales | Otro control tecnico | True | True |
| 984238 | TPanel | Panel/contenedor (clase) | True | True |
| 1966692 | TPanel | Panel/contenedor (clase) | True | True |
| 1705770 | TPanel | Panel/contenedor (clase) | True | True |
| 2361240 | TBambuListadoTotales | Otro control tecnico | False | True |
| 1967936 | TBambuListadoTotales | Otro control tecnico | False | True |
| 1639268 | TBambuListadoTotales | Otro control tecnico | False | True |
| 2098286 | TBambuListadoTotales | Otro control tecnico | False | True |
| 3540094 | TBambuListadoTotales | Otro control tecnico | False | True |
| 2492854 | TBambuListadoTotales | Otro control tecnico | False | True |
| 3671460 | TBambuListadoTotales | Otro control tecnico | False | True |
| 1050636 | TBambuListadoTotales | Otro control tecnico | False | True |
| 3409626 | TBambuListadoTotales | Otro control tecnico | False | True |
| 526728 | TBambuListadoTotales | Otro control tecnico | False | True |
| 1378014 | TdxButton | Boton (clase) | True | True |
| 2884988 | TdxButton | Boton (clase) | True | True |
| 1114642 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 197892 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 395026 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 328540 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 723720 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1050342 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 655612 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 721596 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 984128 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 525172 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1181428 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 591580 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 393940 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1179736 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 460034 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 525158 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1968874 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1247554 | TFlatPanel | Panel/contenedor (clase) | True | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## F2_CREDITOS (declarado)

Formulario visible asociado estructuralmente: TfrmCreditos HWND 723490; padre 395384; 14 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033233_fa375c\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033233_fa375c\resumen.json

SHA256: 09753F16FE38D13469B5985D37D8738EC50CDA0ABCE1D76A32687D4FE40AE405

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 723490 | TfrmCreditos | 395384 | True | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395286 | TfrmVentas | 395384 | False | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmCreditos HWND=723490 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=461220 parent=723490 V=True E=True [2,177,1918,183]
  TGPanel HWND=526758 parent=723490 V=True E=True [2,132,1918,177]
    TdxButton HWND=395814 parent=526758 V=True E=True [178,138,352,169]
    TdxButton HWND=1379198 parent=526758 V=True E=True [10,138,172,169]
  TGPanel HWND=395796 parent=723490 V=True E=True [2,108,1918,132]
  TFlatPanel HWND=1706492 parent=723490 V=True E=True [2,183,1918,1051]
    TPageControl HWND=657836 parent=1706492 V=True E=True [3,184,1917,1050]
      TTabSheet HWND=1379018 parent=657836 V=True E=True [7,190,1913,1046]
        TAdvSmoothPanel HWND=723368 parent=1379018 V=True E=True [683,432,1236,803]
          TdxButton HWND=2229412 parent=723368 V=True E=True [855,742,1046,777]
          TcuadSelCliente HWND=657848 parent=723368 V=True E=True [711,505,1212,732]
            TFlatEdit HWND=461234 parent=657848 V=True E=True [711,505,1212,539]
            TVirtualStringTree HWND=1050652 parent=657848 V=True E=True [711,538,1212,732]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 723490 | TfrmCreditos | Formulario (clase) | True | True |
| 461220 | TGPanel | Panel/contenedor (clase) | True | True |
| 526758 | TGPanel | Panel/contenedor (clase) | True | True |
| 395796 | TGPanel | Panel/contenedor (clase) | True | True |
| 1706492 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 395814 | TdxButton | Boton (clase) | True | True |
| 1379198 | TdxButton | Boton (clase) | True | True |
| 657836 | TPageControl | Pagina/pestanas (clase) | True | True |
| 1379018 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 723368 | TAdvSmoothPanel | Panel/contenedor (clase) | True | True |
| 2229412 | TdxButton | Boton (clase) | True | True |
| 657848 | TcuadSelCliente | Otro control tecnico | True | True |
| 461234 | TFlatEdit | Campo/componente candidato | True | True |
| 1050652 | TVirtualStringTree | Lista/tabla candidata | True | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## CLIENTES (declarado)

Formulario visible asociado estructuralmente: TfrmClientesNuevo HWND 395820; padre 395384; 59 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033257_a93b3d\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033257_a93b3d\resumen.json

SHA256: 0F8BD781EFE18A61B74C1830EC7020B2B35FBB436386D1ECC4EEE3FCE36A2E89

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 395820 | TfrmClientesNuevo | 395384 | True | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395286 | TfrmVentas | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmClientesNuevo HWND=395820 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=133760 parent=395820 V=True E=True [2,177,1918,183]
  TGPanel HWND=133762 parent=395820 V=True E=True [2,132,1918,177]
    TdxButton HWND=133746 parent=133762 V=True E=True [9,139,221,169]
  TGPanel HWND=133754 parent=395820 V=True E=True [2,108,1918,132]
  TFlatPanel HWND=854392 parent=395820 V=True E=True [2,183,1918,1051]
    TPageControl HWND=525962 parent=854392 V=True E=True [3,184,1917,1050]
      TTabSheet HWND=592314 parent=525962 V=True E=True [7,190,1913,1046]
        TFlatPanel HWND=133736 parent=592314 V=True E=True [10,253,352,1043]
          TGPanel HWND=199306 parent=133736 V=True E=True [11,998,351,1042]
            TdxButton HWND=133738 parent=199306 V=True E=False [17,1004,151,1034]
          TGPanel HWND=133772 parent=133736 V=True E=True [11,254,351,303]
            TFlatPanel HWND=199302 parent=133772 V=True E=True [20,260,342,295]
              TFlatEdit HWND=199304 parent=199302 V=True E=True [51,264,341,288]
          TVirtualStringTree HWND=133764 parent=133736 V=True E=True [11,304,351,997]
        TFlatPanel HWND=199222 parent=592314 V=True E=True [360,253,1910,1043]
          TAdvScrollBox HWND=2688994 parent=199222 V=True E=True [361,303,1909,1042]
            TRzFlowPanel HWND=264730 parent=2688994 V=True E=True [362,304,1908,782]
              TFlatPanel HWND=198328 parent=264730 V=True E=True [363,734,1043,773]
                TdxButton HWND=198330 parent=198328 V=True E=False [487,739,661,773]
              TFlatGroupBox HWND=395824 parent=264730 V=False E=True [363,763,1043,796]
                TFlatCheckBox HWND=393404 parent=395824 V=False E=True [485,781,843,798]
                TframeFacturacionCliente HWND=592416 parent=395824 V=False E=True [366,793,1040,793]
                  TGPanel HWND=1836866 parent=592416 V=False E=True [366,796,1040,796]
                    TFlatMemo HWND=394670 parent=1836866 V=False E=True [487,1203,844,1256]
                    TframeCatalogoCFDI HWND=854294 parent=1836866 V=False E=True [487,1046,844,1197]
                      TFlatPanel HWND=264688 parent=854294 V=False E=True [487,1046,844,1081]
                        TFlatEdit HWND=459786 parent=264688 V=False E=True [518,1050,740,1072]
                      TVirtualStringTree HWND=2097270 parent=854294 V=False E=True [487,1081,844,1197]
                    TframeCatalogoCFDI HWND=264732 parent=1836866 V=False E=True [487,891,1009,1038]
                      TFlatPanel HWND=461232 parent=264732 V=False E=True [487,891,1009,926]
                        TFlatEdit HWND=657870 parent=461232 V=False E=True [518,895,1004,917]
                      TVirtualStringTree HWND=1181988 parent=264732 V=False E=True [487,926,1009,1038]
                    TFlatEdit HWND=393402 parent=1836866 V=False E=True [487,861,773,883]
                    TFlatEdit HWND=592620 parent=1836866 V=False E=True [487,833,1005,855]
                    TFlatEdit HWND=395986 parent=1836866 V=False E=True [488,804,615,828]
              TFlatGroupBox HWND=199324 parent=264730 V=True E=True [363,684,1043,725]
                TFlatCheckBox HWND=395868 parent=199324 V=True E=True [485,704,678,721]
                TFlatComboBox HWND=199270 parent=199324 V=True E=True [485,730,589,752]
              TFlatPanel HWND=330406 parent=264730 V=True E=True [363,344,1043,683]
                TFlatEdit HWND=394676 parent=330406 V=False E=True [485,346,625,366]
                TFlatEdit HWND=329136 parent=330406 V=True E=True [485,599,625,621]
                TFlatEdit HWND=199362 parent=330406 V=True E=True [485,541,771,563]
                TFlatEdit HWND=461358 parent=330406 V=True E=True [485,513,771,535]
                TFlatComboBox HWND=394924 parent=330406 V=True E=True [485,569,625,593]
                  Edit HWND=461286 parent=394924 V=True E=True [488,572,609,590]
                TFlatComboBox HWND=527098 parent=330406 V=True E=True [631,569,773,593]
                  Edit HWND=1313236 parent=527098 V=True E=True [634,572,757,590]
                TFlatMemo HWND=395836 parent=330406 V=True E=True [485,627,1001,676]
                TFlatEdit HWND=657950 parent=330406 V=True E=True [485,486,771,508]
                TAdvListEditor HWND=133744 parent=330406 V=False E=True [815,501,949,524]
                TFlatEdit HWND=394954 parent=330406 V=True E=True [485,402,771,424]
                TFlatEdit HWND=329138 parent=330406 V=True E=True [485,430,771,452]
                TFlatEdit HWND=330296 parent=330406 V=True E=True [485,374,771,396]
                TFlatEdit HWND=461194 parent=330406 V=True E=True [485,458,771,480]
          TGPanel HWND=330304 parent=199222 V=True E=True [361,254,1909,303]
            TdxButton HWND=2296042 parent=330304 V=True E=False [644,260,777,294]
            TdxButton HWND=264766 parent=330304 V=True E=False [508,260,638,294]
            TdxButton HWND=199340 parent=330304 V=True E=True [368,260,502,294]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 395820 | TfrmClientesNuevo | Formulario (clase) | True | True |
| 133760 | TGPanel | Panel/contenedor (clase) | True | True |
| 133762 | TGPanel | Panel/contenedor (clase) | True | True |
| 133754 | TGPanel | Panel/contenedor (clase) | True | True |
| 854392 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 133746 | TdxButton | Boton (clase) | True | True |
| 525962 | TPageControl | Pagina/pestanas (clase) | True | True |
| 592314 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 133736 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 199222 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 199306 | TGPanel | Panel/contenedor (clase) | True | True |
| 133772 | TGPanel | Panel/contenedor (clase) | True | True |
| 133764 | TVirtualStringTree | Lista/tabla candidata | True | True |
| 2688994 | TAdvScrollBox | Panel/contenedor (clase) | True | True |
| 330304 | TGPanel | Panel/contenedor (clase) | True | True |
| 133738 | TdxButton | Boton (clase) | True | False |
| 199302 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 264730 | TRzFlowPanel | Panel/contenedor (clase) | True | True |
| 2296042 | TdxButton | Boton (clase) | True | False |
| 264766 | TdxButton | Boton (clase) | True | False |
| 199340 | TdxButton | Boton (clase) | True | True |
| 199304 | TFlatEdit | Campo/componente candidato | True | True |
| 198328 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 395824 | TFlatGroupBox | Otro control tecnico | False | True |
| 199324 | TFlatGroupBox | Otro control tecnico | True | True |
| 330406 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 198330 | TdxButton | Boton (clase) | True | False |
| 393404 | TFlatCheckBox | Otro control tecnico | False | True |
| 592416 | TframeFacturacionCliente | Otro control tecnico | False | True |
| 395868 | TFlatCheckBox | Otro control tecnico | True | True |
| 199270 | TFlatComboBox | Campo/componente candidato | True | True |
| 394676 | TFlatEdit | Campo/componente candidato | False | True |
| 329136 | TFlatEdit | Campo/componente candidato | True | True |
| 199362 | TFlatEdit | Campo/componente candidato | True | True |
| 461358 | TFlatEdit | Campo/componente candidato | True | True |
| 394924 | TFlatComboBox | Campo/componente candidato | True | True |
| 527098 | TFlatComboBox | Campo/componente candidato | True | True |
| 395836 | TFlatMemo | Otro control tecnico | True | True |
| 657950 | TFlatEdit | Campo/componente candidato | True | True |
| 133744 | TAdvListEditor | Campo/componente candidato | False | True |
| 394954 | TFlatEdit | Campo/componente candidato | True | True |
| 329138 | TFlatEdit | Campo/componente candidato | True | True |
| 330296 | TFlatEdit | Campo/componente candidato | True | True |
| 461194 | TFlatEdit | Campo/componente candidato | True | True |
| 1836866 | TGPanel | Panel/contenedor (clase) | False | True |
| 461286 | Edit | Campo/componente candidato | True | True |
| 1313236 | Edit | Campo/componente candidato | True | True |
| 394670 | TFlatMemo | Otro control tecnico | False | True |
| 854294 | TframeCatalogoCFDI | Otro control tecnico | False | True |
| 264732 | TframeCatalogoCFDI | Otro control tecnico | False | True |
| 393402 | TFlatEdit | Campo/componente candidato | False | True |
| 592620 | TFlatEdit | Campo/componente candidato | False | True |
| 395986 | TFlatEdit | Campo/componente candidato | False | True |
| 264688 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 2097270 | TVirtualStringTree | Lista/tabla candidata | False | True |
| 461232 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 1181988 | TVirtualStringTree | Lista/tabla candidata | False | True |
| 459786 | TFlatEdit | Campo/componente candidato | False | True |
| 657870 | TFlatEdit | Campo/componente candidato | False | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## FACTURAS (declarado)

Formulario visible asociado estructuralmente: TfrmFacturacion HWND 1509750; padre 395384; 47 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033338_3c396b\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033338_3c396b\resumen.json

SHA256: FB01CA30BAABECD6B5893F7D64CA62BB75A7BC186E8291C796E3ACB64E405740

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 1509750 | TfrmFacturacion | 395384 | True | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395286 | TfrmVentas | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TfrmFacturacion HWND=1509750 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=3736996 parent=1509750 V=True E=True [2,178,1918,184]
  TGPanel HWND=1116172 parent=1509750 V=True E=True [2,108,1918,132]
  TGPanel HWND=5242954 parent=1509750 V=True E=True [2,132,1918,178]
    TdxButton HWND=3475162 parent=5242954 V=True E=True [391,138,577,170]
    TdxButton HWND=592264 parent=5242954 V=True E=True [199,138,385,170]
    TdxButton HWND=1967152 parent=5242954 V=True E=True [7,138,193,170]
  TFlatPanel HWND=2034372 parent=1509750 V=True E=True [2,184,1918,1051]
    TPageControl HWND=5571168 parent=2034372 V=True E=True [3,185,1917,1050]
      TTabSheet HWND=1968838 parent=5571168 V=True E=True [7,191,1913,1046]
        TFlatPanel HWND=526886 parent=1968838 V=True E=True [7,999,1913,1000]
        TGPanel HWND=1510270 parent=1968838 V=True E=True [7,962,1913,998]
        TFlatPanel HWND=723358 parent=1968838 V=True E=True [7,998,1913,999]
        TFlatPanel HWND=1837564 parent=1968838 V=True E=True [7,961,1913,962]
        TFlatPanel HWND=920098 parent=1968838 V=True E=True [7,270,1913,271]
        TGPanel HWND=657828 parent=1968838 V=True E=True [7,1000,1913,1046]
          TdxButton HWND=592268 parent=657828 V=True E=True [13,1006,168,1037]
          TdxButton HWND=1575626 parent=657828 V=True E=True [1729,1006,1908,1037]
          TdxButton HWND=854444 parent=657828 V=True E=True [294,1006,424,1037]
          TdxButton HWND=854456 parent=657828 V=True E=True [174,1006,288,1037]
          TdxButton HWND=919976 parent=657828 V=True E=True [430,1006,581,1037]
        TVirtualStringTree HWND=526868 parent=1968838 V=True E=True [7,271,1913,961]
        TGPanel HWND=1313258 parent=1968838 V=True E=True [7,214,1913,270]
          TdxButton HWND=723366 parent=1313258 V=True E=True [1765,224,1903,260]
          TComboBox HWND=1575364 parent=1313258 V=True E=True [142,239,210,262]
          TComboBox HWND=1509546 parent=1313258 V=True E=True [12,239,139,262]
      TTabSheet HWND=1313298 parent=5571168 V=False E=True [7,191,1913,1046]
        TGPanel HWND=459476 parent=1313298 V=False E=True [7,214,1913,286]
          TComboBox HWND=1312548 parent=459476 V=False E=True [176,255,328,278]
          TComboBox HWND=394076 parent=459476 V=False E=True [52,255,171,278]
        TFlatPanel HWND=590694 parent=1313298 V=False E=True [7,286,169,1046]
          TFourthHintPanel HWND=1245272 parent=590694 V=False E=True [13,983,163,1040]
          TRzCheckList HWND=525570 parent=590694 V=False E=True [11,290,165,970]
        TFlatPanel HWND=2034410 parent=1313298 V=False E=True [7,191,1913,214]
        TFlatPanel HWND=2558390 parent=1313298 V=False E=True [169,286,1913,1046]
          TFlatPanel HWND=2032228 parent=2558390 V=False E=True [171,287,1912,998]
            TFlatPanel HWND=789256 parent=2032228 V=False E=True [216,304,446,541]
              TdxButton HWND=1313090 parent=789256 V=False E=True [216,484,447,531]
          TFlatPanel HWND=592386 parent=2558390 V=False E=True [171,287,1912,998]
            TfrxPreview HWND=985318 parent=592386 V=False E=True [177,293,1911,997]
              TfrxPreviewWorkspace HWND=1771306 parent=985318 V=False E=True [177,293,1911,997]
          TPanel HWND=592290 parent=2558390 V=False E=True [170,287,171,998]
          TGPanel HWND=3605630 parent=2558390 V=False E=True [170,998,1912,1045]
            TPanel HWND=2426776 parent=3605630 V=False E=True [170,998,1912,999]
            TdxButton HWND=2033472 parent=3605630 V=False E=True [177,1006,296,1037]
            TdxButton HWND=1704804 parent=3605630 V=False E=True [300,1006,407,1037]
            TdxButton HWND=2163822 parent=3605630 V=False E=True [410,1006,575,1037]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 1509750 | TfrmFacturacion | Formulario (clase) | True | True |
| 3736996 | TGPanel | Panel/contenedor (clase) | True | True |
| 1116172 | TGPanel | Panel/contenedor (clase) | True | True |
| 5242954 | TGPanel | Panel/contenedor (clase) | True | True |
| 2034372 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 3475162 | TdxButton | Boton (clase) | True | True |
| 592264 | TdxButton | Boton (clase) | True | True |
| 1967152 | TdxButton | Boton (clase) | True | True |
| 5571168 | TPageControl | Pagina/pestanas (clase) | True | True |
| 1968838 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 1313298 | TTabSheet | Pagina/pestanas (clase) | False | True |
| 526886 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1510270 | TGPanel | Panel/contenedor (clase) | True | True |
| 723358 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1837564 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 920098 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 657828 | TGPanel | Panel/contenedor (clase) | True | True |
| 526868 | TVirtualStringTree | Lista/tabla candidata | True | True |
| 1313258 | TGPanel | Panel/contenedor (clase) | True | True |
| 459476 | TGPanel | Panel/contenedor (clase) | False | True |
| 590694 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 2034410 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 2558390 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 592268 | TdxButton | Boton (clase) | True | True |
| 1575626 | TdxButton | Boton (clase) | True | True |
| 854444 | TdxButton | Boton (clase) | True | True |
| 854456 | TdxButton | Boton (clase) | True | True |
| 919976 | TdxButton | Boton (clase) | True | True |
| 723366 | TdxButton | Boton (clase) | True | True |
| 1575364 | TComboBox | Campo/componente candidato | True | True |
| 1509546 | TComboBox | Campo/componente candidato | True | True |
| 1312548 | TComboBox | Campo/componente candidato | False | True |
| 394076 | TComboBox | Campo/componente candidato | False | True |
| 1245272 | TFourthHintPanel | Panel/contenedor (clase) | False | True |
| 525570 | TRzCheckList | Lista/tabla candidata | False | True |
| 2032228 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 592386 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 592290 | TPanel | Panel/contenedor (clase) | False | True |
| 3605630 | TGPanel | Panel/contenedor (clase) | False | True |
| 789256 | TFlatPanel | Panel/contenedor (clase) | False | True |
| 985318 | TfrxPreview | Otro control tecnico | False | True |
| 2426776 | TPanel | Panel/contenedor (clase) | False | True |
| 2033472 | TdxButton | Boton (clase) | False | True |
| 1704804 | TdxButton | Boton (clase) | False | True |
| 2163822 | TdxButton | Boton (clase) | False | True |
| 1313090 | TdxButton | Boton (clase) | False | True |
| 1771306 | TfrxPreviewWorkspace | Otro control tecnico | False | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## CONFIGURACION (declarado)

Formulario visible asociado estructuralmente: TdlgConfig HWND 1116282; padre 395384; 18 nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.

Native exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033403_941eed\native.json

Resumen exacto: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033403_941eed\resumen.json

SHA256: 9B1803FE3D182493FC9B8A92B1F9CBD844732538FA0C7C21C0C55742D8E10FFA

Formularios observados en toda la captura:

| HWND | Clase | Padre | Visible | Enabled |
|---|---|---|---|---|
| 1378186 | TfrmPrin | 2230040 | True | True |
| 1116282 | TdlgConfig | 395384 | True | True |
| 395820 | TfrmClientesNuevo | 395384 | False | True |
| 657568 | TfrmProductos | 395384 | False | True |
| 395286 | TfrmVentas | 395384 | False | True |

Arbol de la rama presentada (nombres de botones omitidos):

~~~text
TdlgConfig HWND=1116282 parent=395384 V=True E=True [2,108,1918,1051]
  TGPanel HWND=1509072 parent=1116282 V=True E=True [2,108,1918,1051]
    TGPanel HWND=527200 parent=1509072 V=True E=True [2,174,1918,180]
    TGPanel HWND=3475358 parent=1509072 V=True E=True [2,132,1918,174]
      TdxButton HWND=592714 parent=3475358 V=True E=True [6,138,204,167]
    TGPanel HWND=1049682 parent=1509072 V=True E=True [2,108,1918,132]
    TPageControl HWND=1705976 parent=1509072 V=True E=True [2,180,1918,1051]
      TTabSheet HWND=461714 parent=1705976 V=True E=True [6,186,1914,1047]
        TFlatPanel HWND=330548 parent=461714 V=True E=True [6,586,1914,677]
        TFlatPanel HWND=527168 parent=461714 V=True E=True [6,426,1914,506]
        TFlatPanel HWND=985636 parent=461714 V=True E=True [6,506,1914,586]
        TFlatPanel HWND=1444218 parent=461714 V=True E=True [6,186,1914,266]
        TFlatPanel HWND=527180 parent=461714 V=True E=True [6,266,1914,346]
        TFlatPanel HWND=2034030 parent=461714 V=True E=True [6,346,1914,426]
      TTabSheet HWND=1312130 parent=1705976 V=False E=True [6,186,1914,1047]
        TGPanel HWND=1245714 parent=1312130 V=False E=True [6,186,1914,1047]
          TdxButton HWND=1312842 parent=1245714 V=False E=True [11,294,247,332]
          TFourthHintPanel HWND=526048 parent=1245714 V=False E=True [11,342,583,367]
~~~

Clasificacion y estados de cada nodo de esta rama:

| HWND | Clase | Tipo candidato | Visible | Enabled |
|---|---|---|---|---|
| 1116282 | TdlgConfig | Formulario/dialogo (clase) | True | True |
| 1509072 | TGPanel | Panel/contenedor (clase) | True | True |
| 527200 | TGPanel | Panel/contenedor (clase) | True | True |
| 3475358 | TGPanel | Panel/contenedor (clase) | True | True |
| 1049682 | TGPanel | Panel/contenedor (clase) | True | True |
| 1705976 | TPageControl | Pagina/pestanas (clase) | True | True |
| 592714 | TdxButton | Boton (clase) | True | True |
| 461714 | TTabSheet | Pagina/pestanas (clase) | True | True |
| 1312130 | TTabSheet | Pagina/pestanas (clase) | False | True |
| 330548 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 527168 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 985636 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1444218 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 527180 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 2034030 | TFlatPanel | Panel/contenedor (clase) | True | True |
| 1245714 | TGPanel | Panel/contenedor (clase) | False | True |
| 1312842 | TdxButton | Boton (clase) | False | True |
| 526048 | TFourthHintPanel | Panel/contenedor (clase) | False | True |

Relacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.

## COMPRAS

BLOQUEADO en el paso 05 del manifiesto interactivo. Sin confirmacion, handle=0, sin native.json. No se asocia formulario, campos, tabla o funcion. No inferir inexistencia. Pendiente solo si resulta relevante y existe acceso seguro o entorno ficticio autorizado.
## Nota de clasificacion de componentes propios — revision final

Los conteos de campos/listas/paneles de la tabla resumen usan patrones de clase conservadores, no un analisis semantico del contenido. Un cero significa que ese clasificador no reconocio ventanas de esa familia; no prueba ausencia funcional de filtros, campos o tablas dibujados dentro de otro componente. Los controles compuestos pueden incorporar partes sin HWND.

Ademas se identifican estas clases tecnicas en las ramas presentadas:

| Modulo | Clase | Cantidad | Candidato tecnico y limite |
|---|---|---|---|
| REPORTES | TBambuListadoTotales | 5 | Listado/resumen compuesto candidato; no leer ni atribuir contenido/columnas |
| REPORTES | TAdvGDIPChartView | 4 | Componente grafico candidato; no se verifican series, magnitudes ni calculos |
| CORTE | TBambuListadoTotales | 19 | Listado/resumen compuesto candidato; no prueba saldo, movimientos o cierre |
| CONFIGURACION | TdlgConfig | 1 | Formulario/dialogo por clase, contado entre los diez formularios aunque el clasificador generico historico lo marque como otro control |

Estos componentes figuran con sus handles, parent y estados en el mapa y el inventario de observaciones; no se agregan de nuevo al total 373. Las clases Button incluyen variantes de botones, como radio, cuando su nombre termina en Button; no todos son acciones de comando. CheckBox, Memo y componentes propios permanecen registrados con su clase exacta aunque no se sumen a campos del clasificador conservador. No hay nombres funcionales de botones disponibles en native.json.