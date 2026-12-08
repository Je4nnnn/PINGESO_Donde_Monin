# DONDE MONIN — ALFA 0.8.8 de laboratorio

Incremento construido sobre `Alfa087` conservando intactas todas las versiones anteriores (`Prototipo`, `Alfa01`–`Alfa087`). Solo laboratorio con datos ficticios; **no apto para uso comercial ni emisión tributaria SII**.

## Novedades de ALFA 0.8.8

1. **Desglose de pago Tarjeta Débito vs Tarjeta Crédito**:
   - `CashPlan` incorpora `Debit`, `Credit` y `HasCardBreakdown` preservando `Card = Debit + Credit` y el constructor legado de 5 argumentos para compatibilidad hacia atrás.
   - Nueva tabla inmutable `cash_card_breakdown` en SQLite con triggers que impiden `UPDATE`/`DELETE` y validación de integridad (`debit + credit = card`).
   - `PaymentForm` separa **Tarjeta débito (simulada)** (`PaymentCard`) y **Tarjeta crédito (simulada)** (`PaymentCredit`), y `CashForm` despliega el desglose en el resumen del turno.
2. **Resumen ejecutivo HTML autocontenido e imprimible**:
   - `ShareableReport.cs` genera HTML5 sin dependencias externas, con `@media print` (imprimible a PDF en navegador), escape completo anti-XSS (`&`, `<`, `>`, `"`, `'`), escritura atómica (`.incompleto` + `File.Move`), rechazo de sobrescritura y advertencia explícita `IVA A PAGAR: NO DETERMINADO`.
   - Incluye resumen del período, cortes de caja cerrados con desglose Efectivo/Débito/Crédito/Tarjeta/Transferencia, detalle histórico de productos, ventas anuladas y compras locales.
   - Botón **Exportar HTML** (`ReportExportHtml`) disponible en `ReportsForm`.
3. **Pruebas transversales de aceptación (Sección 10)**:
   - `TransversalTests.cs` (16 aserciones): desglose débito/crédito, inmutabilidad, UI real de `PaymentForm`/`CashForm`/`ReportsForm`, frontera medianoche y fin de mes Chile (`Pacific SA Standard Time` vs UTC `02:30Z`/`03:05Z`), escape XSS y no-sobrescritura HTML.
   - `test_transversal.py` + `ProbarTransversal.ps1` (13 aserciones): operación 100% offline con central apagada, respaldo y restauración local del POS (`SqliteBackup` + `Maintenance.exe restore`), sincronización de backlog offline, clasificación Chile vs UTC en `monthly_vat`, caída y restauración de central con nuevas ventas offline y reenvío 100% idempotente sin duplicados ni pérdidas.

## Comandos desde la raíz del proyecto

```powershell
node .\Alfa088\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa088\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa088\Scripts\ProbarTransversal.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa088\Scripts\ProbarHardeningCentral.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa088\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa088\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa088\Scripts\ProbarAperturaUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa088\Scripts\ProbarSincronizacion.ps1
```

## Límites no declarados como aprobados

- **NO** apto para cobrar ni emitir documentos tributarios (`IVA aproximado a pagar: NO DETERMINADO`).
- No probado físicamente en Lenovo objetivo, macOS ni Brave real; solo loopback local (`127.0.0.1`).
- Validación de reglas de negocio reales, packs/combos y régimen tributario queda pendiente de sesión con Don Marco.
