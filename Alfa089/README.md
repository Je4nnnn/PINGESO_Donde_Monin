# DONDE MONIN — ALFA 0.8.9 de laboratorio

Incremento construido sobre `Alfa088` conservando intactas todas las versiones anteriores (`Prototipo`, `Alfa01`–`Alfa088`). Solo laboratorio con datos ficticios; **no apto para uso comercial ni emisión tributaria SII**.

## Novedades de ALFA 0.8.9

1. **Propagación de desglose Débito/Crédito de punta a punta (POS → Outbox → Central → Panel Web)**:
   - `Outbox.cs` y `OperationEvents.cs` incluyen `debit` y `credit` opcionales en `SALE_CONFIRMED` (y `CASH_CLOSE`) cuando el pago posee desglose explícito, omitiéndolos en ventas legado de 5 argumentos para preservar 100% compatibilidad hacia atrás.
   - `contracts.py` valida estrictamente `debit + credit == card` en `SALE_CONFIRMED` (`PAYMENT_CARD_SPLIT`) y `debit + credit <= card` en `CASH_CLOSE` (`CLOSE_CARD_SPLIT`).
   - `projection.py` y `monthly_vat.py` exponen `card_breakdown: {debit, credit, unsplit}` como bloque hermano de `payments` (manteniendo el invariante `sum(payments) == total` y sin clasificar nunca ventas legado como débito o crédito).
   - `panel.html` muestra la subtabla *Desglose tarjeta* (`Tarjeta débito`, `Tarjeta crédito`, `Tarjeta sin desglose (legado)`).
2. **Sincronización atómica de Compras Locales de Laboratorio hacia la Central (`PURCHASE_RECORDED`, `PURCHASE_REVIEWED`, `PURCHASE_VOIDED`)**:
   - `PurchaseService.cs` emite atómicamente en `sync_outbox` cada alta (manual o importada), revisión documental y anulación dentro de la misma transacción SQLite; `Outbox.Validate` verifica la cobertura completa.
   - `contracts.py` valida esquemas, montos (`net + vat == total`), estados, evidencia obligatoria en `VALIDADO_CON_RESPALDO` y claims idempotentes por compra/revisión/anulación.
   - `projection.py` y `monthly_vat.py` proyectan `purchases_lab` (conteos, crédito referencial con signo para `NOTA_CREDITO`, IVA pendiente de revisión), **manteniendo estrictamente `purchase_credit: null` y `approximate_due: null` (`NO DETERMINADO`)** en la central y el panel web.
   - `panel.html` agrega un bloque colapsable *Compras de laboratorio sincronizadas (no es crédito SII)* separado explícitamente del crédito SII `NO DETERMINADO`.

## Comandos desde la raíz del proyecto

```powershell
node .\Alfa089\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\ProbarComprasTarjetaSync.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\ProbarTransversal.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\ProbarHardeningCentral.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\ProbarAperturaUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa089\Scripts\ProbarSincronizacion.ps1
```

## Límites no declarados como aprobados

- **NO** apto para cobrar ni emitir documentos tributarios (`Crédito compras SII: NO DETERMINADO`, `IVA aproximado a pagar: NO DETERMINADO`).
- No probado físicamente en Lenovo objetivo, macOS ni Brave real; solo loopback local (`127.0.0.1`).
- Validación de reglas reales (régimen tributario, compras compartidas, locales inactivos, packs/combos) pendiente con Don Marco.
