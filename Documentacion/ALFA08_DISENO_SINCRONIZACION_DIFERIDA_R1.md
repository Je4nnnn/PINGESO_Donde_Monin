# Preparación ALFA 0.8 — sincronización diferida, revisión 1

15/11/2026. Diseño técnico únicamente. No hay servicio central, credenciales, outbox operativa, tráfico externo ni envío de información comercial. Complementa 09_ARQUITECTURA_PROPUESTA.md y no atribuye a las alfas capacidades todavía no implementadas.

## Límite local y confirmación

Cada food truck trabaja con su propia base SQLite y proceso WinForms. Venta, líneas, pagos simulados y, cuando se implemente ALFA 0.6, movimientos de inventario y eventos de outbox deben confirmarse dentro de la MISMA transacción. Ningún envío HTTP, autenticación remota o espera de otros carros puede formar parte del commit local. El recibo local confirma persistencia local, no recepción central.

ALFA 0.5 añade pagos y turnos atómicos pero **no añade aún outbox**. No existe inventario operativo en ese incremento. Para ALFA 0.8 habrá una migración aditiva propia, previa copia/verificación y pruebas. No convertir la existencia de esta propuesta en una garantía de sincronización actual.

## Identidades y eventos

Configurar una vez truck_id y device_id UUID durables por equipo; no regenerarlos al iniciar. Vincular los identificadores de laboratorio actuales mediante una tabla de correspondencia revisada, sin cambiar UUID de ventas ni atribuir un origen ficticio a ventas históricas. Las operaciones sin origen acreditado conservarán esa condición.

Propuesta de outbox local:

| Campo | Propósito |
|---|---|
| event_id UUID PRIMARY KEY | Identidad global creada una sola vez y guardada en el commit |
| origin_truck_id / device_id | Procedencia congelada |
| local_sequence INTEGER UNIQUE por device | Orden causal local, no reloj global |
| aggregate_id / event_type / version | Venta confirmada, movimiento, cierre o revisión explícitos |
| occurred_utc / payload / payload_hash | Snapshot inmutable y esquema versionado |
| state / attempts / next_attempt_utc / last_error_code | PENDING, ACKNOWLEDGED o FAILED_REVIEW |
| acknowledged_utc / central_receipt_id | Confirmación central verificable |

El UUID de venta existente es aggregate_id. El event_id se persiste, nunca se regenera al reintentar. Eventos nuevos para compensaciones/correcciones referencian el original; no reescribir ventas o cortes ya confirmados. Los pagos de ALFA 0.5 están identificados por sale_id y conservan el vínculo de turno. Los movimientos futuros tendrán UUID propio e identidad del local; nunca sincronizar un saldo sobrescribiéndolo sin historial.

## Transporte y central

Worker independiente de la UI; lotes pequeños limitados por cantidad y bytes, ejecución solo cuando haya conectividad y backoff exponencial con jitter y máximo de intentos antes de revisión visible. El fallo de red conserva el evento pendiente; no invalida ni bloquea la venta. Reinicio recupera el cursor y los eventos guardados.

API HTTPS autenticada; cuentas/dispositivos con alcance por local. No conexión directa del POS a PostgreSQL ni claves administrativas embebidas. Credenciales de dispositivo protegidas con mecanismos Windows a definir y probar; rotación/revocación, validación TLS normal, sin desactivar certificados. Minimizar datos: no números de tarjeta, secretos, Excel comercial ni logs indiscriminados.

La API valida versión, identidad, local y hash; dentro de una transacción central registra event_id UNIQUE y materializa el cambio. Mismo UUID y mismo hash devuelve recibo previo. Mismo UUID con otro hash genera conflicto y revisión, nunca éxito silencioso. ACK perdido: cliente reenvía el mismo evento; el central no duplica. Cliente guarda recibo y marca ACKNOWLEDGED en una transacción local. Entrega al menos una vez con efectos idempotentes; no prometer transporte exactamente una vez.

Central disponible como servicio administrado fuera de los carros. Los tres equipos no necesitan estar encendidos simultáneamente. El Mac consulta un cliente web HTTPS compatible contra datos consolidados; no aloja el servidor ni requiere permanecer encendido. Debe mostrar última sincronización por local, atraso y alcance temporal de los datos.

## Descargas, conflictos y restauración

Inbox local UNIQUE(event_id), cursor persistido y aplicación del lote en una misma transacción. Lotes incompatibles se conservan para diagnóstico; no omitirlos simulando éxito. Preferir eventos con dependencias dentro del mismo aggregate o secuencia local; no asumir orden universal del reloj.

- Ventas/pagos/cortes: registros inmutables y originarios de un local; duplicados se deduplican por identidad, no por parecido de monto/fecha.
- Catálogo: revisión optimista y autoridad administrativa por acordar; conflicto visible ante edición sobre revisión vieja. El precio de una venta no se recalcula al descargar catálogo.
- Inventario: suma de movimientos por producto/local; ajustes explícitos justificados, sin mezclar carros ni cargar existencias históricas importadas como operativas.
- Operadores/permisos: política de revocación y alcance offline pendiente; el equipo desconectado no puede conocer instantáneamente una revocación remota. Registrar esta ventana de riesgo.
- Reloj incorrecto: alertar y conservar instante declarado; secuencia/UUID determinan identidad, no el reloj.
- Restaurar backup: conservar identidades y eventos. Reenvío de eventos ya recibidos centralmente debe ser idempotente. Una clonación para otro carro necesita nuevo device_id y procedimiento explícito; no duplicar identidades silenciosamente.

## Evaluación posterior del alojamiento

Sin seleccionar ni contratar proveedor en esta fase. Evaluar servicio administrado de bajo costo con API, PostgreSQL, límites de conexiones/almacenamiento/transferencia, disponibilidad real, suspensión por inactividad, costos al crecer, ubicación/retención de datos, exportación y restauración verificable. Verificar precios, términos y protección de datos con documentación vigente cuando se vaya a elegir; no usar estimaciones antiguas como oferta actual.

El respaldo local/central es independiente de sincronizar: una eliminación o corrupción replicada no se recupera por sincronización. Acordar RPO/RTO, retención, cifrado y prueba de restauración aislada. No depender solo del mismo disco del POS.

## Puerta de aceptación futura

Probar desconexión prolongada, pérdida de ACK después de commit central, duplicados, payload cambiado para el mismo UUID, desorden, paginación, cursor perdido, reloj adelantado/atrasado, concurrencia de tres locales, catálogo conflictivo, dispositivo revocado, reinicio del worker, base restaurada y reenvío de eventos ya procesados. En cada prueba la venta local debe seguir confirmando sin red y sin duplicaciones. Auditoría de permisos, TLS, secretos y costos antes de conectar datos reales.
