# Especificación original de interfaz DONDE MONIN

> Revisión de consolidación: 11/11/2026. Especificación propuesta, salvo evidencia o solicitud identificada. No acredita aceptación del cliente ni operación comercial.

Navegación superior Ventas, Productos, Inventario, Corte, Reportes e IVA. Ticket central, acciones compactas, fuentes legibles, sin imágenes/marcas/recursos de Eleventa. Clientes fuera de propuesta A1; no usar barra lateral/tarjetas del diseño anterior como dirección vigente. Cobro es provisional: no observado en V02. Todas estas pantallas son objetivo, salvo la demo limitada Ventas/Resumen que existe.

Convenciones propuestas: Tab/Shift+Tab con foco visible; Enter solo acción inequívoca; Esc cancela diálogo sin confirmar venta; atajos contextuales anunciados. No reutilizar F1 de navegación como confirmación irreversible. Mensajes propios explican campo y corrección sin información privada. Estados vacío/cargando/error/éxito/permiso denegado/offline explícitos. Doble clic no duplica efectos. Los indicadores técnicos viven en detalle de administración, salvo antigüedad relevante.

## UI01 — Ventas

- Objetivo: Armar ticket familiar.
- Campos/tablas: Código/búsqueda, cantidad; tabla código, descripción, precio, cantidad, importe, existencia conocida.
- Botones/acciones: Agregar/Enter, Buscar, Cantidad, Quitar, Vaciar, F12 Cobrar.
- Validaciones: Vacío/desconocido/cantidad inválida; stock según regla pendiente; no cambiar precio histórico.
- Navegación: Cobro UI02; F3 Productos/F4 Inventario propuestos; Esc no destruye sin aviso.
- Requisitos: DM-RF01/02/03/04.
- Dependencias: Catálogo local, composición, permisos.

## UI02 — Cobro

- Objetivo: Confirmar registro manual del pago.
- Campos/tablas: Total, medio, recibido y vuelto si efectivo.
- Botones/acciones: Confirmar, Cancelar/Esc.
- Validaciones: Carrito no vacío, importe suficiente, doble confirmación idempotente; error conserva intención.
- Navegación: Modal desde UI01; éxito retorna ticket y actualiza resumen.
- Requisitos: DM-RF02/05/07/09.
- Dependencias: Venta durable, caja y pagos; sin terminal real.

## UI03 — Productos

- Objetivo: Gestionar catálogo.
- Campos/tablas: Código, descripción, precio CLP, departamento, activo, control, unidad y composición.
- Botones/acciones: Buscar, Nuevo, Guardar, Inactivar; importar solo tras validación.
- Validaciones: Código único; precio válido; kit sin ciclo; unidades/composición por definir; revisión optimista.
- Navegación: F3 propuesto; detalle de pack; volver preservando cambios pendientes.
- Requisitos: DM-RF01/03/13.
- Dependencias: Repositorio catálogo y permisos; importador futuro.

## UI04 — Inventario

- Objetivo: Consultar saldos y movimientos por punto.
- Campos/tablas: Código/nombre, local; tabla saldo, unidad, control, actualización; filtros de movimientos.
- Botones/acciones: Buscar, Movimientos, Agregar/Ajustar autorizado.
- Validaciones: Motivo/cantidad/unidad; negativos/mermas y mínimos por validar; sin edición silenciosa de saldo.
- Navegación: F4 propuesto; detalle movimiento; volver a venta.
- Requisitos: DM-RF03/04/10.
- Dependencias: Catálogo, libro movimientos y actor.

## UI05 — Caja y corte

- Objetivo: Comprender turno y diferencia.
- Campos/tablas: Turno/local, fondo, pagos, entradas/salidas, contado, esperado y diferencia.
- Botones/acciones: Consultar, Registrar movimiento, Abrir/Cerrar con confirmación.
- Validaciones: Un turno activo según regla; importes/motivo; cierre único; medianoche pendiente.
- Navegación: Menú Corte; resumen a reportes/IVA.
- Requisitos: DM-RF05/10/12.
- Dependencias: Venta/pago, permisos y auditoría.

## UI06 — Reportes

- Objetivo: Compartir información útil.
- Campos/tablas: Período, punto/todos, estado; tabla ventas por producto y pagos, pendientes separados.
- Botones/acciones: Consultar, Exportar, Limpiar filtros.
- Validaciones: Rango válido; acceso; conciliar fuente; exportación evita ejecución de fórmulas y columnas privadas.
- Navegación: Desde navegación superior; detalle de venta UI08.
- Requisitos: DM-RF06/08.
- Dependencias: Ventas históricas, definiciones de reporte y formato validado.

## UI07 — IVA y reserva

- Objetivo: Explicar medida administrativa.
- Campos/tablas: Período/local; IVA contenido, acumulado, antecedentes, fecha, completitud; reserva solo con regla aprobada.
- Botones/acciones: Consultar, Ver fuentes; registrar antecedentes solo con permiso y diseño validado.
- Validaciones: Faltantes visibles; no rotular como impuesto a pagar; fechas/redondeo/ajustes por validar.
- Navegación: Desde venta/corte/reportes; volver conserva ticket.
- Requisitos: DM-RF07/14.
- Dependencias: Ventas y política contable validada, no SII.

## UI08 — Historial y anulación

- Objetivo: Consultar y corregir con trazabilidad.
- Campos/tablas: ID, fecha comercial, líneas históricas, estado, pagos y motivo.
- Botones/acciones: Ver, Solicitar anulación, Confirmar autorizado.
- Validaciones: Original inmutable; compensación única; stock/caja según regla; motivo obligatorio.
- Navegación: Desde reportes/ventas anteriores; retorno a origen.
- Requisitos: DM-RF12/10.
- Dependencias: Snapshots, permisos, movimientos y auditoría.

## UI09 — Sincronización

- Objetivo: Conocer antigüedad sin impedir venta.
- Campos/tablas: Último envío/recepción, pendientes, error genérico, local/dispositivo.
- Botones/acciones: Reintentar, Ver conflictos.
- Validaciones: Sin reintentos duplicadores ni datos privados en error; resolver conflicto exige permiso.
- Navegación: Indicador discreto → detalle; venta disponible offline.
- Requisitos: DM-RF08/09.
- Dependencias: Outbox/inbox, identidad y API futura.

## UI10 — Consulta administrativa Mac

- Objetivo: Consultar cada carro y consolidado.
- Campos/tablas: Local/período, ventas, pagos, última recepción por local.
- Botones/acciones: Consultar, Exportar autorizado.
- Validaciones: Datos atrasados explícitos; aislamiento/rol; no sumar duplicados.
- Navegación: Navegador autenticado; detalle local → reporte.
- Requisitos: DM-RF06/08/10.
- Dependencias: API/PostgreSQL y autenticación futura.

## UI11 — Acceso y permisos

- Objetivo: Identificar operador y alcance.
- Campos/tablas: Identificador, secreto no expuesto; roles/alcance en vista administrativa separada.
- Botones/acciones: Entrar, Salir, Administrar autorizado.
- Validaciones: Denegación segura; duración offline/revocación por definir; no guardar claves en texto.
- Navegación: Inicio → venta; administración separada.
- Requisitos: DM-RF10.
- Dependencias: Identidad local, autorización y política de sesiones.

## UI12 — Respaldo y recuperación

- Objetivo: Recuperar operación verificablemente.
- Campos/tablas: Fecha, versión, estado/integridad; destino autorizado, sin secretos visibles.
- Botones/acciones: Crear copia, Verificar, Restaurar con procedimiento.
- Validaciones: No reemplazar datos activos sin copia; restauración aislada y conciliación; identidad dispositivo.
- Navegación: Administración; progreso y resultado; fuera del flujo de cobro.
- Requisitos: DM-RF11.
- Dependencias: SQLite, migraciones, almacenamiento autorizado y auditoría.

Validación de UI: Marco completa ticket → cobro ficticio → comprensión IVA → consulta corte; registrar errores/ayudas, interpretación de cifra y cambios. Medir tarea con su operador antes de aceptar accesibilidad, familiaridad o ahorro. No realizar aquí venta real ni trasladar la maqueta a producción.
