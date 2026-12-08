# Informe estructural consolidado de Eleventa

Revision aditiva: 2026-11-11T03:44:13.5860672-03:00. **9/10 modulos previstos tienen captura nativa tecnicamente valida (90% de la lista, no de todas las pantallas ni funciones)**. Recorrido nuevo: 6/7 correctos, COMPRAS BLOQUEADO, 0 omitidos y 0 fallidos. No se ejecutaron nuevas inspecciones o pruebas comerciales en esta consolidacion.

## Procedencia y validacion

Manifiesto interactivo mas reciente: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Recorrido_20261111_032327_9fe6a35601dc459688b451e2667003b4\manifiesto.json

Informe correspondiente: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Documentacion\Recorridos\Recorrido_20261111_032327_9fe6a35601dc459688b451e2667003b4\RESULTADOS_RECORRIDO.md

Se excluyeron recorridos SoloInformes y fixtures ficticios. Los seis hashes del manifiesto coinciden; cada registro por modulo coincide con su paso del manifiesto. Se validaron resumen.json y native.json de las nueve capturas: trabajador native exitCode=0, timeout=false, JSON presente y legible; modo, fecha, PID, ruta, HWND, sessionId, escritorio, clase, visibilidad y estructura coherentes. Todos limited=false. La confirmacion del operador declara contexto; no valida automaticamente el modulo ni sus acciones. Las fechas de pasos son inicio de espera: para correlacion temporal usar timestampUtc de native, no confundir ambos relojes.

| Modulo declarado | Estado | Estructura | Confirmado | ExitCode | Native exacto |
|---|---|---|---|---|---|
| REPORTES | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_032913_861085\native.json |
| CORTE | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033059_e1e459\native.json |
| F2_CREDITOS | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033233_fa375c\native.json |
| CLIENTES | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033257_a93b3d\native.json |
| COMPRAS | BLOQUEADO | NO_VERIFICADO | False |  |  |
| FACTURAS | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033338_3c396b\native.json |
| CONFIGURACION | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033403_941eed\native.json |

## Correlacion de las nueve capturas

PID 20648; ejecutable C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe; sesion Windows 1; TfrmPrin HWND 1378186; parent/owner superior reportado 2230040; Default/WinSta0. Principal visible, habilitada, maximizada y no minimizada. Inspector Medium / Eleventa High en los registros: lectura nativa no requiere elevar en estas muestras. No se comprobo continuidad absoluta de instancia: PID/HWND reutilizables, sin hora de inicio; sesion Windows no es turno/caja. La version 5.50 del contexto no esta autenticada por estas capturas, que no incluyen hash/build comercial.

## Conteos sin duplicar observaciones

- **373 handles distintos** en la union de selectedWindow + children de nueve capturas.
- **10 formularios por clase Tfrm*/Tdlg***: 1 principal y 9 formularios de modulo; todos aparecen visibles en al menos una muestra.
- **363 nodos de otras clases**, denominados controles en este informe.
- **372 handles descendientes distintos**, incluyendo los 9 formularios de modulo y excluyendo solo TfrmPrin.
- **1717 observaciones de nodos** contando repeticiones en nueve capturas, no 1717 controles distintos.

No se detecto un mismo handle con clases distintas. Estas cantidades describen registros historicos correlacionados; no acreditan objetos simultaneos ni vida continua de cada handle. No se incluye TApplication 2230040 como nodo contado: es owner/parent reportado, fuera del arbol seleccionado. Los controles sin HWND pueden faltar.

## Subarbol presentado por modulo

Cada raiz es el unico formulario Tfrm*/Tdlg* visible bajo la principal en esa captura. La asociacion por nombre de clase y contexto es evidencia estructural, no certificacion de semantica de botones o flujo. Campos/listas son candidatos por clase. Las paginas y su contenedor cuentan por separado; controles compuestos pueden contar como varias ventanas.

| Declaracion | Formulario candidato | Nodos rama | Visibles | Habilitados | Botones | Campos/componentes | Listas/tablas | Pestanas/paginas | Paneles |
|---|---|---|---|---|---|---|---|---|---|
| F1_VENTAS | TfrmVentas 395286 | 33 | 33 | 33 | 17 | 2 | 1 | 1 | 11 |
| F3_PRODUCTOS | TfrmProductos 657568 | 53 | 47 | 53 | 13 | 16 | 1 | 5 | 15 |
| F4_INVENTARIO | TfrmInventario 1114974 | 21 | 16 | 21 | 7 | 2 | 1 | 3 | 7 |
| REPORTES | TfrmReportes 1182590 | 35 | 11 | 35 | 2 | 0 | 0 | 2 | 21 |
| CORTE | TfrmCorte 1772230 | 70 | 55 | 70 | 4 | 0 | 0 | 3 | 43 |
| F2_CREDITOS | TfrmCreditos 723490 | 14 | 14 | 14 | 3 | 1 | 1 | 2 | 5 |
| CLIENTES | TfrmClientesNuevo 395820 | 59 | 41 | 55 | 6 | 21 | 3 | 2 | 17 |
| FACTURAS | TfrmFacturacion 1509750 | 47 | 26 | 47 | 13 | 4 | 2 | 3 | 22 |
| CONFIGURACION | TdlgConfig 1116282 | 18 | 14 | 18 | 2 | 0 | 0 | 3 | 12 |

COMPRAS no tiene native.json ni formulario asociado verificado. Un estado BLOQUEADO no prueba ausencia de la funcion. Configuracion se identifica como TdlgConfig 1116282, aunque no empieza por Tfrm. No inventar nombres de sus botones.

## Comparaciones estructurales cotejadas

Se reutilizaron siete comparaciones guardadas y se recalcularon desde sus fuentes todos sus handles/campos. Se ejecuto el comparador existente solo para el enlace faltante F4_INVENTARIO → REPORTES, salida 0, sin consultar Eleventa. Compras se omite en CLIENTES → FACTURAS por estar bloqueado. No es cronologia continua de navegacion.

| Par | Total | Altas | Bajas | Pasan visibles | Pasan ocultos | Enabled | Bounds | Parent | Clase | Comparacion exacta |
|---|---|---|---|---|---|---|---|---|---|---|
| F1_VENTAS → F3_PRODUCTOS | 82 | 0 | 0 | 47 | 33 | 2 | 0 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_024614_8a404f.json |
| F3_PRODUCTOS → F4_INVENTARIO | 73 | 21 | 0 | 0 | 47 | 2 | 3 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_030454_023e68.json |
| F4_INVENTARIO → REPORTES | 61 | 35 | 21 | 0 | 0 | 2 | 3 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_034412_ef08b4.json |
| REPORTES → CORTE | 107 | 70 | 35 | 0 | 0 | 2 | 0 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_033404_e7366c.json |
| CORTE → F2_CREDITOS | 86 | 14 | 70 | 0 | 0 | 2 | 0 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_033405_de38cb.json |
| F2_CREDITOS → CLIENTES | 57 | 0 | 14 | 41 | 0 | 2 | 0 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_033405_efcc27.json |
| CLIENTES → FACTURAS | 90 | 47 | 0 | 0 | 41 | 2 | 0 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_033406_764b2a.json |
| FACTURAS → CONFIGURACION | 67 | 18 | 47 | 0 | 0 | 2 | 0 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_033406_43ab5c.json |

Altas/bajas son presencia/ausencia en la enumeracion, sin probar creacion/destruccion efectiva. Ocultos permanecen enumerados. Visibilidad puede heredarse de ancestros; no prueba reglas comerciales, foco, permisos o accion. Varias dimensiones pueden afectar al mismo control: no sumar columnas como funciones. Los cambios de parent se refieren a controles conservados; una rama nueva amplia la jerarquia aunque esa columna sea cero.

## Reutilizacion estructural

TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 es contenedor de formularios hermanos. Ventas, Productos y Clientes permanecen creados y cambian visibilidad; Inventario, Reportes, Corte, Creditos, Facturacion y Configuracion aparecen en sus muestras y faltan en otras. Esto es compatible con vistas persistentes y vistas cargadas a demanda, sin probar su implementacion interna. La barra comun TGPanel 460910 cambia habilitacion de botones; sin etiquetas no asignar funcion ni permiso. Paneles, TdxButton, TEdit y componentes de paginas se repiten como familias de clases, sin implicar mismo comportamiento ni licencia para copiar recursos.

## Suficiente para disenar / insuficiente para cerrar reglas

Hay evidencia suficiente para especificar una interfaz propia con navegacion superior compacta, Ventas/Productos/Inventario separados, formularios hermanos, listas/tablas candidatas y operacion por teclado como direccion del cliente/equipo. No se puede deducir el contrato de datos, etiquetas exactas, columnas, calculos, permisos, mensajes, guardado, devoluciones o consumo de packs a partir de este arbol.

La necesidad principal sigue siendo reserva administrativa/IVA y reportes compartibles, no replicar diez modulos. La [matriz](MATRIZ_ELEVENTA_DONDE_MONIN.md) contiene un anexo de clasificacion actualizado; ELIMINAR excluye de propuesta, nunca modifica Eleventa. AGREGAR significa necesidad propia, no carencia probada del producto comercial.

Se leyo CONTEXTO_MAESTRO y C:\Users\Yvn\Desktop\CONTEXTO_DONDE_MONIN_PARA_IA.md, SHA256 61F19640BEFE06B2C33FA9658C397405550F305EE274D43CF77AE2633B76EC73, coincidente con registro anterior. Es sintesis secundaria; no nueva entrevista o acta de aceptacion. Tres POS offline, sincronizacion diferida y panel Mac son instrucciones U del proyecto; ratificar su operacion y prioridad con Don Marco. La exclusion inicial de Clientes/Compras/Facturas procede de direccion del equipo y uso declarado, no aprobacion de todos los detalles.

## Recomendacion de inicio

Continuar ahora con especificacion y validacion de un incremento minimo reconocible: catalogo ficticio → venta ficticia → resumen diario/IVA contenido estimado → reporte por punto. No empezar aun el POS definitivo. Antes de programarlo: acordar alcance con Marco, formato del reporte, definicion de IVA/reserva con responsable, packs/negativos/permisos y criterios de aceptacion; disponer de casos ficticios trazables y decidir como evolucionar el WinForms existente frente al antecedente Go sin mezclarlos por defecto. No hace falta copiar ni validar todas las funciones de Eleventa para iniciar un incremento aprobado; las funciones excluidas pueden permanecer pendientes.

El [plan funcional](PLAN_PRUEBAS_FUNCIONALES.md) es preparacion, no autorizacion ni prueba ejecutada. No se configuro entorno, instalo software, copio base comercial, emitio documento, vendio, cobro o cerro caja. No se inicio desarrollo del POS.

## Evidencias y auditoria

| Modulo | timestampUtc | Descendientes | limited | Native exacto | SHA256 |
|---|---|---|---|---|---|
| F1_VENTAS | 2026-11-11T05:45:45.1932973Z | 167 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024544_5b98a9\native.json | 7B9EB08902CB72ED5C60BA75B9CE9C9F1E5ABAF96B0FD65C166D0E3457F185B9 |
| F3_PRODUCTOS | 2026-11-11T05:46:02.5620662Z | 167 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024602_0c9c38\native.json | 8291426A64ABBC8A2364F2622C740AF16EA3E644B57DD0FED36D056C800F2618 |
| F4_INVENTARIO | 2026-11-11T06:01:46.9506919Z | 188 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_030146_973966\native.json | 2F04E3EFB87E14C1466A7256843367B7F4461BA173A0F5FD0B41D8F1EF14A2CA |
| REPORTES | 2026-11-11T06:29:13.3617118Z | 202 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_032913_861085\native.json | F0AFA3BE1B24FEBC50B594D7376F86F3D1B6AE2AC3AE950714B53A14F99E34F2 |
| CORTE | 2026-11-11T06:30:59.6067008Z | 237 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033059_e1e459\native.json | 199155B124318E2FA005C479407511FF096AFC5168CC7EE0FB875144A772B9EB |
| F2_CREDITOS | 2026-11-11T06:32:34.0689101Z | 181 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033233_fa375c\native.json | 09753F16FE38D13469B5985D37D8738EC50CDA0ABCE1D76A32687D4FE40AE405 |
| CLIENTES | 2026-11-11T06:32:57.4634193Z | 167 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033257_a93b3d\native.json | 0F8BD781EFE18A61B74C1830EC7020B2B35FBB436386D1ECC4EEE3FCE36A2E89 |
| FACTURAS | 2026-11-11T06:33:38.4907215Z | 214 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033338_3c396b\native.json | FB01CA30BAABECD6B5893F7D64CA62BB75A7BC186E8291C796E3ACB64E405740 |
| CONFIGURACION | 2026-11-11T06:34:03.7193374Z | 185 | False | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033403_941eed\native.json | 9B1803FE3D182493FC9B8A92B1F9CBD844732538FA0C7C21C0C55742D8E10FFA |

Resumenes y hashes adicionales, inventario seguro por observacion y por handle, estadisticas y comparaciones cotejadas: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\ConsolidacionEstructural_20261111_034407_fc540bf392854648b38a5f6a9a2e5620. Arboles y controles detallados en [MAPA_GENERAL_ELEVENTA](MAPA_GENERAL_ELEVENTA.md); limites de cobertura en [COBERTURA_INSPECCION](COBERTURA_INSPECCION.md). Se conservaron evidencias y contenidos previos; dos informes existentes reciben anexos identificados con copia anterior dentro de esta revision.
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