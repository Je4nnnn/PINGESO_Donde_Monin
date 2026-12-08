# Especificacion preliminar

Estado: borrador para validar con el cliente. A=verificado localmente en Eleventa (ninguna funcion de negocio observada); B=solicitud explicita atribuida al cliente en el encargo; C=propuesta tecnica del equipo; D=candidato pendiente de validar. Una referencia publica de Eleventa se registra separadamente y no se convierte en A. Implementar la demo no implica aprobacion del requisito para produccion.

| ID | Requisito | Origen/estado | Criterio de aceptacion propuesto |
|---|---|---|---|
| RF01 | Productos, precios CLP y categorias | D | Crear/editar/inactivar producto sin alterar ventas anteriores; impedir precio invalido |
| RF02 | Carrito y registro de venta | D | Cantidades positivas, total reproducible, confirmacion atomica; una venta confirmada una sola vez |
| RF03 | Inventario | D | Cada venta genera movimiento asociado y conciliacion; politica de stock negativo por validar |
| RF04 | Apertura, entradas/salidas y cierre de caja | D | Saldo esperado y diferencia auditables por turno y usuario |
| RF05 | Reportes | D | Totales por fecha/local concilian con operaciones registradas |
| RF06 | IVA estimado acumulado diario | B, solicitado | Mostrar debito estimado desde ventas afectas y regla documentada; separar exentas |
| RF07 | Consulta de otros food trucks desde cualquier computador y Mac | B, solicitado | Panel autenticado muestra datos por local y consolidado, indicando antiguedad |
| RF08 | Usuarios y permisos | D | Cajero no cambia configuracion administrativa; autorizaciones auditables |
| RF09 | Respaldo y restauracion | C/D | Restaurar copia en equipo aislado y conciliar numero de ventas |
| RF10 | Venta offline y envio diferido | C, exigencia de arquitectura del encargo | Cortar red no impide venta; recuperar red no duplica ventas |
| RF11 | Identificacion por food truck | C | Cada venta conserva local y dispositivo de origen |
| RF12 | Catalogo central con revisiones | C/D | Conflicto de edicion no modifica precios historicos de venta |

Solicitado tambien conservar facilidad de uso y operaciones esenciales (B), aun sin lista aprobada de operaciones. Son tres instalaciones locales segun contexto suministrado, no inventario comprobado de los tres equipos.

RNF01: operacion local sin internet (condicion de diseno). RNF02: objetivo preliminar de arranque <3s y RAM en reposo <100 MiB en Lenovo, medir en escritorio real; NO aprobado ni demostrado. RNF03: transacciones durables y recuperacion ante corte electrico. RNF04: interfaz compacta utilizable con teclado; verificar 800x600, escalado y lectura con operador. RNF05: comunicaciones TLS y autorizacion por local. RNF06: respaldos independientes, RPO/RTO y retencion por acordar. RNF07: instalacion reproducible, versionada, sin privilegios administrativos en operacion normal. RNF08: registrar errores sin datos personales ni secretos. RNF09: tolerar duplicados y reconexion. RNF10: mantenimiento en Windows soportado o plan de transicion, compatibilidad por validar.

## IVA: alcance de la demostracion

Se utiliza tasa 19% ([SII](https://www.sii.cl/preguntas_frecuentes/impuestos_mensuales/001_130_0572.htm)). Precios ficticios incluyen impuesto: IVA contenido = bruto afecto * 19/119. Se suma bruto afecto por venta y se redondea al peso con AwayFromZero; neto mostrado = total - IVA. Acumulado = suma del IVA redondeado de cada venta de la fecha local. El ejemplo exento es solo para probar la logica, no una clasificacion tributaria real de alimentos. La estimacion es de debito y no impuesto a pagar: no considera credito fiscal, documentos tributarios, devoluciones ni ajustes. Validar tratamiento, redondeo y documentos con el cliente y su asesor antes de uso real.

## Preguntas pendientes

Definir productos/unidades/fracciones; precios y exenciones; metodos de pago y vuelto; anulaciones/devoluciones; turnos y fecha de negocio que cruza medianoche; perifericos e impresion; emision tributaria; permisos; conflictos de catalogo; administracion offline; disponibilidad/retencion del servidor y presupuesto. Confirmar quien puede cambiar precios, existencia inicial, stock negativo, RPO/RTO y alcance de migracion mediante exportaciones oficiales autorizadas.
