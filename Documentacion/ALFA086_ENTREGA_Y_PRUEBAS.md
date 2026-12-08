# Entrega ALFA 0.8.6 — laboratorio (anulaciones auditadas, mermas de inventario y reloj Chile portable), 25/11/2026

Continuación independiente en `Alfa086` sobre las fuentes de `Alfa085`, conservando intactas todas las versiones anteriores (`Prototipo` a `Alfa085`). Datos exclusivamente ficticios. No apta para producción ni para determinar el F29. No abrir perfiles/bases de versiones anteriores (`sync_schema` v4 y `central.sqlite` schema 4).

Ejecutables empaquetados en `Alfa086/Entrega/0.8.6-laboratorio`: `DondeMonin.Alfa086.exe`, `SyncLab.exe`, `VatFixture.exe`, `CashOpenPath.exe`, `Maintenance.exe`, `CatalogTools.exe`, archivos `.exe.config`, `fuentes_compiladas.json` y `manifest.json`. API/panel en `Alfa086/Integracion`; scripts en `Alfa086/Scripts`. Misma plataforma: C# WinForms x86 (`.NET Framework 4.8.1`), `winsqlite3.dll`, Python 3 estándar loopback y Node solo para verificar JS. Sin instalaciones ni servicios externos.

## Cambios principales implementados (P4 — Anulaciones auditadas + Mermas + Portabilidad reloj central)

1. **Anulaciones de ventas con trazabilidad y compensación atómica (`Alfa086/src/Sales/SaleVoid.cs`):**
   - Tabla inmutable `sale_voids` (`sale_void_migrations` v1) con triggers `BEFORE UPDATE`/`BEFORE DELETE` (`SALE_VOID_IMMUTABLE`), unicidad por `sale_id` (una venta solo se anula una vez), idempotencia por UUID (`voidId`) + huella SHA-256, permiso **`ADMIN`** obligatorio y auditoría `SALE_VOID` en `admin_audit`.
   - **Nunca borra ni modifica ventas históricas:** `sales`, `sale_lines` y `sale_tax` permanecen 100% intactas.
   - **Compensación de inventario:** si la venta descontó existencias, `StockSchema.RestoreForVoid` inserta movimientos compensatorios inmutables de tipo **`VOID_RETURN`** (`delta = +qty`, `UNIQUE(kind, sale_id, position)`).
   - **Compensación de caja:** si la venta tuvo pago en efectivo y su turno sigue abierto (`cash_active`), registra automáticamente un movimiento compensatorio `OUT` en `cash_movements` + `cash_commands` + outbox `CASH_MOVEMENT` para que el cierre concilie al peso exacto (`SHIFT_OPEN_OUT`). Si el turno ya está cerrado, **jamás modifica el corte histórico cerrado** y registra explícitamente `SHIFT_CLOSED_MANUAL_ADJUSTMENT`.
   - **Reportes, IVA, CSV y UI (`SalesReports.cs`, `SimpleVat.cs`, `ReportsForm.cs`):** excluye las ventas anuladas de los totales vigentes (`Gross`, `Tax`, `Taxable`, `Products`), informándolas por separado en `VoidedCount`/`VoidedGross`, advertencia IVA, CSV (`VentasAnuladasCantidad`, `VentasAnuladasBrutoCLP`), pestaña `Ventas anuladas` (`ReportVoidedGrid`) y barra de anulación `ADMIN` en `Operaciones` (`VoidSaleReason` + `VoidSaleButton`).
2. **Mermas diferenciadas en inventario (`WASTE`):**
   - `StockModel.cs`, `StockSchema.cs`, `InventoryForm.cs`: agrega tipo de movimiento **`WASTE`** (`delta < 0`, motivo obligatorio, respeta `REJECT`/`ALLOW_NEGATIVE`) y botón **`Merma`** (`StockWaste`) en `InventoryForm`, diferenciando en el kardex las mermas de salidas operativas (`OUT`), ventas (`SALE`), devoluciones por anulación (`VOID_RETURN`) y ajustes (`ADJUST`).
3. **Sincronización append-only (`sync_schema` v4 / `central.sqlite` schema 4) y reloj Chile portable:**
   - `Outbox.cs`, `OperationEvents.cs`, `contracts.py`, `projection.py`, `lab.py`, `monthly_vat.py`, `panel.html`: incorpora evento `SALE_VOIDED` (con unicidad `VOID:<sale_id>` en `entity_claims`) y soporte de `WASTE` y `VOID_RETURN` en `STOCK_MOVEMENT`. La central conserva intacto el evento `SALE_CONFIRMED` original, descuenta la venta anulada de los totales/IVA reportando `voided_sales`/`voided_gross` aparte y concilia `sales_reconciled` y kardex.
   - `monthly_vat.py`: `chile_today()` utiliza `zoneinfo.ZoneInfo('America/Santiago')` con fallback transparente al Win32 `Pacific SA Standard Time` (preparando portabilidad del servicio central a Linux/macOS además de Windows).

## Resultados comprobados (25/11/2026)

| Grupo | Resultado y evidencia |
| --- | --- |
| Compilación x86 `/warnaserror+` (27 targets) | **PASS**, build `20261125_020824_bbc831d62ffc40109b6f767249aef87f`; entrega `Alfa086/Entrega/0.8.6-laboratorio`. |
| Suites C#/WinForms (21 suites) | **PASS 940 comprobaciones** (905 heredadas + 29 `SaleVoidWasteTests` + 6 `SaleVoidWasteUiTests`), exit 0: `Evidencias/A086P_20261125_020835_2258d4604c97418dab66e389aa4d7b06`. |
| Locales variables + `SALE_VOIDED` end-to-end | **PASS 34 comprobaciones** (30 `LOC-M1`–`LOC-M4` + 4 anulación offline, sincronización, conciliación e idempotencia), exit 0: `Evidencias/A086V_20261125_021058_d5f28ffc0ff7439f96b6c0cd53211768` · Lab `V_20261125_021058_579c6fedaf044923966626b19e6432f0`. |
| IVA mensual HTTP real (regresión 3 fixtures) | **PASS 18 comprobaciones**, exit 0: `Evidencias/A086M_65a8bdece92c4b1d97fd9edc26cafb0d` · Lab `M_1ad434e0be03498e9a8243a4c9e0e9cb`. |
| Recorrido real de caja UI + central | **PASS 54 fixture + 20 UI real + 17 central**, exit 0: Lab `Alfa086/Laboratorios/U_3935543860ae47ff9aaec6e001e11d75`. |
| Transporte/regresión sincronización 3 locales | **PASS 95 comprobaciones** (incluye 54 driver C# no sumadas aparte), exit 0: `Evidencias/Alfa086_Sync_20261125_021123_b98dda7830e04e5d92e2cbc71e767d43` · Lab `I_20261125_021123_a007a6d4a2304a4a947c63d027d16f75`. |
| JavaScript real del panel con DOM simulado | **PASS 15 comprobaciones**, exit 0. No certifica navegador físico. |
| Conservación `Alfa085` | Verificada contra manifiesto SHA-256 inicial (454 archivos visibles) en `Evidencias/A086_20261125_015905_8d3f33e27f0b41f3a83050b27b2c9752`. |
| Uso humano, Brave físico, macOS, Lenovo, validación SII real, HTTPS/red real, packs compuestos | **NO VERIFICADO / PENDIENTE.** |

## Límites y pendientes que permanecen abiertos

- **Validación humana con Don Marco (P1):** usabilidad, comprensión de IVA/compras/anulaciones, política de locales inactivos, nombres definitivos de los 2 locales, régimen tributario, clasificación real de productos y reglas de packs compuestos (no se inventan recetas de packs sin su confirmación).
- **Sincronización en red real (P3):** HTTPS/TLS, alojamiento central, custodia persistente de credenciales (causa DPAPI `Win32=2`), enrolamiento remoto entre equipos físicos y prueba real desde Mac.
- **Uso productivo:** sigue **NO autorizado** (laboratorio con datos ficticios).
