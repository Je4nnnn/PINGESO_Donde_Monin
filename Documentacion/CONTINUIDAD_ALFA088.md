# Continuidad técnica — ALFA 0.8.8 (DONDE MONIN)

## 1. Estado actual del proyecto

- **Última versión verificada y empaquetada**: `Alfa088` (`Alfa088\Entrega\0.8.8-laboratorio`).
- **Build aprobado**: `Alfa088\Builds\20261125_044307_d7912c403ce547cdb395eb15022ad347`.
- **Verificación ejecutada**: 1.250 aserciones en verde (JS 19/19, C#/WinForms 965/965 en 23 suites, Transversal E2E 13/13, Hardening central 15/15, Locales variables + anulaciones 34/34, IVA mensual 18/18, Apertura UI 54+20+17, Sincronización completa 95/95).
- **Conservación**: `Prototipo` hasta `Alfa087` intactos; el informe de conservación SHA-256 de `Alfa087` queda en `Evidencias\A088_20261125_043210_d4d78e4201a647d5b0f58bbccef08d2d\alfa087_conservacion_final.json`.

## 2. Progreso acumulado `Alfa084` -> `Alfa088`

- **`Alfa084`**: cardinalidad variable de locales (`LOC-03`/`LOC-04`, `LOC-M1`–`LOC-M4`), alta/inactivación/reactivación dinámica sin recompilar POS.
- **`Alfa085`**: compras locales persistentes (P2), revisión documental (`REGISTRADO` -> `PENDIENTE`/`POTENCIAL`/`RECHAZADO`/`VALIDADO_CON_RESPALDO`), importación controlada CSV/XLSX integrada dentro de `IVA (F9)`.
- **`Alfa086`**: anulaciones inmutables y auditadas de ventas (`sale_voids` con reversa atómica de stock `VOID_RETURN` y compensación de caja `OUT`), mermas `WASTE`, sincronización `SALE_VOIDED` de punta a punta, zona horaria Chile portable (`zoneinfo` + Win32).
- **`Alfa087`**: visibilidad local de sincronización y auditoría en 5ª pestaña de `Configuración (F8)`, rate limiting central (`HTTP 429` + `Retry-After`), respaldo/verificación/restauración consistente de `central.sqlite` vía SQLite Backup API + SHA-256, TLS opcional en loopback, aviso de anuladas y gestión de estado de locales en `panel.html`.
- **`Alfa088`**: desglose Débito vs Crédito en `CashPlan`/`cash_card_breakdown`/`PaymentForm`/`CashForm` (conservando `Card = Debit + Credit`), exportación local HTML5 autocontenida e imprimible (`ShareableReport.cs` + botón `Exportar HTML`), y pruebas transversales de aceptación Sección 10 (`TransversalTests.cs` + `ProbarTransversal.ps1`).

## 3. Próximos pasos recomendados (cuando Don Marco valide P1)

1. **Sesión de validación con Don Marco (P1)**: confirmar régimen tributario real, manejo de compras compartidas entre carros, política predeterminada de locales inactivos, reglas de packs/combos y flujo real de anulación/merma.
2. **Sincronización de compras locales y desglose Débito/Crédito hacia la central** (`Alfa089` candidato): una vez validadas las reglas de compras compartidas con Don Marco, propagar `PURCHASE_RECORDED`/`PURCHASE_REVIEWED` y el desglose `debit`/`credit` en `SALE_CONFIRMED` al panel central.
3. **Validación física en terreno/equipos objetivo**: pruebas manuales en el PC Lenovo destino (DPI/velocidad/teclado), acceso al panel desde macOS/Brave real y revisión de despliegue HTTPS en red real (solo con autorización expresa).

## 4. Recordatorios obligatorios

- No sobrescribir `Prototipo`..`Alfa088`, evidencias previas ni documentos históricos.
- Ejecutar `Probar.ps1` y las suites Python de integración siempre de forma secuencial (no en paralelo).
- Mantener `IVA aproximado a pagar: NO DETERMINADO` y `NO_APTO_LABORATORIO` hasta validación formal y pruebas en ambiente autorizado.
