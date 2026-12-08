# Matriz Eleventa → DONDE MONIN

| Referencia | Función | Clasificación | Prioridad | Requisito | Evidencia/alcance |
|---|---|---|---|---|---|
| EF01 | Navegación compacta/teclado | CONSERVAR | P0 | DM-RF02 | A1; W, sin interfaz local verificable |
| EF02 | Ticket/búsqueda/cantidades | CONSERVAR | P0 | DM-RF02 | A3; reglas pendientes |
| EF02 | Descuentos, mayoreo, varias ventas, granel | PENDIENTE DE VALIDACIÓN | P2 | DM-RF02 | W; uso específico no ratificado |
| EF03 | Cobro/pagos | MODIFICAR | P1 | DM-RF05 | A medios declarados; registro manual propio, sin integración |
| EF04 | Anulación/devoluciones/movimientos efectivo | MODIFICAR | P1 | DM-RF05/12 | A Q09; permisos y compensación propuestos |
| EF05 | Créditos/abonos | PENDIENTE DE VALIDACIÓN | P2 | DM-RF05 | A1 no eliminación definitiva |
| EF06 | Clientes y reportes asociados | ELIMINAR | P1 | DM-RF06 | A1 dirección del equipo; ratificar con cliente |
| EF07 | Catálogo y departamentos | CONSERVAR | P1 | DM-RF01 | A uso; detalle no aceptado |
| EF07 | Kits/packs | MODIFICAR | P1 | DM-RF03 | A simplificar control; composición pendiente |
| EF07 | Promociones/masivos/importación | PENDIENTE DE VALIDACIÓN | P2 | DM-RF01/13 | W; ninguna prueba local |
| EF08 | Stock, ajustes, kardex, mínimos | MODIFICAR | P1 | DM-RF04 | A carga manual; negativos pendientes |
| EF08 | Máximos/alertas avanzadas | PENDIENTE DE VALIDACIÓN | P2 | DM-RF04 | U lista de análisis, no hallazgo |
| EF09 | Compras/proveedores operativo | ELIMINAR | P2 | DM-RF14 | Fuera de menú inicial A1; antecedentes administrativos siguen necesarios |
| EF10 | Caja/corte/turnos | MODIFICAR | P1 | DM-RF05 | A3, alcance cierre pendiente |
| EF11 | Reportes por período/producto/punto | MODIFICAR | P0 | DM-RF06/08 | A problema de compartir; muestra pendiente |
| EF12 | Usuarios/permisos/respaldo | MODIFICAR | P1 | DM-RF10/11 | A/U; matriz y restauración pendientes |
| EF13 | Facturación mexicana | ELIMINAR | P2 | DM-RF07 | Fuera de propuesta; no equivale a cumplimiento Chile |
| EF14 | Servicios/nube/recargas/terminales | PENDIENTE DE VALIDACIÓN | P2 | DM-RF08 | No incorporados al alcance; W sujeto a edición |
| NUEVO | Visibilidad para reserva/IVA explicada | AGREGAR | P0 | DM-RF07/14 | A E11/E13; definición pendiente |
| NUEVO | POS independientes y outbox | AGREGAR | P0 | DM-RF09 | U, arquitectura propuesta |
| NUEVO | Panel Mac y datos atrasados por punto | AGREGAR | P1 | DM-RF08 | U; validación operativa pendiente |
| NUEVO | Restauración reconciliada tras offline | AGREGAR | P0 | DM-RF11 | Propuesta técnica, no función ausente probada de Eleventa |

ELIMINAR significa excluir de la propuesta inicial, sin modificar Eleventa ni borrar antecedentes. AGREGAR expresa necesidad propia, no prueba que Eleventa carezca de ella. Todos los detalles operativos requieren validación.


## Anexo de consolidacion estructural — 11/11/2026

Esta revision actualiza el alcance de la evidencia local respecto de la matriz historica: nueve capturas validas entre diez modulos previstos; COMPRAS BLOQUEADO. Los formularios y controles estan identificados estructuralmente, sin probar transacciones. Clases o visibilidad no convierten una funcion documental en comportamiento observado. ELIMINAR significa excluir de la propuesta inicial; AGREGAR expresa necesidad propia y no carencia demostrada de Eleventa. Clasificacion vigente propuesta, no aprobacion integral de Marco.

| Funcionalidad | Clasificacion | Sustento y relevancia | Evidencia local / pendiente |
|---|---|---|---|
| Venta familiar, ticket, teclado y navegacion compacta | CONSERVAR | Contexto A, direccion A1 y DM-RF02 | TfrmVentas y barra comun; nombres/reglas/cobro pendientes |
| Catalogo, codigos y departamentos | CONSERVAR | Uso declarado A; DM-RF01 | TfrmProductos; alta/modificacion y campos exactos no probados |
| Packs y componentes con/sin control | MODIFICAR | Menor carga manual, A E06/E09; DM-RF03 | Clases no certifican composicion, consumo o bloqueo; caso real pendiente |
| Stock, ajustes, movimientos/kardex y mermas | MODIFICAR | A valora control pero necesita simplificar; DM-RF04 | TfrmInventario; movimientos/negativos/unidades/permisos pendientes |
| Reportes compartibles por producto/periodo/punto | MODIFICAR | Dolor A E02/E08; DM-RF06/08 | TfrmReportes; columnas, destinatario y exportacion no probados |
| Caja, pagos anotados y corte | MODIFICAR | A uso declarado; DM-RF05/12 | TfrmCorte; apertura/cierre/conciliacion no ejecutados; sin integracion terminal |
| IVA contenido estimado diario y acumulado | AGREGAR | Necesidad administrativa A, instruccion U; DM-RF07 | No deducido de Eleventa; separar contenido, estimacion y reserva; tasa/fuentes/redondeo pendientes |
| Referencia para reservar y antecedentes administrativos | AGREGAR | A E11/E13; DM-RF07/14 | Definir medida, responsable, compras/ajustes/anulaciones y periodos; no impuesto final |
| Administracion de tres puntos | AGREGAR | U exige tres POS; A declara carrito y dos foodtrucks | No confirma simultaneidad; IDs de punto, roles, consulta y consolidacion por acordar |
| Operacion local sin internet | AGREGAR | U, DM-RF09 | Condicion arquitectonica propia; no implementada ni demostrada en referencia |
| Sincronizacion diferida | AGREGAR | U, conectividad ocasional; DM-RF09 | Outbox/UUID/idempotencia/conflictos/antiguedad propuestos; sin conexion implementada |
| Panel administrativo Mac | AGREGAR | U, DM-RF08 | Consulta por punto y consolidada; permisos, antiguedad y acceso seguro pendientes |
| Permisos y auditoria | MODIFICAR | A E12, DM-RF10 | TdlgConfig no demuestra politica; roles y autorizaciones con Marco |
| Respaldo/restauracion por local | AGREGAR | U/propuesta DM-RF11 | RPO/RTO, responsable y restauracion independiente por definir; no carencia probada de Eleventa |
| Clientes y reportes personales asociados | ELIMINAR | Direccion del equipo A1, no necesidad del primer incremento | TfrmClientesNuevo verificado estructuralmente; ratificar exclusion con cliente |
| Compras/proveedores operativos | ELIMINAR | A declara no utilizarlos; fuera de menu inicial | BLOQUEADO local; excluir pantalla no elimina necesidad de antecedentes administrativos |
| Facturacion tributaria mexicana | ELIMINAR | Uso declarado A y alcance propio | TfrmFacturacion detectado; no emitir ni inferir validez tributaria chilena |
| Creditos/abonos | PENDIENTE DE VALIDACIÓN | No eliminacion definitiva A1 | TfrmCreditos detectado; uso y reglas no probados |
| Descuentos, promociones, mayoreo, vales y varias ventas | PENDIENTE DE VALIDACIÓN | Documentales/antecedentes; prioridad segun caso de Marco | Sin prueba comercial; no mapear botones por clase |
| Minimos/maximos, lotes, vencimientos y produccion | PENDIENTE DE VALIDACIÓN | No convertir perecibilidad o documento en compromiso | Negativos/minimos documentales por validar; maximos/lotes no demostrados |
| Integraciones bancarias, terminales, SII/F29, nube y servicios | PENDIENTE DE VALIDACIÓN | Fuera de implementacion actual; no prometer conexion | Sin evidencia de integracion aprobada; emision tributaria fuera de incremento |

Fuentes: CONTEXTO_MAESTRO_DONDE_MONIN.md, CONTEXTO_DONDE_MONIN_PARA_IA.md externo (hash registrado en informe), REQUERIMIENTOS_FUNCIONALES.md, MATRIZ_DECISIONES.md y manifiesto de recorrido 032327. Ver INFORME_ESTRUCTURAL_CONSOLIDADO.md, COBERTURA_INSPECCION.md y PLAN_PRUEBAS_FUNCIONALES.md. No se modifico el estado de aceptacion de los requisitos.