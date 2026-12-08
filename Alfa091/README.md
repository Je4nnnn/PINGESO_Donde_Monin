# DONDE MONIN — ALFA 0.9.1 de laboratorio

Incremento construido sobre `Alfa090` conservando intactas todas las versiones anteriores (`Prototipo`, `Alfa01`–`Alfa090`). Solo laboratorio con datos ficticios; **no apto para uso comercial ni emisión tributaria SII**.

## Novedades de ALFA 0.9.1 — Sincronización gratuita en Internet (Cloudflare Workers + D1)

Diseñada específicamente para el escenario real de Don Marco:
- **PCs fijos en cada food truck** con señal ocasional por **hotspot del celular** (operación 100% offline).
- **Mac de Don Marco en casa** (no encendido 24/7) + consulta desde el **celular**.
- **\$0/mes inicial** en la capa gratuita siempre activa de Cloudflare Workers + D1 (SQLite serverless, respuesta en milisegundos sin «dormir», HTTPS automático).

### Componentes implementados
1. **Backend serverless Cloudflare Workers + D1 (`Alfa091\CloudflareWorker\`)**:
   - `schema.sql`: esquema D1 SQLite compatible con `central.sqlite` (incluyendo `locations`, `devices`, `credentials`, `events`, `entity_claims`, `errors`, `audit`, `auth_rate_limits`).
   - `src/contracts.js`: validación estricta de los 9 tipos de evento (`SALE_CONFIRMED` v1/v2 + `debit`/`credit`, `SALE_VOIDED`, `PRODUCT_SNAPSHOT`, `STOCK_MOVEMENT` incl. `WASTE`/`VOID_RETURN`, `CASH_OPEN`, `CASH_MOVEMENT`, `CASH_CLOSE`, `PURCHASE_RECORDED`, `PURCHASE_REVIEWED`, `PURCHASE_VOIDED`) con verificación SHA-256 e idempotencia.
   - `src/projection.js`: proyección por origen, resumen mensual en zona horaria Chile (`America/Santiago`), desglose `card_breakdown`, `purchases_lab` con signo y exportación CSV manteniendo siempre `purchase_credit: null` y `approximate_due: null` (`NO DETERMINADO`).
   - `src/worker.js`: entrypoint Cloudflare Worker que sirve `panel.html` con CSP por hash SHA-256 + HSTS + sal persistente, bootstrap único protegido por `BOOTSTRAP_SECRET`, rate limiting `429` en D1, enrolamiento dinámico de carros, rotación/revocación de tokens e ingesta atómica `db.batch(...)`.
   - `GUIA_DESPLIEGUE_CLOUDFLARE_GRATIS.md`: pasos manuales para desplegarlo en tu cuenta gratuita de Cloudflare cuando decidas publicarlo.
2. **Agente HTTPS seguro para los food trucks (`Alfa091\Integracion\sync_cloud.py` + `Alfa091\Scripts\SincronizarNube.ps1`)**:
   - **HTTPS estricto obligatorio** para cualquier destino no loopback (rechaza enviar tokens por `http://`).
   - **Cifrado Windows DPAPI (`CryptProtectData`)** para el token de dispositivo en `cloud_sync.dpapi.json` (cero tokens en texto plano en disco).
   - Modos `bootstrap`, `enrolar`, `sincronizar` (1 vez al compartir hotspot) y `vigilar` (bucle silencioso con backoff exponencial que nunca bloquea la caja).
3. **Pruebas 100% locales sin red externa (`Alfa091\Scripts\ProbarNubeGratis.ps1`)**:
   - Ejecuta el **Cloudflare Worker real (`src/worker.js`)** contra un adaptador D1 fiel sobre `node:sqlite` (`local_d1_harness.mjs`) y sincroniza dos carros reales creados con `SyncLab.exe` mediante `sync_cloud.py` (con cifrado DPAPI real).

## Comandos desde la raíz del proyecto

```powershell
node .\Alfa091\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarNubeGratis.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarComprasTarjetaSync.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarTransversal.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarHardeningCentral.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarAperturaUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa091\Scripts\ProbarSincronizacion.ps1
```
