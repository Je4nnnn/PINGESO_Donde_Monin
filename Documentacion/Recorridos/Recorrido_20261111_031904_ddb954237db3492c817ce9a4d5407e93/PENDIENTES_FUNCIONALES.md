# Pendientes funcionales

Ninguna confirmacion manual ni clase de boton prueba una funcion. El recorrido registra estructura; no ejecuta acciones de negocio. BLOQUEADO/OMITIDO/ERROR/NO_VERIFICADO no significan ausencia del modulo.

| Modulo | Falta validar | Limite actual |
|---|---|---|
| REPORTES | Acceso, etiquetas genericas, filtros y columnas; definiciones y conciliacion | No exportar/imprimir/enviar ni leer cifras reales |
| CORTE | Vista de consulta, permisos y estructura; reglas de turno | No abrir/cerrar caja o turnos, ni copiar importes |
| F2_CREDITOS | Etiquetas/accesos y estructura; reglas de abono | No saldos, cuentas personales, abonos o liquidaciones |
| CLIENTES | Acceso seguro, campos y permisos | No nombres/listas personales ni crear/editar/eliminar |
| COMPRAS | Accesos y estructura de orden/recepcion | No crear registros, recibir/cancelar ni modificar stock |
| FACTURAS | Accesos, campos genericos y disponibilidad | No datos fiscales, emision/cancelacion/timbrado |
| CONFIGURACION | Secciones y etiquetas seguras | No cambios comerciales, credenciales, conexiones, backup/restauracion |
| F1/F3/F4 previos | Etiquetas, columnas, foco, reglas y permisos; Inventario: agregar/ajustar, bajos, movimientos/kardex | Referencias estructurales previas, sin pruebas de negocio |

Si el acceso exige login, cierre de caja, registro u operacion comercial: BLOQUEADO. No forzar navegacion, elevar permisos o modificar Eleventa. La relacion formulario/modulo y cada boton/accion requiere evidencia independiente y segura. Reglas transaccionales esperan entorno ficticio independiente autorizado. No implica desarrollo o aprobacion de funciones del POS.

Limitaciones: snapshot no atomico; handles/PID reutilizables; sessionId es sesion Windows; sin hora de inicio no se certifica continuidad. Visibilidad no prueba foco/oclusion; hidden puede heredarse de ancestros. Tipos por clase son candidatos. UIA/MSAA conservan sus limites anteriores. Resultados y rutas exactas en RESULTADOS_RECORRIDO.md y MAPA_ESTRUCTURAL_COMPLETO.md de esta misma revision.