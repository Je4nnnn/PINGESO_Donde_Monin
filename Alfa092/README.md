# DONDE MONIN — ALFA 0.9.2 (Laboratorio + IVA Pro Pyme General + Cloudflare D1/Worker)

Versión construida sobre `Alfa091` (conservada intacta).

## Novedades principales en ALFA 0.9.2
1. **Módulo de IVA confirmado (Pro Pyme General, 04/12/2026)** en **POS C# WinForms + SQLite** y en **Cloudflare Worker / Panel Web**:
   - Precios con IVA 19% incluido (`neto = round(total * 100 / 119)`, `iva = total - neto`, enteros CLP exactos, sin `float`).
   - Cálculo inmutable por venta al confirmar (`sale_vat_snapshot` con triggers de inmutabilidad en SQLite).
   - Mes calendario en hora Chile (`America/Santiago` / `Pacific SA Standard Time`), nunca por fecha UTC ni fecha de sincronización.
   - Ventas anuladas (`SALE_VOIDED`) excluidas del débito IVA.
   - Solo `FACTURA_AFECTA` activa otorga crédito IVA; `BOLETA`, `FACTURA_EXENTA` y `OTRO` se registran en *Gastos sin factura (solo costo)*.
   - Arrastre automático de remanente a favor al mes siguiente cuando el IVA a pagar resulta negativo.
   - Vencimiento F29 al día 20 del mes siguiente y aviso obligatorio: *"Estimación de control interno (Pro Pyme General). El monto oficial es el que aparece en tu declaración F29 en el SII."*
   - Control de acceso (RBAC): `OPERATOR` (cajero) no puede abrir IVA (`F9`), registrar compras ni anular ventas.
2. **Registro manual de compras/gastos desde el panel web (`POST /api/purchases/register`)** para que Don Marco pueda ingresar facturas o boletas desde Mac o celular.
3. **Despliegue en vivo en Cloudflare Workers + D1** (`donde-monin-d1` + `donde-monin-panel.donde-monin-lab.workers.dev`).

## Comandos principales
```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa092\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa092\Scripts\ProbarNubeGratis.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa092\Scripts\Ejecutar.ps1
```
