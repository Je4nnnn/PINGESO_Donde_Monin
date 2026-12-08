# ALFA 0.3 — decisiones pendientes con Don Marco

Preparado 14/11/2026. No hay entrevista nueva ni respuestas inventadas. Las comprobaciones manuales anteriores fueron informadas por el usuario; no equivalen a aceptación comercial de este incremento.

| Tema | Pregunta/decisión pendiente |
|---|---|
| Origen | ¿De qué fecha es la exportación y quién autoriza mantener/corregir cada campo? |
| Existencias | ¿Qué representan los seis guiones y mínimos/máximos? Seguirán históricos hasta diseñar Inventario |
| Insumos | ¿Qué operaciones se esperan con esos 24 registros? No excluirlos ni inventar permisos/composición |
| Mayoreo | ¿Es cero un campo sin configurar? No usarlo como precio ni descuento automático |
| Identificadores | Confirmar uso del código de 11 dígitos y formatos futuros; no rellenar ceros ni aplicar checksum como regla de negocio sin validar |
| Departamentos | Confirmar escritura original y autoridad para cambiar clasificación; no normalizar empanadas silenciosamente |
| Productos nuevos | ¿Quién podrá crear/cambiar precios/departamentos y cómo aprobar cambios? No hay sistema de permisos nuevo |
| Reimportación | ¿Se necesita actualizar existentes alguna vez? Diseñar política explícita y preview de diferencias antes de habilitarlo |
| Ticket abierto | Validar que líneas ya agregadas conservan precio; ¿se desea revisión explícita al cambiar catálogo? |
| Inactivos/pendientes | Diseñar cancelación/reconciliación segura cuando se desactiva un producto de un borrador; no borrar solicitudes manualmente |
| Teclado y lector | Observar Enter/F3/F4/F6/F8/F12, códigos largos y foco con lector real |
| Legibilidad | Validar monitor/DPI real; 800×600 requiere desplazamiento horizontal en Productos |
| Respaldo | Acordar responsable, frecuencia, destino independiente autorizado y simulacro de restore; mismo disco no basta |
| Continuación | Priorizar correcciones a Productos/Ventas antes de Inventario, packs, compras o sincronización |

No se implementan inventario operativo, packs, compras, facturación, reglas tributarias definitivas, pagos, sincronización ni panel Mac. La siguiente autorización debe basarse en observación y decisiones reales, no en inferir funciones a partir de la estructura de Eleventa.
