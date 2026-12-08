# Entrega ALFA 0.8.5 — laboratorio (compras persistentes, importación controlada e integración IVA), 25/11/2026

Continuación independiente en `Alfa085` sobre las fuentes de `Alfa084`, conservando intactas todas las versiones anteriores (`Prototipo` a `Alfa084`). Datos exclusivamente ficticios. No apta para producción ni para determinar el F29. No abrir perfiles/bases de versiones anteriores.

Ejecutables empaquetados en `Alfa085/Entrega/0.8.5-laboratorio`: `DondeMonin.Alfa085.exe`, `SyncLab.exe`, `VatFixture.exe`, `CashOpenPath.exe`, `Maintenance.exe`, `CatalogTools.exe`, archivos `.exe.config`, `fuentes_compiladas.json` y `manifest.json`. API/panel en `Alfa085/Integracion`; scripts en `Alfa085/Scripts`. Plataforma sin cambios: C# WinForms x86 (`.NET Framework 4.8.1`), `winsqlite3.dll`, Python 3 estándar loopback y Node solo para verificar JS. Sin instalaciones ni servicios externos.

## Cambios principales implementados (P2 — Compras locales y revisión documental)

1. **Persistencia SQLite inmutable y auditable (`Alfa085/src/Purchases/`):**
   - `PurchaseModel.cs`, `PurchaseSchema.cs`, `PurchaseService.cs` (integrado en `SaleStore.Ensure`/`Validate` mediante `purchase_migrations` v1).
   - Tabla `purchases` con UUID canónico (idempotencia por huella SHA-256), local titular (`COMPARTIDO` o código de local válido), emisor normalizado (`supplier_id`, `supplier_name`), tipo de documento (`FACTURA_AFECTA`, `FACTURA_EXENTA`, `BOLETA`, `NOTA_CREDITO`, `NOTA_DEBITO`, `OTRO`), folio normalizado, fecha de emisión (`YYYY-MM-DD`), período tributario (`YYYY-MM`), `net`, `vat`, `total` enteros CLP (`net + vat = total`), referencia de respaldo externa (`evidence_ref`) y estado de revisión (`REGISTRADO`, `PENDIENTE`, `POTENCIAL`, `RECHAZADO`, `VALIDADO_CON_RESPALDO`, `ANULADO`).
   - Índice único `uq_purchases_active_doc(supplier_id, doc_type, folio) WHERE review_status <> 'ANULADO'` para evitar duplicados sin impedir re-registro tras anulación formal auditada.
   - Triggers SQLite que impiden `DELETE` en `purchases`, impiden `UPDATE` de campos núcleo e impiden `UPDATE`/`DELETE` en `purchase_history`. Todas las operaciones exigen permiso `ADMIN`, concurrencia optimista (`revision`) y registran auditoría en `purchase_history` y `admin_audit` dentro de la misma transacción.
   - **Reglas estrictas de crédito:** toda compra nueva o importada ingresa como `REGISTRADO` (crédito `0`). Solo documentos acreditables con IVA > 0 (`FACTURA_AFECTA`, `NOTA_DEBITO`, `NOTA_CREDITO`, restando esta última) pueden pasar a `VALIDADO_CON_RESPALDO`, exigiendo referencia de respaldo externo y fundamento explícito. `BOLETA` y `FACTURA_EXENTA` son rechazadas si se intenta validarlas.
2. **Importación controlada CSV y XLSX (`Alfa085/src/Purchases/PurchaseImport.cs`):**
   - Lector nativo `.csv` (UTF-8, `;` o `,`) y `.xlsx` (`ZipArchive` + `XmlReader` con `DtdProcessing.Prohibit`, sin Excel ni dependencias externas).
   - Vista previa que valida columnas, formatos CLP enteros, `Neto + IVA = Total`, duplicados internos y contra SQLite; commit atómico todo-o-nada verificando SHA-256 del archivo. Toda fila importada entra en estado `REGISTRADO` (jamás acreditada automáticamente).
3. **Integración en `IVA (F9)` sin agregar pestaña principal «Compras»:**
   - `SimpleVat.cs`, `SimpleVatView.cs`, `ReportsForm.cs`: conserva estrictamente los 7 botones de navegación principal (`Ventas`, `Productos`, `Inventario`, `Corte`, `Reportes`, `IVA`, `Configuración`) y agrega la subpestaña administrativa `Compras y respaldo (admin)` dentro de `IVA (F9)`.
   - `SimpleVatView` muestra el estado de compras locales y crédito de respaldo de laboratorio separado del crédito SII; **`IVA aproximado a pagar` permanece SIEMPRE `NO DETERMINADO`** (y el CSV exporta `CreditoComprasSII;NO DETERMINADO` e `IVAAproximadoAPagar;NO DETERMINADO`).
   - Las compras permanecen estrictamente locales en esta iteración (no se sincronizan todavía con la central hasta validar semántica y permisos con Don Marco, respetando `ALFA083_IVA_Y_COMPRAS.md`).

## Resultados comprobados (25/11/2026)

| Grupo | Resultado y evidencia |
| --- | --- |
| Compilación x86 `/warnaserror+` (25 targets) | **PASS**, build `20261125_015217_3514e23be4a54b109ff3dbe58d83cc43`; entrega `Alfa085/Entrega/0.8.5-laboratorio`. |
| Suites C#/WinForms (19 suites) | **PASS 905 comprobaciones** (861 heredadas + 36 `PurchaseTests` + 8 `PurchaseUiTests`), exit 0: `Evidencias/A085P_20261125_015226_895393e0cd1844b89644f11f3c135327`. |
| Locales variables HTTP/CLI (`LOC-M1` a `LOC-M4`) | **PASS 30 comprobaciones**, exit 0: `Evidencias/A085V_20261125_015449_39428435f7d4414da1926f5e6ce98238` · Lab `V_20261125_015449_4047e3f433844fd89b473ecf2e9b98a6`. |
| IVA mensual HTTP real (regresión 3 fixtures) | **PASS 18 comprobaciones**, exit 0: `Evidencias/A085M_717699d809ac4a268a96206f4e8aed73` · Lab `M_a0e1d1046e0e4b29ae2b818a98876da4`. |
| Recorrido real de caja UI + central | **PASS 54 fixture + 20 UI real + 17 central**, exit 0: Lab `Alfa085/Laboratorios/U_98daad4905674ba2a6714aad0fcf0d5f`. |
| Transporte/regresión sincronización 3 locales | **PASS 95 comprobaciones** (incluye 54 driver C# no sumadas aparte), exit 0: `Evidencias/Alfa085_Sync_20261125_015519_3cccabebb5864dcdbd5f881a6d811b46` · Lab `I_20261125_015519_4d99ee890b6a4eaeb3438c61163f0ec9`. |
| JavaScript real del panel con DOM simulado | **PASS 15 comprobaciones**, exit 0. No certifica navegador físico. |
| Fallo previo conservado y corregido | `Evidencias/A085P_20261125_014951_c1db6d0807c14182ab2a46f782eb27ea`: `PurchaseUiTests` dio timeout al llamar `PerformClick()` sobre un botón en una pestaña no seleccionada de `TabControl` (en WinForms `PerformClick` requiere que el control sea visible). Se ajustó el test para seleccionar primero la subpestaña *Compras y respaldo (admin)* como un usuario real y la suite completa aprobó. |
| Conservación `Alfa084` | Verificada contra manifiesto SHA-256 inicial (362 archivos visibles) en `Evidencias/A085_20261125_014145_adbaf848513442a3ba8d62f873308c7a`. |
| Uso humano, Brave físico, macOS, Lenovo, validación SII real, HTTPS/red real | **NO VERIFICADO / PENDIENTE.** |

## Límites y pendientes que permanecen abiertos

- Validación manual con Don Marco: flujo real de compras/Excel, significado de «dinero que debo reservar», régimen tributario, clasificación real de productos, nombres definitivos de los 2 locales, política de locales inactivos, packs y anulaciones.
- Sincronización de compras con central diferida hasta validar semántica, titularidad y permisos.
- Sincronización real entre equipos/redes distintas (HTTPS, alojamiento central, custodia persistente de credenciales / causa DPAPI `Win32=2`, enrolamiento remoto) sigue pendiente (P3).
- Validación física en Brave, macOS, Lenovo C225 y cortes eléctricos reales sigue pendiente.
