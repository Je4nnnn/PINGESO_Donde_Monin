# Análisis comparativo F3 Productos / F4 Inventario

Revisión aditiva del 11/11/2026. Solo archivos existentes; no se ejecutó el inspector ni se consultó Eleventa. Se ejecutó CompararCapturas.ps1 con salida 0: **73 diferencias por handle** (21 agregados y 52 existentes modificados).

## Selección y procedencia

- A, F3 más reciente válida: [native.json](../Evidencias/Automatizacion_20261111_024602_0c9c38/native.json) y [resumen.json](../Evidencias/Automatizacion_20261111_024602_0c9c38/resumen.json).
- B, F4 válida: [native.json](../Evidencias/Automatizacion_20261111_030146_973966/native.json) y [resumen.json](../Evidencias/Automatizacion_20261111_030146_973966/resumen.json).
- [Comparación nueva](../Evidencias/Automatizacion_cambio_20261111_030454_023e68.json). No reemplaza comparaciones anteriores.
- F3 anterior: Automatizacion_20261111_024204_1e58e9; se descartó por existir una posterior válida. Se revisaron todas las etiquetas F3/F4 de resumen.json; salida native=0, timeout=false y JSON presente en A y B.

| Dato | A: F3 | B: F4 |
|---|---|---|
| timestampUtc | 2026-11-11T05:46:02.5620662Z | 2026-11-11T06:01:46.9506919Z |
| Hora local -03:00 | 02:46:02 | 03:01:46 |
| PID / sesión Windows | 20648 / 1 | 20648 / 1 |
| Ejecutable verificado por inspector | C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe | misma ruta |
| Ventana seleccionada / clase / parent | 1378186 / TfrmPrin / 2230040 | igual |
| Escritorio / estación | Default / WinSta0 | igual |
| Principal | visible y habilitada; maximizada; no minimizada | igual |
| Rectángulo principal | [0,0,1920,1080] | igual |
| Descendientes / limited | 167 / false | 188 / false |
| Trabajador native | exitCode=0; timeout=false; 133 ms | exitCode=0; timeout=false; 148 ms |

Mismo PID, ruta, formulario y sesión Windows: verificado en los registros. La continuidad de instancia es compatible con el intervalo de unos 15 min 44 s y los mismos 167 handles/clases/padres conservados, pero no queda certificada: falta hora de inicio/identificador de instancia y no existe grabación continua. Los handles y PID son reutilizables. sessionId no identifica sesión comercial. El comparador solo exige PID y HWND; esta revisión comprueba además los restantes metadatos. La versión 5.50 del contexto no se midió en estos JSON.

## Clasificación de diferencias

| Categoría | Cantidad |
|---|---:|
| Nuevos en enumeración | 21 |
| Retirados | 0 |
| Existentes que pasan a visibles | 0 |
| Existentes que pasan a ocultos | 47 |
| Cambios enabled | 2 |
| Cambios bounds | 3 |
| Cambios parent | 0 |
| Cambios class | 0 |

Los 47 cambios visible son del subárbol Productos: pasan true → false. No hay controles preexistentes que pasen false → true. Inventario aporta 21 altas: 16 visibles y 5 ocultas. Al no existir en A no se presentan como cambios false → true. Alta significa primera presencia en esta enumeración, sin certificar instante de creación. La nueva rama amplía la jerarquía; ningún control conservado cambia de padre.

Los 52 controles modificados se desglosan en 47 de visibilidad, 2 de habilitación y 3 de geometría, sin solapamiento en este par. El total 73 no cuenta funciones ni acciones. IsWindowVisible depende también de ancestros: ocultar un formulario afecta a sus descendientes sin 47 acciones independientes.

### Habilitación

| HWND | Clase | Padre | A → B |
|---|---|---|---|
| 1245802 | TdxButton | 460910 | True → False |
| 657480 | TdxButton | 460910 | False → True |

Son botones comunes de navegación, fuera del subárbol Inventario; no asignarles F3/F4 por estado o posición sin etiquetas. El cambio es compatible con selección de módulo, pero no prueba permisos o acción.

### Geometría

| HWND | Clase | A | B |
|---|---|---|---|
| 395396 | TFlatPanel | [1733,1054,1752,1079] | [1736,1054,1755,1079] |
| 395312 | TFlatPanel | [1638,1054,1733,1079] | [1641,1054,1736,1079] |
| 395562 | TFourthHintPanel | [1,1054,1638,1079] | [1,1054,1641,1079] |

Rectángulos left/top/right/bottom de GetWindowRect, en coordenadas de pantalla; no x/y/ancho/alto ni mediciones independientes de DPI. Cambios de geometría no prueban reglas comerciales. El orden de enumeración tampoco equivale a cambio de padre o de orden Z.

## Registro íntegro de los 73 cambios

| HWND | Clase | Cambio | Detalle A → B |
|---|---|---|---|
| 264364 | TFlatPanel | changed | visible: true → false |
| 264412 | TFlatPanel | changed | visible: true → false |
| 329942 | Edit | changed | visible: true → false |
| 329954 | TFlatPanel | changed | visible: true → false |
| 330046 | TdxButton | changed | visible: true → false |
| 330052 | TdxButton | changed | visible: true → false |
| 330056 | TFlatPanel | changed | visible: true → false |
| 330060 | TFlatPanel | changed | visible: true → false |
| 330092 | TGPanel | changed | visible: true → false |
| 330242 | TEdit | added | alta en enumeracion; visible=True; padre=395682 |
| 395312 | TFlatPanel | changed | bounds: [1638,1054,1733,1079] → [1641,1054,1736,1079] |
| 395396 | TFlatPanel | changed | bounds: [1733,1054,1752,1079] → [1736,1054,1755,1079] |
| 395496 | TdxButton | changed | visible: true → false |
| 395518 | TdxButton | changed | visible: true → false |
| 395538 | TGPanel | changed | visible: true → false |
| 395562 | TFourthHintPanel | changed | bounds: [1,1054,1638,1079] → [1,1054,1641,1079] |
| 395576 | TdxButton | changed | visible: true → false |
| 395606 | TEdit | changed | visible: true → false |
| 395610 | TRzSpinEdit | changed | visible: true → false |
| 395612 | TFlatPanel | changed | visible: true → false |
| 395660 | TdxButton | added | alta en enumeracion; visible=True; padre=1902660 |
| 395682 | TFlatPanel | added | alta en enumeracion; visible=True; padre=1115940 |
| 395774 | TGPanel | added | alta en enumeracion; visible=False; padre=1247684 |
| 395790 | TPageControl | added | alta en enumeracion; visible=True; padre=1247402 |
| 460936 | TdxButton | changed | visible: true → false |
| 461008 | TGPanel | changed | visible: true → false |
| 461056 | TdxButton | changed | visible: true → false |
| 461064 | TFlatSpinEditFloat | changed | visible: true → false |
| 461116 | TRzPageControl | changed | visible: true → false |
| 461130 | TdxButton | changed | visible: true → false |
| 461158 | TFlatPanel | changed | visible: true → false |
| 461168 | TFlatRadioButton | changed | visible: true → false |
| 461182 | TFlatCheckBox | changed | visible: true → false |
| 461184 | TFlatSpinEditFloat | changed | visible: true → false |
| 461192 | TdxButton | added | alta en enumeracion; visible=True; padre=1902660 |
| 526466 | TBambuCodigoBarras | changed | visible: true → false |
| 526638 | TRzTabSheet | changed | visible: true → false |
| 526772 | TVirtualStringTree | added | alta en enumeracion; visible=False; padre=1247684 |
| 592062 | TFlatEdit | changed | visible: true → false |
| 592148 | TFlatPanel | changed | visible: true → false |
| 592178 | TPageControl | changed | visible: true → false |
| 592222 | TFlatRadioButton | changed | visible: true → false |
| 657480 | TdxButton | changed | enabled: false → true |
| 657568 | TfrmProductos | changed | visible: true → false |
| 657600 | TFlatSpinEditFloat | changed | visible: true → false |
| 657602 | TFlatPanel | changed | visible: true → false |
| 657648 | TRzSpinButtons | changed | visible: true → false |
| 658172 | TFlatPanel | added | alta en enumeracion; visible=False; padre=1247684 |
| 723248 | TFlatSpinEditFloat | changed | visible: true → false |
| 723252 | TcuadProducto | changed | visible: true → false |
| 788534 | TFlatRadioButton | changed | visible: true → false |
| 788710 | TTabSheet | added | alta en enumeracion; visible=True; padre=395790 |
| 853134 | TFlatSpinEditFloat | changed | visible: true → false |
| 919514 | TFlatPanel | changed | visible: true → false |
| 919700 | TdxButton | changed | visible: true → false |
| 919800 | TTabSheet | changed | visible: true → false |
| 985120 | TScrollBox | changed | visible: true → false |
| 1114974 | TfrmInventario | added | alta en enumeracion; visible=True; padre=395384 |
| 1115940 | TBambuCodigoBarras | added | alta en enumeracion; visible=True; padre=788710 |
| 1116448 | TGPanel | added | alta en enumeracion; visible=True; padre=1114974 |
| 1182226 | TdxButton | added | alta en enumeracion; visible=True; padre=1902660 |
| 1245802 | TdxButton | changed | enabled: true → false |
| 1246018 | TFlatComboBox | changed | visible: true → false |
| 1246274 | TFlatSpinEditFloat | changed | visible: true → false |
| 1247078 | TdxButton | changed | visible: true → false |
| 1247402 | TFlatPanel | added | alta en enumeracion; visible=True; padre=1114974 |
| 1247684 | TTabSheet | added | alta en enumeracion; visible=False; padre=395790 |
| 1836080 | TdxButton | added | alta en enumeracion; visible=True; padre=1902660 |
| 1902660 | TGPanel | added | alta en enumeracion; visible=True; padre=1114974 |
| 2032750 | TdxButton | added | alta en enumeracion; visible=True; padre=1902660 |
| 2427318 | TGPanel | added | alta en enumeracion; visible=True; padre=1114974 |
| 3147678 | TdxButton | added | alta en enumeracion; visible=False; padre=395774 |
| 5111882 | TdxButton | added | alta en enumeracion; visible=True; padre=1902660 |

## Contraste documental y alcance

El [análisis F1/F3](ANALISIS_COMPARACION_F1_F3.md) ya documenta TfrmProductos con 53 nodos, de los que 47 estaban visibles; ahora esos 47 se ocultan. TfrmVentas continúa oculto. La nueva clase TfrmInventario y su ascendencia aportan evidencia estructural independiente de Screen, que sigue siendo una declaración manual.

[MODULOS_Y_SUBMODULOS](MODULOS_Y_SUBMODULOS.md), EF08, e [INVENTARIO_FUNCIONAL_ELEVENTA](../INVENTARIO_FUNCIONAL_ELEVENTA.md), EF08, enumeran agregar/ajustar, bajos, reporte, movimientos y kardex como antecedentes documentales. Los siete botones, campo compuesto y árbol/lista de Inventario son compatibles con una interfaz de esas capacidades en términos generales; no permiten mapear cada botón ni acreditar esas funciones. No se reconsultaron fuentes externas: el contraste usa exclusivamente documentación local existente.

El detalle jerárquico y los pendientes están en [MAPA_INVENTARIO_ELEVENTA](MAPA_INVENTARIO_ELEVENTA.md); el plan de continuidad en [ESTADO_MODULOS_ELEVENTA](ESTADO_MODULOS_ELEVENTA.md). DM-RF04 sigue candidato por validar; esta revisión no aprueba requisitos ni cambia el POS.

## Integridad y límites

| Archivo | SHA256 |
|---|---|
| Evidencias/Automatizacion_20261111_024602_0c9c38/native.json | 8291426A64ABBC8A2364F2622C740AF16EA3E644B57DD0FED36D056C800F2618 |
| Evidencias/Automatizacion_20261111_030146_973966/native.json | 2F04E3EFB87E14C1466A7256843367B7F4461BA173A0F5FD0B41D8F1EF14A2CA |
| Evidencias/Automatizacion_cambio_20261111_030454_023e68.json | 032848746022591E6F2AB7CD86650C50F09BD9BCDF3E4C66D925223688337B9C |

limited=false indica que no se alcanzó el límite de enumeración; no garantiza cobertura de controles sin HWND ni instantánea atómica. visible=true no certifica foco, ausencia de oclusión o dibujo correcto. enabled=true puede coexistir con visible=false. No se leyeron títulos, valores, filas, columnas ni datos comerciales. Estas muestras native no actualizan los límites históricos de UIA/MSAA ni acreditan reglas, guardado o accesos de usuario. Inspector Medium y Eleventa High en ambas capturas: la lectura nativa funcionó sin elevar.

Los hashes y la comprobación de conservación se guardan en la carpeta de esta revisión: Evidencias\AnalisisF3F4_20261111_030807_26316f. El script generador rehúsa sobrescribir estos entregables. CompararCapturas.ps1 no se modificó; tampoco fuentes del inspector, evidencias históricas o prototipo.