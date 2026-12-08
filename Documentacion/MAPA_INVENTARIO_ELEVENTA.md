# Mapa estructural de Inventario de Eleventa

Revisión 11/11/2026. Fuente: [F4 native](../Evidencias/Automatizacion_20261111_030146_973966/native.json). Inventario identificado por clase **TfrmInventario, HWND 1114974**, visible y habilitado, dentro de TfrmPrin 1378186. Su subárbol tiene **21 nodos: raíz y 20 descendientes**, todos nuevos respecto a [F3](../Evidencias/Automatizacion_20261111_024602_0c9c38/native.json).

Ascendencia comprobada por parent: TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → TfrmInventario 1114974. Productos 657568 y Ventas 395286 son ramas hermanas ocultas en F4; no pertenecen a Inventario. TApplication 2230040 es parent/owner superior reportado de la principal, no el formulario funcional seleccionado.

Inventario ocupa [2,108,1918,1051], igual zona funcional que Productos: 1916 × 943. Todas las relaciones de este árbol vienen de parent, no del orden de enumeración.

## Árbol completo del subárbol Inventario

V=visible, E=enabled. Se conserva el orden de enumeración solo como presentación. Las etiquetas funcionales están omitidas.

~~~text
TfrmInventario HWND=1114974 V=True E=True [2,108,1918,1051]
  TGPanel HWND=2427318 V=True E=True [2,178,1918,184]
  TGPanel HWND=1902660 V=True E=True [2,132,1918,178]
    TdxButton HWND=2032750 V=True E=True [803,140,974,168]
    TdxButton HWND=1182226 V=True E=True [626,140,797,168]
    TdxButton HWND=461192 V=True E=True [139,140,239,168]
    TdxButton HWND=1836080 V=True E=True [456,140,620,168]
    TdxButton HWND=5111882 V=True E=True [245,140,450,168]
    TdxButton HWND=395660 V=True E=True [10,140,133,168]
  TGPanel HWND=1116448 V=True E=True [2,108,1918,132]
  TFlatPanel HWND=1247402 V=True E=True [2,184,1918,1051]
    TPageControl HWND=395790 V=True E=True [3,185,1917,1050]
      TTabSheet HWND=788710 V=True E=True [7,191,1913,1046]
        TBambuCodigoBarras HWND=1115940 V=True E=True [161,231,443,258]
          TFlatPanel HWND=395682 V=True E=True [161,231,443,258]
            TEdit HWND=330242 V=True E=True [192,235,439,254]
      TTabSheet HWND=1247684 V=False E=True [7,191,1913,1046]
        TFlatPanel HWND=658172 V=False E=True [7,267,1913,269]
        TGPanel HWND=395774 V=False E=True [7,220,1913,267]
          TdxButton HWND=3147678 V=False E=True [1737,229,1904,257]
        TVirtualStringTree HWND=526772 V=False E=True [7,269,1913,1046]
~~~

## Tipos y asignación segura

| Grupo | Evidencia técnica | Interpretación y límite |
|---|---|---|
| Formulario | TfrmInventario 1114974 | Asociación estructural a Inventario, reforzada por Screen del operador |
| Botones | TdxButton 2032750, 1182226, 461192, 1836080, 5111882, 395660 en TGPanel 1902660 | Seis visibles/habilitados en barra; etiquetas y acciones exactas pendientes |
| Botón adicional | TdxButton 3147678 en TGPanel 395774 | Séptimo botón; oculto por la rama de pestaña no presentada |
| Campo de edición | TEdit 330242 dentro de TFlatPanel 395682 y TBambuCodigoBarras 1115940 | Visible/habilitado. Clase compuesta sugiere entrada de código de barras; etiqueta, finalidad exacta y validación no verificadas; sin contenido leído |
| Tabla/lista candidata | TVirtualStringTree 526772 | Existe y está oculta; candidato a árbol/lista tabular. Columnas, filas, saldos y propósito no verificados |
| Paneles | TGPanel 2427318, 1902660, 1116448, 395774; TFlatPanel 1247402, 395682, 658172 | Siete contenedores (cuatro TGPanel y tres TFlatPanel); dos ocultos: 395774 y 658172 |
| Contenedor de pestañas | TPageControl 395790 | Visible; no se consultó índice de selección |
| Pestañas | TTabSheet 788710 visible y 1247684 oculta | Dos páginas detectadas, nombres/acciones pendientes; visibilidad no prueba pulsación o foco |

Total: 1 formulario + 7 botones + 7 paneles + 1 contenedor de pestañas + 2 páginas + 1 componente compuesto de código + 1 edición + 1 árbol/lista = 21. Hay 16 nodos visibles y 5 ocultos; los 21 tienen enabled=true. Los cinco ocultos son TTabSheet 1247684, TGPanel 395774, TdxButton 3147678, TFlatPanel 658172 y TVirtualStringTree 526772. No son funciones ausentes ni errores por estar ocultos.

## Registro de pertenencia

| HWND | Padre | Clase | Visible | Enabled |
|---|---|---|---|---|
| 330242 | 395682 | TEdit | True | True |
| 395660 | 1902660 | TdxButton | True | True |
| 395682 | 1115940 | TFlatPanel | True | True |
| 395774 | 1247684 | TGPanel | False | True |
| 395790 | 1247402 | TPageControl | True | True |
| 461192 | 1902660 | TdxButton | True | True |
| 526772 | 1247684 | TVirtualStringTree | False | True |
| 658172 | 1247684 | TFlatPanel | False | True |
| 788710 | 395790 | TTabSheet | True | True |
| 1114974 | 395384 | TfrmInventario | True | True |
| 1115940 | 788710 | TBambuCodigoBarras | True | True |
| 1116448 | 1114974 | TGPanel | True | True |
| 1182226 | 1902660 | TdxButton | True | True |
| 1247402 | 1114974 | TFlatPanel | True | True |
| 1247684 | 395790 | TTabSheet | False | True |
| 1836080 | 1902660 | TdxButton | True | True |
| 1902660 | 1114974 | TGPanel | True | True |
| 2032750 | 1902660 | TdxButton | True | True |
| 2427318 | 1114974 | TGPanel | True | True |
| 3147678 | 395774 | TdxButton | False | True |
| 5111882 | 1902660 | TdxButton | True | True |

## Contraste y funciones pendientes

El inventario documental EF08 describe agregar/ajustar existencias, inventario bajo, reporte, movimientos y kardex. Estas clases no permiten convertir siete botones en siete funciones: no se capturaron nombres, encabezados ni páginas adicionales. Dos páginas técnicas no prueban que existan exactamente dos submódulos funcionales. La lista oculta no prueba un reporte consultado.

| Función o dato | Estado actual | Validación que falta |
|---|---|---|
| Vista principal Inventario | Estructura local verificada | Etiquetas genéricas, foco y relación acción/estado por observación manual segura |
| Entrada/búsqueda por código | Inferencia por clase compuesta + TEdit | Etiqueta y comportamiento; no introducir códigos reales ni ejecutar búsqueda como prueba |
| Agregar existencias | Documentada, sin correspondencia local | Botón exacto, campos, cantidades y efecto; requiere entorno ficticio autorizado |
| Ajustar existencias | Documentada, sin correspondencia local | Motivo, permisos, signo, auditoría, efecto y errores; no ensayar sobre stock real |
| Inventario bajo | Documentada | Acceso, encabezados/filtros sin valores; regla y umbral exactos pendientes |
| Reporte de inventario / exportación | Documentada | Asociación a página/tabla, columnas y control activo; no exportar información comercial |
| Movimientos / kardex | Documentada | Navegación, filtros y columnas; trazabilidad de operaciones no probada |
| Control de stock por producto | Documentado | Opciones, unidades y dependencia de Producto; no editar configuración |
| Negativos y mínimos/máximos | Pendiente | Reglas concretas, mensajes y permisos; no inferir máximos a partir de mínimos documentados |
| Kits/packs, granel y devoluciones | Pendiente | Consumo por componente, unidades y compensaciones, con casos ficticios futuros |
| Permisos, errores y persistencia | No verificados | Roles, denegaciones, límites y guardado; lectura estructural no los demuestra |

No se requiere desarrollar otro inspector. Continuidad y comandos en [ESTADO_MODULOS_ELEVENTA](ESTADO_MODULOS_ELEVENTA.md). No se modificó el catálogo, inventario o ventas. No se implementaron funciones del POS.