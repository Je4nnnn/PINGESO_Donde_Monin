# ALFA 0.8 — alternativas remotas sin contratación

Consulta pública genérica: 16/11/2026. No se enviaron archivos del proyecto ni datos a proveedores. No se crearon cuentas, recursos ni despliegues. Precios publicados son referencias en USD, no presupuesto contratado ni precios CLP; sumar impuestos, divisa, tráfico, backups, dominio y mantenimiento. Revalidar región y condiciones antes de decidir.

| Alternativa | Costos y límites verificados | Persistencia / disponibilidad / trabajo pendiente |
|---|---|---|
| Laboratorio local entregado | Sin contratación; usa Windows/Python existentes. Costos de equipo/energía propios. | Solo loopback, depende del PC encendido. No SLA ni acceso Mac remoto. Sirve para probar todo el protocolo sin infraestructura. |
| Render, servicio + PostgreSQL | Servicio web de pago anunciado desde US$7/mes; base y almacenamiento adicionales. Free se suspende tras 15 minutos sin tráfico, filesystem efímero y sin disco persistente gratuito. | No poner SQLite central en filesystem gratuito: se pierde al reiniciar. Plataforma administra TLS; elegir PostgreSQL persistente, backups/restauración y retención según plan. Menos administración de SO; revisar costos completos y SLA contratado. [Hosting oficial](https://render.com/hosting/docker), [límites Free](https://render.com/docs/free), [discos](https://render.com/docs/disks). |
| Fly.io, máquina + almacenamiento/base | Publicación consultada: VM 256 MiB US$2,19/30 días en regiones económicas; 1 GiB US$6,70; volumen US$0,15/GB/mes; PostgreSQL administrado Basic desde US$38/mes, almacenamiento aparte. Trial: 2 horas VM o 7 días, lo que ocurra primero; no nivel gratuito permanente supuesto. | Precio por región/uso; un volumen no aporta alta disponibilidad por sí solo. VM propia con PostgreSQL exigiría parches, backups y restauración administrados por el equipo. TLS y DB privada por diseñar. [Precios oficiales](https://docs.fly.io/about/pricing), [trial](https://fly.io/docs/about/free-trial/). |
| VPS autoadministrado, ejemplo Hetzner | Importe de instancia depende del tipo/región: sin cifra base certificada en esta consulta. Backups publicados como 20% del precio del servidor, siete slots; IP se factura por separado. | Mayor trabajo de SO, HTTPS, firewall, PostgreSQL privado, monitorización y recuperación. Backups de proveedor no reemplazan copia externa ni restauración comprobada. [Facturación oficial](https://docs.hetzner.com/cloud/billing/faq/). |

Los importes pequeños de VM no equivalen al costo de un servicio de ventas confiable. La comparación favorece mantener el laboratorio local ahora; para una siguiente evaluación, comparar el total de servicio administrado + PostgreSQL con un VPS cuyo mantenimiento tenga responsable real. Es una propuesta técnica, no elección aprobada por el cliente.

## Requisitos propuestos para una decisión futura

API disponible aun si Mac y carros están apagados. Objetivo preliminar de disponibilidad mensual 99,5%, RPO central máximo 24 h con backup diario y RTO 8 h; son propuestas para validar, no SLA implementado. Para menor RPO evaluar WAL/PITR de PostgreSQL y recuperación de eventos desde outboxes conservadas, sin asumir que todos los carros estarán disponibles.

Conservar eventos y recibos durante todo el periodo de posibles restauraciones/reintentos; borrar deduplicación prematuramente puede duplicar registros. Versionar migraciones y contratos, alertar cuotas de disco, crecimiento de outbox, antigüedad de última sincronización y fallos persistentes. No caducar ventas offline por edad del evento.

Backups cifrados fuera del servidor principal, retención a definir (propuesta inicial: 7 diarios y 4 semanales), prueba mensual de restauración en entorno aislado y conciliación por origen. Probar también pérdida del servidor, recuperación de credenciales y reenvío idempotente de backups locales viejos. El central no sustituye backups SQLite de cada local.

Antes de contratar: responsable de parches/rotación/revocación, región y tratamiento de datos, presupuesto máximo con alertas, política de exportación/salida del proveedor, HTTPS con certificados válidos, DB sin exposición pública, control de roles/MFA administrativo y logs minimizados. No desplegar `http.server` del laboratorio como servicio público. Requiere implementación y autorización remota posterior.
