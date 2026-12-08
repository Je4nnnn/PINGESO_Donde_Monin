# Preparación ALFA 0.8 — revisión 2 tras Inventario y Configuración

15/11/2026. Documento nuevo que complementa ALFA08_DISENO_SINCRONIZACION_DIFERIDA_R1.md sin sobrescribirlo. **ALFA 0.8 no implementada**: no hay outbox operativa, API, servidor, cloud ni transmisión de datos. Esta revisión mapea el diseño a las tablas actuales de laboratorio 0.6/0.7.

## Identidades actuales y futura procedencia

| Registro actual | Identidad conservada | Uso futuro |
|---|---|---|
| sales/sale_lines | UUID de venta y posición | Aggregate de venta, precios/nombres/pagos/impuesto congelados |
| cash_payments | sale_id único y shift_id | Parte del mismo evento de venta, sin números de tarjeta ni datos bancarios |
| cash_shifts/cash_commands/cash_closures | UUID de turno/comando/cierre | Apertura, movimientos y cierre inmutables, origen por asignación revisada |
| stock_local | UUID local y etiqueta inmutables | truck_id del perfil; no regenerar al iniciar |
| stock_sales | venta + local UUID | Procedencia explícita de ventas nuevas vinculadas |
| stock_movements | UUID, local/producto, referencia/venta/posición | Movimiento deduplicable; no sincronizar saldo sustituyendo historia |
| product_details | product_id inmutable/revisión | Catálogo versionado, sin recalcular ventas anteriores |
| admin_audit | UUID, UTC, actor, acción | Trazabilidad local; filtrar información necesaria antes de exportar |

Las ventas legadas sin stock_sales, turnos anteriores a vincular local y etiquetas de operador no constituyen origen global acreditado. Una migración futura debe conservar su condición, no inventar truck_id retrospectivo ni cambiar UUID. Mapear origen antiguo solo mediante procedimiento revisado/auditado. Las cuentas locales identificadas por username no equivalen a una identidad global de operador; incorporar correspondencia posterior explícita.

Generar device_id durable nuevo una sola vez por instalación autorizada, además del truck_id. Una copia de perfil para pruebas no puede conectarse como si fuera el dispositivo original. Restauraciones y clonaciones necesitan procedimiento de identidad sin reiniciar secuencias silenciosamente.

## Outbox propuesta, aún ausente

Migración propia posterior con tabla outbox(event_id UUID PRIMARY KEY, device_id, truck_id, local_sequence, aggregate_id, type, schema_version, occurred_utc, payload, payload_hash, state, attempts, next_attempt_utc, last_error_code, acknowledged_utc, central_receipt). Unique(device_id,local_sequence).

Insertar evento de venta dentro del mismo SaleStore BEGIN IMMEDIATE que venta/líneas/impuestos/pagos/stock, antes de COMMIT. No reconstruirlo mediante un timer posterior al commit. Apertura/movimiento/cierre de caja, comandos de stock y cambios administrativos exportables tendrán su evento en su respectiva transacción. Error de outbox revierte el commit local; fallo posterior de internet no afecta la venta confirmada.

Estados PENDING, ACKNOWLEDGED y FAILED_REVIEW con últimos intentos/errores visibles. La retransmisión utiliza el event_id/payload ya persistidos. No crear otro UUID porque el ACK se perdió. Un ajuste/corrección es otro evento referenciado, no edición silenciosa de una venta o cierre.

## Protocolo central y cliente Mac

Worker separado de la UI; lotes acotados por tamaño/cantidad, backoff exponencial con jitter y pausa offline. Nunca HTTP ni espera de internet dentro de la transacción de venta. Los tres carros pueden apagarse en momentos diferentes; central administrado independiente de ellos y del Mac.

API HTTPS autenticada por dispositivo/local, validación TLS normal y permisos por ámbito. Transacción central en PostgreSQL: UNIQUE(event_id), validar schema/hash/procedencia y materializar cambios. Mismo UUID/mismo hash devuelve recibo anterior; hash distinto genera conflicto visible. Guardar ACK/cursor localmente de forma transaccional. Entrega al menos una vez con efectos idempotentes, no promesa de transporte exactamente una vez.

Descarga por cursor durable e inbox UNIQUE(event_id), aplicando evento y cursor en la misma transacción local. Catálogo con revisión optimista; no last-write-wins sin autorización. Stock consolidado por producto/local derivado de movimientos; no sumar ni confundir carros. Cierres permanecen separados por turno/origen; diferencias no alteran ventas.

Mac: cliente web HTTPS compatible con navegación/consultas consolidadas y fecha de última sincronización por local. El WinForms actual permanece exclusivo de Windows; no se afirma que ese ejecutable funcione nativamente en macOS. Mantener DTO/reglas de dominio y contratos separados de UI y del adaptador winsqlite3 para facilitar nuevos clientes.

## Seguridad y datos

Las sales/hashes de contraseñas de admin_users son exclusivamente locales: **no incluir contraseñas, hashes, sales, backups completos ni journals privados en payload de sincronización**. Autenticación de API/dispositivos será distinta de las etiquetas de caja y de los usuarios locales. No incrustar claves administrativas o acceso PostgreSQL en el cliente.

Definir custodia protegida/rotación/revocación de tokens con mecanismos del SO; antes de transmitir, auditoría de payloads, permisos y minimización. La revocación remota no se conoce instantáneamente offline: política explícita de riesgo, no garantía inventada. Los logs técnicos y rutas privadas no se envían automáticamente.

Respaldo independiente de sincronización. Probar restauración de eventos enviados y pendientes: los reenviados deben deduplicarse. La corrupción/borrado replicado no se recupera solo sincronizando. Evaluar después proveedor administrado, disponibilidad, cuotas, costos vigentes, ubicación, retención y restauración; no contratar ni cotizar por inercia en estas fases.

## Pruebas de aceptación futuras

Dos días offline, tres locales concurrentes, ACK perdido tras commit central, duplicados/desorden, payload cambiado para el mismo UUID, paginación/cursor perdido, reloj erróneo, conflicto de catálogo, dispositivo revocado, worker interrumpido, perfil restaurado y clonación de dispositivo. Conservar siempre unicidad e integridad local; ninguna caída de internet puede detener una venta local. Hasta ejecutar esa puerta, el documento no acredita sincronización funcional.
