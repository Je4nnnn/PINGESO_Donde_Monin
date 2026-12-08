# Arquitectura objetivo propuesta

Continuar sobre las fuentes conservadas, sin construir un POS nuevo en esta sesión. La base WinForms ligera sigue siendo candidata para hardware antiguo. El Go histórico aporta estados e idempotencia documentados, pero no operación independiente sin servidor y depende de un componente excluido: no adoptarlo automáticamente. No instalar proveedores ni decidir nube por disponer de PC potente.

```mermaid
flowchart LR
  A[POS Windows por punto] --> L[(SQLite local)]
  A --> O[Agente diferido y outbox]
  O -->|HTTPS ocasional| API[API central]
  API --> P[(PostgreSQL)]
  M[Panel navegador Mac] -->|HTTPS| API
```

## Capas y modelo

WinForms → servicios de aplicación → dominio → interfaces de repositorio. Adaptador SQLite local y transporte desacoplado, tareas cortas fuera del hilo UI. Un monolito modular local evita cinco servicios por carro; el API central se mantiene separado. Versionar contrato sin imponer microservicios por pantalla. Verificar exigencias académicas concretas antes de declarar cumplimiento de LPS.

Entidades: Local, Device, User/Role, Product/Revision, KitComponent, Sale, SaleLine, Payment, StockMovement, CashSession/Movement, Outbox, Inbox, SyncCheckpoint y Audit. UUID para entidades/eventos; localId/deviceId/actorId; eventSchemaVersion; secuencia creciente por dispositivo; instante UTC, fecha comercial y zona explícitos. No usar reloj como identidad ni orden total. CLP en decimal/entero según política acordada; cantidades escaladas si se valida granel. Snapshot de descripción, precio, tasa y composición histórica por línea; venta confirmada inmutable.

## Transacción y sincronización

En una transacción local: venta, líneas, pago, movimientos y outbox. Confirmar UI tras commit durable, nunca tras el envío. Evaluar WAL y synchronous con proveedor x86 mantenido, archivos en disco local, migraciones y recuperación: [SQLite describe atomicidad y límites de hardware](https://www.sqlite.org/atomiccommit.html). No compartir archivo SQLite por red.

Envío al menos una vez: lote pequeño con eventId, origen, secuencia, versión y hash de contenido. API valida autenticación, pertenencia al local, esquema y reglas; transacción central inserta eventId único y sus efectos. Misma clave/contenido retorna recibo previo; misma clave/payload distinto genera conflicto, sin aplicar. Una [restricción única PostgreSQL](https://www.postgresql.org/docs/current/ddl-constraints.html) apoya deduplicación; no sustituye la transacción del dominio. ACK perdido produce reintento del mismo evento; guardar ACK local antes de retirar pendiente. No prometer entrega exactamente una vez.

Descarga por cursor durable y paginación; inbox deduplica y aplica cambio/cursor en una transacción. Secuencias por dispositivo para dependencias, no ordenar por hora de Windows. Backoff con jitter, lotes iniciales propuestos de hasta 100 eventos y límites medidos en hotspot; pausa sin red. Distinguir errores temporales de rechazo permanente; cuarentena visible por evento para no perder datos ni bloquear todo el flujo.

## Conflictos, inventario y caja

Catálogo central con revisión optimista; edición obsoleta abre conflicto explícito, sin último escritor silencioso. Precio histórico no cambia al descargar catálogo. Stock por local derivado de movimientos, sin fusionar saldos absolutos; catálogo indica qué componentes se controlan. Negativos, kits, transferencias y reservas requieren acuerdo. Anulación es compensación única con permiso/motivo. Caja pertenece a turno/local; no fusionar cierres ni asignar el día por reloj sin regla comercial.

## Seguridad y operación

API HTTPS, certificado validado; solo backend accede a PostgreSQL. Identidad de dispositivo y usuario, autorización por local y rol también en servidor. Tokens protegidos mediante mecanismos Windows por definir; nunca en fuentes/logs. Sin credenciales comerciales ni conexión Eleventa. Administración sensible offline necesita política de duración/revocación y auditoría; no asumir revocación inmediata sin red. Panel Mac muestra última recepción y antigüedad por cada punto, no un consolidado presentado como tiempo real.

Respaldo independiente de sincronización: snapshot consistente con [Backup API de SQLite](https://www.sqlite.org/backup.html), versión, integridad, cifrado/destino/retención autorizados. Central con recuperación según proveedor aún sin elegir. RPO/RTO y costo mensual requieren presupuesto de Marco. Probar restauración aislada; preservar IDs/outbox/inbox, reconciliar eventos enviados; no clonar una identidad de dispositivo a dos POS activos. Restauración no reinicia deduplicación ni recrea ventas.

Pruebas futuras: commit interrumpido, disco lleno, respuesta perdida, duplicados concurrentes, desorden, dos días offline, reloj incorrecto, conflicto de catálogo, revocación, migración fallida y restore tras ACK. Medir arranque/RAM/latencia antes de fijar soporte antiguo. Nada de esta arquitectura está implementado o desplegado por esta revisión.
