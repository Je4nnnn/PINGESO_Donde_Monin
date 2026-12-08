# Continuidad técnica — ALFA 0.8.9 (DONDE MONIN)

## 1. Estado actual del proyecto

- **Última versión verificada y empaquetada**: `Alfa089` (`Alfa089\Entrega\0.8.9-laboratorio`).
- **Build aprobado**: `Alfa089\Builds\20261125_054727_7650b3f4a43b4615b6d7b9daf299b9d0`.
- **Verificación ejecutada**: 1.274 aserciones en verde (JS 21/21, C#/WinForms 976/976 en 24 suites, Compras/Tarjeta sync 11/11, Transversal E2E 13/13, Hardening central 15/15, Locales variables + anulaciones 34/34, IVA mensual 18/18, Apertura UI 54+20+17, Sincronización completa 95/95).
- **Conservación**: `Prototipo` hasta `Alfa088` intactos; el informe de conservación SHA-256 de `Alfa088` queda en `Evidencias\A089_20261125_054116_5670a79ea92e484996800631c05e46fa\alfa088_conservacion_final.json`.

## 2. Progreso acumulado `Alfa084` -> `Alfa089`

- **`Alfa084`**: cardinalidad variable de locales (`LOC-03`/`LOC-04`, `LOC-M1`–`LOC-M4`).
- **`Alfa085`**: compras locales persistentes (P2), revisión documental, importación controlada CSV/XLSX dentro de `IVA (F9)`.
- **`Alfa086`**: anulaciones inmutables y auditadas (`sale_voids` + `VOID_RETURN` + compensación caja `OUT`), mermas `WASTE`, sincronización `SALE_VOIDED`, zona horaria Chile portable.
- **`Alfa087`**: visibilidad local sync/auditoría en `Configuración (F8)`, rate limiting central `429`, respaldo/verificación/restauración de `central.sqlite`, TLS opcional loopback y gestión ADMIN de locales en `panel.html`.
- **`Alfa088`**: desglose Débito vs Crédito en POS (`CashPlan`/`cash_card_breakdown`/`PaymentForm`/`CashForm`), exportación local HTML5 autocontenida e imprimible (`ShareableReport.cs`), pruebas transversales Sección 10.
- **`Alfa089`**: propagación completa de Débito/Crédito (POS → Outbox → Central → Panel Web con `card_breakdown` preservando `sum(payments)==total`) y sincronización atómica de compras de laboratorio (`PURCHASE_RECORDED`, `PURCHASE_REVIEWED`, `PURCHASE_VOIDED` → `purchases_lab`, manteniendo `purchase_credit: null` y `approximate_due: null`).

## 3. Próximos pasos recomendados tras la reunión con Don Marco (P1)

1. **Aplicar decisiones reales de Don Marco (P1)**: régimen tributario definitivo, tratamiento de compras compartidas, política predeterminada de locales inactivos y eventual soporte de packs/combos.
2. **Validación en equipos reales**: prueba manual de arranque/teclado/DPI en PC Lenovo objetivo, y acceso al panel desde macOS/Brave real.
3. **Preparación de despliegue autorizado**: solo tras aprobación expresa, configurar red/HTTPS con certificados administrados y PostgreSQL central.

## 4. Recordatorios obligatorios

- No sobrescribir `Prototipo`..`Alfa089`, evidencias previas ni documentos históricos.
- Ejecutar `Probar.ps1` y las suites Python de integración siempre de forma secuencial.
- Mantener `Crédito compras SII: NO DETERMINADO`, `IVA aproximado a pagar: NO DETERMINADO` y `NO_APTO_LABORATORIO` hasta validación formal.
