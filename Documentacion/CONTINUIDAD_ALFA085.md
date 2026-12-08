# Continuidad ALFA 0.8.5

25/11/2026. Incremento independiente en `Alfa085` sobre `Alfa084` que implementa **P2 (compras locales persistentes, revisión documental auditable, importación controlada CSV/XLSX e integración administrativa en `IVA (F9)`)**, conservando los 7 módulos principales (sin pestaña principal «Compras»), la cardinalidad variable de locales de `Alfa084` y todas las versiones previas intactas.

Build final verificado: `20261125_015217_3514e23be4a54b109ff3dbe58d83cc43`; entrega en `Alfa085/Entrega/0.8.5-laboratorio`. Resultados automatizados PASS: 905 C#/WinForms (19 suites), 30 locales variables (`LOC-M1`–`LOC-M4`), 95 sincronización, 18 IVA mensual HTTP, 15 JS/DOM simulado y recorrido real de caja 54+20+17. Son resultados de laboratorio con datos ficticios; no certifican aceptación de Don Marco, Brave físico, macOS, Lenovo ni uso en producción.

Decisiones técnicas vigentes en `Alfa085`:
- Compras locales en `purchases` y `purchase_history` (`purchase_migrations` v1) con triggers de inmutabilidad, unicidad `(supplier_id, doc_type, folio)` para no anuladas, RBAC `ADMIN` y concurrencia optimista.
- Toda compra registrada o importada (CSV/XLSX) entra como `REGISTRADO` con crédito `0`; validar crédito de referencia de laboratorio (`VALIDADO_CON_RESPALDO`) exige documento acreditable con IVA > 0, referencia de respaldo externo y fundamento explícito.
- `IVA aproximado a pagar` y `CreditoComprasSII` permanecen siempre `NO DETERMINADO`; la nota administrativa separa explícitamente el crédito de respaldo de laboratorio y la referencia neta orientativa sin afirmar cálculo de F29.
- Sin sincronización remota de compras todavía (pendiente de validar semántica y permisos con Don Marco).

Próximos pasos recomendados:
1. Validación manual con Don Marco (P1) cubriendo ventas, corte, IVA diario/mensual, compras/Excel y locales variables para cerrar las preguntas abiertas.
2. **P3 — Preparación de sincronización en red real / despliegue controlado** (portabilidad de zona horaria Chile en central si se aloja fuera de Windows, diseño HTTPS/TLS, custodia persistente de credenciales/DPAPI, enrolamiento remoto y validación en Mac/equipos físicos) o **P4 — Operación cotidiana (packs, mermas, anulaciones/devoluciones)** según prioridades acordadas con Don Marco, siempre en carpeta nueva `Alfa086`.

Git local cerrado en `Alfa085/Versionado` (sin remotos, bases, binarios ni secretos). No publicar ni desplegar sin autorización expresa.
