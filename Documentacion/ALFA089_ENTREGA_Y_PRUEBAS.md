# DONDE MONIN — ALFA 0.8.9: Entrega, alcance y evidencia de pruebas

- **Versión**: `0.8.9-laboratorio`
- **Base de partida**: `Alfa088` (conservada intacta)
- **Uso**: Laboratorio con datos ficticios (`NO_APTO_LABORATORIO`). Sin datos reales ni validación SII/F29.

## 1. Cambios implementados

### 1.1 Propagación de desglose Débito/Crédito POS → Central → Panel Web
- `Alfa089\src\Sync\OperationEvents.cs` y `Outbox.cs`: campos opcionales `debit`/`credit` (`EmitDefaultValue=false`) en `ExportPayment` (`SALE_CONFIRMED`) y `CloseSnapshot` (`CASH_CLOSE`); omitidos en ventas legado de 5 argumentos.
- `Alfa089\Integracion\contracts.py`: validación estricta `debit + credit == card` (`PAYMENT_CARD_SPLIT`) y `debit + credit <= card` en cierre (`CLOSE_CARD_SPLIT`).
- `Alfa089\Integracion\projection.py` y `monthly_vat.py`: nuevo objeto hermano `card_breakdown: {debit, credit, unsplit}` que preserva `sum(payments) == total` y `debit + credit + unsplit == payments.card` sin inventar clasificación en ventas legado.
- `Alfa089\Integracion\panel.html`: subtabla *Desglose tarjeta* (`Tarjeta débito`, `Tarjeta crédito`, `Tarjeta sin desglose (legado)`).

### 1.2 Sincronización atómica de Compras de Laboratorio POS → Central → Panel Web
- `Alfa089\src\Purchases\PurchaseService.cs`, `OperationEvents.cs`, `Outbox.cs`: emisión atómica de `PURCHASE_RECORDED`, `PURCHASE_REVIEWED` y `PURCHASE_VOIDED` en `sync_outbox` dentro de la misma transacción SQLite (cubre tanto registro manual como importación masiva CSV/XLSX), más validación en `Outbox.Validate`.
- `Alfa089\Integracion\contracts.py`: validación completa de campos, montos (`net + vat == total`), tipos de documento, estados, evidencia obligatoria para `VALIDADO_CON_RESPALDO` y claims únicos (`PURCHASE:<id>`, `PURCHASE_REV:<id>:<rev>`, `PURCHASE_VOID:<id>`).
- `Alfa089\Integracion\projection.py` y `monthly_vat.py`: proyección ordenada por secuencia de origen (`truck.purchases` y `vat_summary.purchases_lab` con signo en `NOTA_CREDITO`), manteniendo estrictamente `purchase_credit: None` y `approximate_due: None` (`NO DETERMINADO`).
- `Alfa089\Integracion\panel.html`: sección colapsable *Compras de laboratorio sincronizadas (no es crédito SII)* con advertencia explícita `Crédito compras SII: NO DETERMINADO · IVA a pagar: NO DETERMINADO`.

### 1.3 Pruebas dedicadas
- `Alfa089\tests\PurchaseSyncTests.cs` (11 aserciones): emisión atómica de eventos de compra y desglose débito/crédito, reversión ante fallo de outbox, integridad completa.
- `Alfa089\Integracion\test_purchases_card_sync.py` + `ProbarComprasTarjetaSync.ps1` (11 aserciones): 2 locales con ventas débito/crédito + legado + cierre + 5 compras (validada FA, validada NC con signo negativo, pendiente, anulada, rechazada), rechazo `PAYMENT_CARD_SPLIT` y `PURCHASE_TOTAL` (`HTTP 409`), filtro individual y persistencia tras reinicio central.
- `Alfa089\Integracion\test_panel.js` (+2 aserciones, total 21): render real de `card_breakdown` y `purchases_lab` manteniendo `Crédito compras SII: NO DETERMINADO`.

## 2. Build y paquete de entrega verificado

- **Build aprobado**: `Alfa089\Builds\20261125_054727_7650b3f4a43b4615b6d7b9daf299b9d0` (30 objetivos x86, `/warnaserror+`, salida 0)
- **Entrega empaquetada**: `Alfa089\Entrega\0.8.9-laboratorio` (`manifest.json` + `fuentes_compiladas.json` + 6 ejecutables y `.exe.config`)

### Intento intermedio conservado como evidencia (no borrado)
- `Evidencias\A089C_20261125_055014_55b70d5fd92d4896bef9787d500d8300`: primera corrida de `test_purchases_card_sync.py` donde el script esperaba `HTTP 400` en `/api/event` en vez de `HTTP 409 REVIEW_REQUIRED` (ajustado para verificar tanto el código de `contracts.validate_event` como `HTTP 409`).

## 3. Resultados finales verificados (todos exit code 0)

| Suite | Resultado | Evidencia / Laboratorio |
| --- | --- | --- |
| `node .\Alfa089\Integracion\test_panel.js` | **21/21 PASS** | Salida directa (exit 0) |
| `Alfa089\Scripts\Probar.ps1` (24 suites C#/WinForms) | **976/976 PASS** | `Evidencias\A089P_20261125_054738_35dba119b7dd4caebddf9e7b1f1a9054` |
| `Alfa089\Scripts\ProbarComprasTarjetaSync.ps1` | **11/11 PASS** | `Evidencias\A089C_20261125_055114_445bed7905044a2ea8c210ad3f19b519` / `C_20261125_055114_4fac1aaf0c224c6aacf85187c373c222` |
| `Alfa089\Scripts\ProbarTransversal.ps1` | **13/13 PASS** | `Evidencias\A089T_20261125_055127_2d0d7d28f4e5425e8c133871ca1d1869` / `T_20261125_055127_4c313118103b4c1099c7bbb11fef46af` |
| `Alfa089\Scripts\ProbarHardeningCentral.ps1` | **15/15 PASS** | `Evidencias\A089H_20261125_055141_dbb109569c6245288cb7dc9c2788d86b` / `H_20261125_055141_be8a564dc0274b5fa75f55bc80aa7a7f` |
| `Alfa089\Scripts\ProbarLocalesVariables.ps1` | **34/34 PASS** | `Evidencias\A089V_20261125_055158_c2b4c2f4c9f940e5ab00566ad337582b` / `V_20261125_055158_544da84d12ef4e25b8e2ffd8ea8a19f8` |
| `Alfa089\Scripts\ProbarIVAMensual.ps1` | **18/18 PASS** | `Evidencias\A089M_29b309b768154362833ea191e6b08cc5` / `M_9cf6f2eed1f24395b5f0bf643d1688fc` |
| `Alfa089\Scripts\ProbarAperturaUI.ps1` | **54 + 20 + 17 PASS** | `Alfa089\Laboratorios\U_a0c82bc9f3574412b46133fead7b1ae5` |
| `Alfa089\Scripts\ProbarSincronizacion.ps1` | **95/95 PASS** | `Evidencias\Alfa089_Sync_20261125_055258_19c9a8172d5340cf9008c30a7fa8226e` / `I_20261125_055258_a0419cfa99f7471ca9899f589543d7ee` |
| **Total verificado** | **1.274 PASS** | Todos con exit code 0 |

## 4. Pendientes no verificados / fuera de alcance actual

- Validación con Don Marco (P1): régimen tributario real, imputación de compras compartidas entre carros, política de locales inactivos por defecto y necesidad de packs/combos.
- Pruebas físicas en PC Lenovo objetivo, macOS real y navegador Brave real.
- Despliegue HTTPS real fuera de loopback (`127.0.0.1`).
