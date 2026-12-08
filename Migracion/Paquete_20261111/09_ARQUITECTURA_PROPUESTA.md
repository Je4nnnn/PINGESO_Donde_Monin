# Arquitectura propuesta, sin servicios desplegados

Tres POS Windows independientes: presentacion WinForms -> servicios de aplicacion -> dominio -> repositorios SQLite. Cada local confirma ventas sin red. Un agente de sincronizacion envia a una API HTTPS central; solo la API accede a PostgreSQL administrado en nube. El Mac consulta un panel web autenticado contra la misma API. No se expone PostgreSQL directamente a internet ni se requiere servidor fisico adicional del cliente. Hosting y costos requieren decision posterior.

SQLite es candidato por almacenamiento embebido, bajo consumo y transacciones. Seleccionar proveedor .NET Framework y binario nativo x86 mantenido, licencia y version antes de incorporarlo; no instalado. Usar archivo local en disco, no compartirlo por red ni copiarlo abierto como respaldo. PostgreSQL permite transacciones, restricciones unicas y consultas consolidadas. No esta instalado ni conectado.

## Modelo y limites transaccionales

Tablas propuestas: Truck, Device, Product, ProductRevision, Sale, SaleLine, Payment, StockMovement, CashSession, CashMovement, Outbox, Inbox, SyncCheckpoint y Audit. IDs UUID generados localmente; secuencia monotona por dispositivo para transporte. Guardar localId/deviceId, esquema del evento, instante UTC, fecha comercial local, moneda, cantidades y precios/impuestos historicos. No depender del reloj local para unicidad ni orden global. La demo en memoria todavia no tiene estas garantias durables.

En una misma transaccion SQLite: insertar venta, lineas, pago, movimientos y evento outbox. Confirmar al cajero solo despues del commit durable. Reiniciar tras fallo conserva operaciones confirmadas. Evaluar WAL, synchronous=FULL y pruebas de corte real; no prometer que toda unidad de disco respeta flush. Venta inmutable tras confirmar: anulacion o devolucion son eventos compensatorios con referencia, permisos y auditoria.

## Protocolo propuesto

El agente envia lotes pequenos con eventId estable; API valida esquema, identidad, permisos y local. Transaccion PostgreSQL inserta evento con UNIQUE(eventId) y materializa cambio; ante repeticion con mismo hash responde recibo previo; payload diferente para mismo ID se rechaza y alerta. Perdida de respuesta tras commit: cliente reintenta mismo evento, nunca crea otra venta. ACK se persiste localmente antes de marcar outbox enviado. Hay entrega al menos una vez y efectos idempotentes, no una promesa de transporte exactamente una vez.

Descargas usan cursor central durable, paginacion e inbox UNIQUE(eventId); aplicar cambio y cursor en misma transaccion local. Orden por secuencia para dependencias del mismo dispositivo; cursor central para cambios administrativos. Guardar ultimo intento, ultimo exito de envio/descarga, pendientes, error y antiguedad de datos por local. Backoff exponencial con jitter y limite, pausa sin conectividad; lotes iniciales sugeridos <=100 eventos, ajustar con mediciones del Lenovo y hotspot. Ningun local requiere otro POS encendido.

## Conflictos y recuperacion

Catalogo con autoridad central y revision optimista: edicion sobre revision obsoleta genera conflicto visible, no last-write-wins silencioso. Precio usado en venta conserva snapshot aunque llegue un cambio posterior. Stock se deriva de movimientos por local; ajustes identificados y auditados, no sobrescritura de un saldo central. Caja pertenece a local/turno; no fusionar cierres. Definir si se permite stock negativo y quien resuelve conflictos. Eventos invalidos van a cuarentena con error visible; no bloquear indefinidamente todo el lote. Migraciones versionadas con copia previa y compatibilidad de protocolo durante transicion.

TLS con validacion de certificado; autenticar dispositivos y usuarios con alcance por local; no secretos embebidos ni conexion directa desde POS a PostgreSQL. Almacenamiento de tokens protegido por mecanismos Windows por definir. El panel muestra marca temporal por local y avisa datos atrasados. No enviar datos personales innecesarios.

Respaldo independiente: snapshot consistente mediante API de backup SQLite, copias versionadas con integridad comprobada y destino separado autorizado; backups centrales con restauracion a punto en el tiempo segun servicio. Definir cifrado, retencion, RPO/RTO y ensayar restauracion aislada antes de produccion. Una restauracion no puede reiniciar IDs/secuencias sin reconciliacion: preservar outbox, deduplicacion central y registrar nueva identidad de dispositivo si corresponde. Sincronizacion no protege de borrado o corrupcion replicada.

Pruebas futuras obligatorias: corte antes/despues de commit, ACK perdido, duplicados, desorden, dos dias offline, reloj incorrecto, cursor reiniciado, conflictos de precios, dispositivo revocado y restauracion con eventos ya enviados. Ninguna conexion ni sincronizacion real implementada en esta fase.
