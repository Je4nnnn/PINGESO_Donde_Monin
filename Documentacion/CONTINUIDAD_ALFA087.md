# Continuidad ALFA 0.8.7

25/11/2026. Incremento independiente en `Alfa087` sobre `Alfa086` que agrega visibilidad de estado de sincronización y auditoría `admin_audit` en `Configuración`, rate limiting `429`, respaldo/restauración verificada de `central.sqlite` (SQLite Backup API + SHA-256), soporte opcional TLS loopback y gestión de estado de locales + visualización de anuladas en `panel.html`.

Build final verificado: `20261125_042708_b791c5710c3d4efb8ad3473e74c936c7`; entrega en `Alfa087/Entrega/0.8.7-laboratorio`. PASS: 949 C#/WinForms (22 suites), 15 hardening/respaldo central, 34 locales variables + `SALE_VOIDED`, 95 sincronización, 18 IVA mensual, 19 JS/DOM y 54+20+17 caja UI.

Git local cerrado en `Alfa087/Versionado`. Siguiente incremento autorizado (`Alfa088`): resumen ejecutivo compartible/imprimible local desde Reportes/IVA y suite transversal de aceptación (Sección 10: cambio de día/mes Chile, caída central sin bloquear ventas offline, respaldo y restauración POS + Central con re-sincronización sin duplicados).
