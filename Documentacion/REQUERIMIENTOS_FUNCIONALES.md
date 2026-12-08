# Requerimientos funcionales

| ID | Requisito | Fuente/estado | Prioridad propuesta | Aceptación propuesta |
|---|---|---|---|---|
| DM-RF01 | Catálogo, códigos, precios, departamentos e inactivación | Necesidad A; detalle candidato B/RF01 | P1 | Código único; precio válido; inactivar conserva venta histórica |
| DM-RF02 | Venta local por código/búsqueda y cantidades | A operación familiar; B/RF02; U | P0 | Ticket reproducible; confirmar una vez con líneas históricas; error no deja venta parcial |
| DM-RF03 | Packs y control opcional por componente | A E06/E09; propuesta detallada | P1 | Caso validado de componentes/unidades y falta de stock; no asumir stock infinito |
| DM-RF04 | Inventario y movimientos por punto | A necesidad; B/RF03 | P1 | Saldo concilia con movimientos; ajuste exige motivo y permiso; negativos por validar |
| DM-RF05 | Pagos anotados y caja/turnos | A uso declarado; B/RF04 | P1 | Distinguir efectivo/tarjeta y saldo esperado; no cobrar al terminal; diferencia auditada |
| DM-RF06 | Reporte útil y exportable por período | A E02/E08; B/RF05 | P0 | Destinatario valida columnas; ventas vigentes concilian; CSV abre correctamente sin fórmulas ejecutables |
| DM-RF07 | IVA contenido, estimación y referencia de reserva separadas | A E11/E13; B/RF06 | P0 | Marco identifica qué cifra ve; mostrar fuentes, período, actualización y faltantes; regla final pendiente |
| DM-RF08 | Consulta por punto/consolidada desde Mac | U; B/RF07; A Q07 pendiente | P1 | Filtro local y agregado sin duplicados; antigüedad visible por local |
| DM-RF09 | Venta offline y sincronización diferida | U; B/RF10-12; propuesta técnica | P0 | Venta sin red durable; reintento/ACK perdido no duplica; precio histórico estable |
| DM-RF10 | Usuarios, permisos y auditoría | A E12, matriz pendiente; B/RF08 | P1 | Vendedor no ajusta/administra sin autorización; registrar actor, operación, motivo y resultado |
| DM-RF11 | Respaldo y restauración independiente | U preliminar; B/RF09 propuesta | P0 | Restauración aislada concilia ventas, pendientes y catálogo; RPO/RTO por acordar |
| DM-RF12 | Anulación compensatoria e historial | A Q09; propuesta | P1 | Original permanece; autorización y motivo; compensación única de stock/pago según regla |
| DM-RF13 | Migración controlada por exportación oficial | A Q03; propuesta | P2 | Muestra anonimizada, diccionario, validación/duplicados y reversión; sin conexión interna Eleventa |
| DM-RF14 | Antecedentes administrativos para estimación | A Q01/Q08, propuesta | P1 | Identificar procedencia, completitud, revisión y período; no presumir crédito fiscal validado |

Los IDs DM evitan colisionar RF01–RF15 de A y RF01–RF12 de B. P0/P1/P2 ordenan desarrollo propuesto, no compromisos aprobados. Confirmado por fuentes secundarias del cliente: dolor de reserva, reportes, familiaridad y uso de catálogo/stock/corte/permisos. Confirmado por instrucción del proyecto U: tres POS independientes/offline/Mac. Reglas, campos y alcance de sustitución requieren validación individual. Ningún requisito de esta tabla se marca aceptado integralmente.

Pendientes críticos: definición de reserva y responsable contable; reporte real anonimizado; pack con unidades/control; negativos; fecha comercial y medianoche; autorizaciones de anulación; medios de pago; periféricos; prioridades del primer incremento; RPO/RTO; fuente para datos administrativos; costos y transición desde Eleventa. Clientes fuera de propuesta por A1; créditos/promociones/mayoreo/vales sin eliminación definitiva. No integrar terminales, SII, F29 ni emisión tributaria en este alcance.
