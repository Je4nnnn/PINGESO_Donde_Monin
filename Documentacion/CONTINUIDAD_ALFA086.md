# Continuidad ALFA 0.8.6

25/11/2026. Incremento independiente en `Alfa086` sobre `Alfa085` que completa **P4 (anulaciones de ventas con compensación atómica sin borrar historia + mermas diferenciadas `WASTE` en inventario + sincronización append-only `SALE_VOIDED`/`VOID_RETURN`/`WASTE`)** y añade portabilidad de reloj Chile (`zoneinfo` con fallback Win32) en la central Python. Todas las versiones anteriores (`Prototipo` a `Alfa085`) se conservan intactas.

Build final verificado: `20261125_020824_bbc831d62ffc40109b6f767249aef87f`; entrega en `Alfa086/Entrega/0.8.6-laboratorio`. Resultados automatizados PASS: 940 C#/WinForms (21 suites), 34 locales variables + `SALE_VOIDED`, 95 sincronización, 18 IVA mensual HTTP, 15 JS/DOM simulado y recorrido real de caja 54+20+17. Son resultados de laboratorio con datos ficticios; no certifican aceptación de Don Marco, Brave físico, macOS, Lenovo ni uso en producción.

Decisiones técnicas vigentes en `Alfa086`:
- `sync_schema` v4 (local) y `central.sqlite` schema 4 (central): no abrir ni migrar perfiles o laboratorios de versiones anteriores.
- `sale_voids` es inmutable (`BEFORE UPDATE`/`BEFORE DELETE` abortan), requiere permiso `ADMIN`, revierte stock vía `VOID_RETURN` y compensa efectivo vía `OUT` solo si el turno sigue abierto (jamás altera cortes cerrados históricos).
- Reportes/IVA/CSV y la central excluyen ventas anuladas de los totales vigentes y las reportan separadas (`VoidedCount`/`VoidedGross` / `voided_sales`/`voided_gross`) manteniendo intactos los registros originales.
- Compras locales (`Alfa085`) continúan sin sincronización remota hasta validar semántica y permisos; `IVA aproximado a pagar` y `CreditoComprasSII` permanecen siempre `NO DETERMINADO`.
- Packs compuestos quedan deliberadamente pendientes hasta validar sus reglas exactas con Don Marco.

Próximos pasos recomendados:
1. Realizar sesión de validación manual con Don Marco (P1) probando venta, anulación, merma, corte, IVA/compras y panel de locales variables, para cerrar las preguntas pendientes.
2. Tras esa validación: **P3 (infraestructura de sincronización real HTTPS/TLS, custodia persistente de credenciales, enrolamiento multi-equipo y prueba física en Mac/Lenovo)** y eventual soporte de packs/reglas reales en `Alfa087`.

Git local cerrado en `Alfa086/Versionado` (sin remotos, bases, binarios ni secretos). No publicar ni desplegar sin autorización expresa.
