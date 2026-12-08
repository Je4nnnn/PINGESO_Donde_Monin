# Inventario funcional de Eleventa — revision adicional

Fecha de consulta: 2026-11-11. Version instalada por registro: MonoCaja 5.00.29.1881; FileVersion del ejecutable 5.0.29.18. La ruta del proceso activo se pudo corroborar nativamente en esta revision. **No hay pantallas o funciones comerciales observadas mediante UIA en la instalacion.**

Clasificacion: **O** observado localmente; **V** evidencia oficial de la linea historica correspondiente; **D5** manual oficial actual clasificado por el sitio como eleventa 5, sin garantia del build exacto; **P** pendiente en este computador. Las filas D5 no se convierten en O ni V por parecido visual o funcional. Las funciones del POS propio no son evidencia de Eleventa.

## Correspondencia de version

El [historial oficial](https://descargas.eleventa.com/HistorialCambios-Produccion.html) documenta **5.00.29, publicada el 30/03/2023**. Sus notas tratan correcciones de facturacion/abonos. No menciona el sufijo 1881: la correspondencia exacta de ese build sigue pendiente de un manual archivado oficial o confirmacion del proveedor, sin contactar terceros automaticamente.

El mismo historial situa cambios de creditos en 5.00.20 y correcciones de exportacion de ventas e inventario bajo en 5.00.28. Son evidencia historica del producto, no prueba de opciones habilitadas en este cliente. Situa Cheque/Transferencia en 5.10.02 e integracion MercadoPago/presto en 5.50; por tanto esas funciones de las guias actuales no se atribuyen a 5.00.29. No se incorporan atajos ni pantallas de eleventa 6.

El [portal oficial](https://eleventa.com/aprender) separa los manuales de eleventa 5 y 6. No se encontro durante esta consulta un manual oficial fijado especificamente a 5.00.29.1881. La URL PDF oficial conocida no pudo abrirse en el navegador de consulta por su tipo de contenido; no se le atribuyo una lectura completa ni se descargaron documentos del cliente.

## Modulos y submodulos documentados

Todas las capacidades de esta tabla requieren verificacion local (P), aun cuando tengan fuente D5.

| ID | Modulo/pantallas documentadas | Fuente y nivel |
|---|---|---|
| EF01 | Barra principal; acceso, fondo inicial, cambio de moneda opcional; minimizar/salir | [Conociendo eleventa](https://eleventa.com/aprender/conociendo-eleventa), D5 |
| EF02 | Venta en curso; producto comun, busqueda, asignacion de cliente, cantidades/granel, descuentos/mayoreo, varias ventas abiertas, verificador, paquetes | [Ventas](https://eleventa.com/aprender/ventas), D5 |
| EF03 | Cobro y seleccion de forma de pago, monto recibido, cambio, impresion/solo registro, notas/cancelacion del cobro | [Cobro](https://eleventa.com/aprender/cobrando-una-venta), D5; excluir modalidades posteriores segun historial |
| EF04 | Movimientos de efectivo, consulta de ventas, devoluciones/cancelaciones | [Ventas](https://eleventa.com/aprender/ventas), D5; no ejecutados |
| EF05 | Creditos, estado de cuenta, saldos, abonos/liquidaciones, consulta anterior | [Credito a clientes](https://eleventa.com/aprender/credito-a-clientes), D5; cambios de creditos documentados antes de 5.00.29 (V) |
| EF06 | Clientes y su administracion | [Indice oficial](https://eleventa.com/aprender), D5; formularios/permisos locales P |
| EF07 | Buscar, crear, modificar, eliminar; kits, departamentos, promociones, catalogo, importacion/exportacion y cambios masivos | [Productos](https://eleventa.com/aprender/productos), D5 |
| EF08 | Control, agregar/ajustar existencias, bajos, reporte, movimientos y kardex | [Inventarios](https://eleventa.com/aprender/inventarios), D5; nombres/columnas locales P |
| EF09 | Proveedores, compras sugeridas/lista, ordenes: generar, enviar, recibir, cancelar, cambiar proveedor | [Compras/proveedores](https://eleventa.com/aprender/modulo-compras-y-proveedores), D5 |
| EF10 | Corte del turno/dia, manejo e historial de turnos, envio de corte | [Cortes y turnos](https://eleventa.com/aprender/cortes-y-turnos), D5; ningun cierre efectuado |
| EF11 | Ventas/ganancias por periodo, departamentos, medios de pago; reportes por cliente | [Reporte de ventas](https://eleventa.com/aprender/reporte-de-ventas) y [por cliente](https://eleventa.com/aprender/reporte-ventas-por-cliente), D5 |
| EF12 | Opciones habilitadas, cajeros, ticket, impuestos/moneda/unidades, hardware, compras, nube, respaldos y actualizaciones | [Configuracion](https://eleventa.com/aprender/configuracion), D5; no se inspeccionan secretos ni se cambia configuracion |
| EF13 | Facturacion electronica mexicana y abonos | Historial 5.00.29 (V) e [indice](https://eleventa.com/aprender), D5; no prueba adecuacion tributaria a Chile |
| EF14 | Servicios opcionales: nube/pulso, recargas, pagos de servicios, tarjetas virtuales y actualizador masivo | [Indice oficial](https://eleventa.com/aprender), D5; disponibilidad y antiguedad exacta P; fuera del alcance aprobado del POS propio |

## Botones, atajos y campos documentales

Esta es una lista de etiquetas de manual, **no un volcado de controles de esta instalacion**. No se presionaron estas teclas sobre Eleventa.

| Pantalla | Accesos/controles documentados | Campos/tablas documentados | Fuente |
|---|---|---|---|
| Navegacion | F1 Ventas, F2 creditos/clientes con credito, F3 Productos, F4 Inventario; botones Configuracion/Facturacion/Corte; Salir y minimizar | Acceso y fondo de caja; cambio de dolar opcional. Sin valores ni credenciales registrados | [Introduccion](https://eleventa.com/aprender/conociendo-eleventa), D5 |
| Venta | Enter agrega; INS Varios; +/− sobre linea; DEL Borrar Art.; F1 vuelve a ventas | Codigo de producto, cantidad, lista de articulos; entrada cantidad*codigo | [Agregar productos](https://eleventa.com/aprender/agregar-productos-venta), D5 |
| Cobro | F12 abre cobro; F1 cobra/imprime; F2 registra; F4 notas; Esc cancela cobro | Forma de pago, monto recibido y cambio | [Cobro](https://eleventa.com/aprender/cobrando-una-venta), D5. Atajos F1/F2/F4 dependen del contexto |
| Producto | F3; Modificar; F10 buscar; Guardar producto; Eliminar este producto | Codigo, descripcion, tipo unidad/granel/kit, costo, precio venta/mayoreo, departamento, impuestos y existencia | [Formulario producto](https://eleventa.com/aprender/crear-modificar-eliminar-productos), D5; no asumir limites o campos de presto para 5.00.29 |
| Catalogo | Catalogo y Exportar | Lista de productos para Excel; columnas exactas del build P | [Exportacion](https://eleventa.com/aprender/exportar-productos-a-excel), D5 |
| Inventario | F4, Reporte de inventario y Exportar | Existencias de productos con control activo; estructura local P | [Reporte inventario](https://eleventa.com/aprender/reporte-de-inventario), D5 |
| Movimientos | Reporte de movimiento; filtros por dia, producto/cajero/departamento y tipo | Hora, descripcion, movimiento, KIT, existencia anterior/tipo, segun manual | [Movimientos](https://eleventa.com/aprender/movimientos-de-inventario), D5 |
| Reportes | Reportes, Periodo; acceso a reporte por cliente | Periodos, ventas, ganancias y agrupaciones. Valores y nombres personales nunca capturados | [Ventas](https://eleventa.com/aprender/reporte-de-ventas), D5 |

Accesibilidad real de Edit/ComboBox/DataGrid/Table, etiquetas asociadas, patrones expuestos, orden de tabulacion, ventanas modales y submenus: **P**. No se infieren tipos UIA a partir de nombres de campos del manual. El inspector anonimiza nombres no incluidos en su lista; un mapa parcial no prueba ausencia de una funcion.

## Flujos descritos, no ejecutados

- Venta documental: entrar a Ventas -> agregar codigo/cantidad -> revisar lista -> abrir cobro -> elegir pago/monto -> finalizar con o sin impresion. Se describe para requisitos; no se ejecuta con informacion comercial. [Cobro](https://eleventa.com/aprender/cobrando-una-venta)
- Producto documental: entrar a Productos -> elegir crear/modificar -> completar datos -> guardar. Eliminar tiene confirmacion especifica. No abrir para cambiar ni guardar durante inspeccion. [Formulario](https://eleventa.com/aprender/crear-modificar-eliminar-productos)
- Consulta administrativa: elegir reporte y periodo, revisar indicadores; el cierre de turno es otra operacion y no debe efectuarse para documentar. [Reportes](https://eleventa.com/aprender/reporte-de-ventas), [turnos](https://eleventa.com/aprender/cortes-y-turnos)

## Exportacion y futura migracion de datos

| Informacion | Opcion oficial documentada | Verificacion del build/ejecucion |
|---|---|---|
| Productos | F3 -> Catalogo -> Exportar a Excel | D5, no ejecutada ni aprobada para datos reales |
| Inventario | Reporte de inventario -> Exportar, requiere control activo | D5, formato/columnas P |
| Movimientos | Reporte de movimientos -> exportacion Excel; impresion/PDF documentados | D5, formato/columnas P |
| Ventas por cliente | Reportes -> Ventas por cliente -> Exportar a Excel | D5, contiene datos personales/comerciales: excluido de esta inspeccion |
| Ventas generales | Historial 5.00.28 menciona correccion de exportacion de ventas | V de la capacidad historica; ruta/alcance exacto de 5.00.29 P; no inventar exportacion general desde la guia de reportes |

Fuentes: [productos/inventario](https://eleventa.com/aprender/exportar-productos-a-excel), [movimientos](https://eleventa.com/aprender/movimientos-de-inventario), [por cliente](https://eleventa.com/aprender/reporte-ventas-por-cliente), [historial](https://descargas.eleventa.com/HistorialCambios-Produccion.html). Preparar el proyecto para otro PC **no requiere exportar datos de Eleventa**.

Para completar el inventario: obtener consulta interactiva anonimizada, registrar modulo/contexto manualmente y contrastar cada fila con version y permisos. No navegar automaticamente, cobrar, modificar existencias, cerrar caja ni exportar datos para completar una celda pendiente.
