# Continuidad Codex — ALFA 0.5 y plan acelerado

15/11/2026. Leer AGENTS, contextos/continuidad anteriores, `ALFA05_ENTREGA_Y_PRUEBAS.md`, `ALFA05_ESQUEMA_Y_RECUPERACION.md` y `ALFA06_07_REANUDACION_AUTORIZADA.md`.

**Autorización vigente del usuario:** desarrollar secuencialmente 0.5→0.6→0.7 sin volver a pedir confirmación si las puertas críticas pasan. Esta instrucción supera los antiguos límites de no iniciar 0.5. Sin producción, datos reales, Eleventa, Excel original, tecnologías descartadas ni conexiones externas. Si faltan recursos para todas las fases, entregar checkpoint consistente.

Última versión funcional entregada en esta ejecución: **ALFA 0.5.0**, no 0.6/0.7. Estas dos fases no están implementadas ni tienen migraciones parciales. Inicio `Alfa05/IniciarLaboratorio.cmd`; binario `Alfa05/Entrega/0.5.0-laboratorio/DondeMonin.Alfa05.exe`. Perfil Ficticio independiente con tres productos y cero ventas; preservar perfiles previos y no migrarlos automáticamente.

Corte, turnos, movimientos de efectivo y pagos mixtos simulados implementados. Venta/líneas/impuesto/pago atómicos en SaleStore. Checkout/IntentJournal conservan pago durable y reintento UUID; CashJournal usa sobre/hash para comandos. Cierre único, snapshot inmutable y recuperación de respuestas perdidas; sin correcciones de cierres implementadas. UI clásica compartida; Reportes incluye pestaña de cortes, IVA conserva reglas. Inventario/Configuración pendientes y deshabilitados.

Regresión final: `Evidencias/Alfa05_Pruebas_20261115_162221_b27b150da36646faba2ca9dc58e54cdf/`, **658 principales PASS, todos exit 0**. Build `Alfa05/Builds/20261115_162218_1d6ed284e50b439691b33974972087c0/`. Incluye 583 heredadas + 51 CashTests + 24 CashUiTests. Dos interrupciones de proceso con pagos antes/después de commit y recuperación en proceso nuevo, carrera venta/cierre, migración fallida, corrupción de pendientes y backup/restore. Smoke del binario real tres inicios/cierres normales exit 0; chequeo de perfil entregado exit 0.

Protección P: `Evidencias/A05_58b88fe09bf2462b9010eb9fb8f0f25e/`, 1678 archivos previos sin diferencias; copia recuperable 0.4.2 con 54 archivos cotejados. Manifiestos fuente/binario/conservación en P y build. No borrar fuentes, evidencias, journals ni cerrar procesos del operador para probar.

El journal de ventas antiguo sin pago se admite sin inventar medios. Sin turno, UI ofrece confirmación explícita de venta legada sin pagos; no se impusieron restricciones retroactivas a históricos. No usar un ejecutable viejo para escribir una base 0.5. Operadores aún no están autenticados: fase 0.7 debe resolver permisos reales de laboratorio sin contraseñas planas ni roles elegidos libremente.

Antes de iniciar 0.6 verificar este checkpoint y preservar 0.5; luego migración de inventario con movimientos UUID por local y actualización dentro de la misma transacción de venta, sin tratar HistoricalStock como saldo operativo. Política de insuficiencia explícita, seguimiento opcional y carga inicial verificable. No comenzar 0.7 hasta superar integridad/idempotencia/recuperación de 0.6. Las instrucciones completas de reanudación están en su documento; no pedir de nuevo autorización ya concedida.

Diseño futuro 0.8 documentado en `ALFA08_DISENO_SINCRONIZACION_DIFERIDA_R1.md`, sin outbox implementada ni red. Persisten pendientes de validación Don Marco/contador, Lenovo/DPI/jornada/energía, respaldo independiente, correcciones auditadas y accesibilidad. No declarar resuelto 0xE0434352 ni GetChildCount. Referencia visual PNG ausente en 0.4.2 sigue sin cotejo; no inventarlo.
