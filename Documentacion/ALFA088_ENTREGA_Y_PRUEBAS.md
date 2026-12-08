# DONDE MONIN — ALFA 0.8.8: Entrega, alcance y evidencia de pruebas

- **Versión**: `0.8.8-laboratorio`
- **Base de partida**: `Alfa087` (conservada intacta)
- **Uso**: Laboratorio con datos ficticios (`NO_APTO_LABORATORIO`). Sin datos reales ni validación SII/F29.

## 1. Cambios implementados

### 1.1 Desglose de pagos Débito vs Crédito
- `Alfa088\src\Cash\CashModel.cs`: `CashPlan` suma `Debit`, `Credit` y `HasCardBreakdown` con `Card = Debit + Credit` y compatibilidad con constructor de 5 argumentos; `CashSummary` expone `Debit` y `Credit`.
- `Alfa088\src\Cash\CashSchema.cs`: tabla inmutable `cash_card_breakdown(sale_id, debit, credit)` con triggers `BEFORE UPDATE`/`BEFORE DELETE` y verificación `debit + credit = card`.
- `Alfa088\src\Cash\CashService.cs`: suma `Debit` y `Credit` por turno en `CashSummary`.
- `Alfa088\src\UI\PaymentForm.cs` y `CashForm.cs`: captura separada (`PaymentCard` débito + `PaymentCredit` crédito) y despliegue de desglose en resumen de turno.

### 1.2 Reporte ejecutivo HTML autocontenido e imprimible
- `Alfa088\src\Reports\ShareableReport.cs`: exportador HTML5 sin dependencias externas con `@media print`, escape anti-XSS en todos los textos, escritura atómica (`.incompleto` + `File.Move`), bloqueo de sobrescritura e inclusión de KPIs, cortes de caja (con Débito/Crédito), productos históricos, ventas anuladas, compras locales y advertencia `IVA A PAGAR: NO DETERMINADO`.
- `Alfa088\src\UI\ReportsForm.cs`: botón `Exportar HTML` (`ReportExportHtml`) en segundo plano.

### 1.3 Pruebas transversales de aceptación (Sección 10)
- `Alfa088\tests\TransversalTests.cs` (16 aserciones): desglose débito/crédito, triggers de inmutabilidad, UI real (`PaymentForm`, `CashForm`, `ReportsForm`), frontera medianoche y fin de mes en zona Chile (`2026-11-01T02:30:00Z` -> octubre vs `03:05:00Z` -> noviembre), escape XSS y rechazo de sobrescritura HTML.
- `Alfa088\Integracion\test_transversal.py` + `Alfa088\Scripts\ProbarTransversal.ps1` (13 aserciones): operación 100% offline con central apagada, respaldo/restauración local POS (`SqliteBackup` + `Maintenance.exe restore`), sincronización de backlog offline, clasificación de frontera Chile vs UTC en la central (`2025-11-01T02:30:00Z` -> octubre 2025, `03:05:00Z` -> noviembre 2025), respaldo central + apagado + nuevas ventas offline + restauración en carpeta nueva + re-sincronización y reenvío 100% idempotente sin duplicados ni pérdidas.
- `Alfa088\tools\SyncLab.cs`: soporte `--backup` y timestamp UTC opcional en `--add-sale` para pruebas deterministas.

## 2. Build y paquete de entrega verificado

- **Build aprobado**: `Alfa088\Builds\20261125_044307_d7912c403ce547cdb395eb15022ad347` (29 objetivos x86, `/warnaserror+`, salida 0)
- **Entrega empaquetada**: `Alfa088\Entrega\0.8.8-laboratorio` (`manifest.json` + `fuentes_compiladas.json` + 6 ejecutables y `.exe.config`)

### Intentos intermedios fallidos conservados como evidencia (no borrados)
- Compilación inicial fallida `Alfa088\Builds\20261125_044215_7287a6ba33be47a3a37f55097f09aa75`: sobrecarga de `SaleStore.Commit` en `TransversalTests.cs` (corregido pasando `plan` en `SaleRequest`).
- Ejecuciones previas de `test_transversal.py` conservadas en `Evidencias\A088T_20261125_044550_bb8b138f69764b5199a964b3609b4dc0`, `A088T_20261125_044622_02c4e51f4e4a49c6a0fc41ae78945944`, `A088T_20261125_044647_d3b8352460f54e3e9ff1bd3b43776450`, `A088T_20261125_044721_2106a6dceae64b3a8b5734b9a6adf9fc` y `A088T_20261125_044801_6f2c9e2388dd4cb990eb0fae800dea33` (ajustes de contrato del propio script de prueba: parámetros `from`/`to`, clave `keys['CarroNorte']`, ruta `/api/event` y campo `approximate_due`).

## 3. Resultados finales verificados (todos exit code 0)

| Suite | Resultado | Evidencia / Laboratorio |
| --- | --- | --- |
| `node .\Alfa088\Integracion\test_panel.js` | **19/19 PASS** | Salida directa (exit 0) |
| `Alfa088\Scripts\Probar.ps1` (23 suites C#/WinForms) | **965/965 PASS** | `Evidencias\A088P_20261125_044319_7c42c351ddaf42448094be22be69645a` |
| `Alfa088\Scripts\ProbarTransversal.ps1` | **13/13 PASS** | `Evidencias\A088T_20261125_044843_2a6cbc0b1b654d999ddd3dade9123d84` / `T_20261125_044843_50cc9a508f754ea4af30ffb976a5cb8b` |
| `Alfa088\Scripts\ProbarHardeningCentral.ps1` | **15/15 PASS** | `Evidencias\A088H_20261125_044855_9cbf8f08f85140659ab38114fc42c7fe` / `H_20261125_044855_4062e578c5a14ba391448e6d28a2e76b` |
| `Alfa088\Scripts\ProbarLocalesVariables.ps1` | **34/34 PASS** | `Evidencias\A088V_20261125_044905_1812de75e1bc4f12ac9c9b36b45a54b7` / `V_20261125_044905_c8d54b3626664d88b4ee898e26469174` |
| `Alfa088\Scripts\ProbarIVAMensual.ps1` | **18/18 PASS** | `Evidencias\A088M_c80fbf073d9847be8cf1b37b11c8fd11` / `M_1158d9f2585b42638ea990515ad580c2` |
| `Alfa088\Scripts\ProbarAperturaUI.ps1` | **54 + 20 + 17 PASS** | `Alfa088\Laboratorios\U_394e0a22b49445fab60a266e900bd54f` |
| `Alfa088\Scripts\ProbarSincronizacion.ps1` | **95/95 PASS** | `Evidencias\Alfa088_Sync_20261125_044954_5331678ea8df431fbeda4a7b653e38b3` / `I_20261125_044954_18dac95372d14db5855eeb02480ba6ad` |
| **Total verificado** | **1.250 PASS** | Todos con exit code 0 |

## 4. Pendientes no verificados / fuera de alcance actual

- Validación con Don Marco (P1): régimen tributario real, tratamiento de compras compartidas, política de locales inactivos por defecto y necesidad de packs/combos.
- Pruebas físicas en PC Lenovo objetivo, macOS real y navegador Brave real.
- Despliegue real con HTTPS y certificados administrados fuera de loopback (`127.0.0.1`).
- Sincronización de compras locales hacia la central (actualmente las compras son locales por POS; la central mantiene `purchase_credit: null` y `approximate_due: null`).
