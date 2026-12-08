# DONDE MONIN — ALFA 0.9.1: Entrega, alcance y evidencia de pruebas

- **Versión**: `0.9.1-laboratorio`
- **Base de partida**: `Alfa090` (conservada intacta)
- **Uso**: Laboratorio con datos ficticios (`NO_APTO_LABORATORIO`). El código del Worker está verificado localmente sobre D1/SQLite; el despliegue remoto en cuenta Cloudflare queda pendiente de autorización y ejecución manual del usuario.

## 1. Cambios implementados

### 1.1 Backend gratuito Cloudflare Workers + D1 (`Alfa091\CloudflareWorker\`)
- `schema.sql` y `wrangler.toml`: esquema D1 SQLite y plantilla de despliegue sin secretos embebidos.
- `src/contracts.js`: validación estricta de contratos de los 9 eventos (ventas v1/v2 con débito/crédito, anulaciones, catálogo, inventario con mermas y devoluciones, caja, compras locales), verificación SHA-256 con Web Crypto API y claves `claimKey` idempotentes.
- `src/projection.js`: proyección completa por origen, resumen mensual en zona horaria `America/Santiago`, desglose `card_breakdown`, `purchases_lab` con signo en notas de crédito y CSV autenticado, manteniendo `purchase_credit: null` y `approximate_due: null` (`NO DETERMINADO`).
- `src/worker.js` y `src/panel_html.js`: Worker completo que entrega el mismo `panel.html` con CSP por hash SHA-256, HSTS y sal persistente; bootstrap único (`BOOTSTRAP_SECRET`), rate limiting persistente `HTTP 429` + `Retry-After`, alta/inactivación de locales, rotación/revocación de credenciales e ingesta atómica `env.DB.batch(...)`.
- `GUIA_DESPLIEGUE_CLOUDFLARE_GRATIS.md`: procedimiento manual paso a paso para publicar en Cloudflare Free Tier (`$0/mes`).

### 1.2 Agente HTTPS con cifrado Windows DPAPI para food trucks
- `Alfa091\Integracion\sync_cloud.py` y `Alfa091\Scripts\SincronizarNube.ps1`:
  - Exige `https://` para todo host remoto (bloquea `http://` fuera de `127.0.0.1`/`localhost`), verifica TLS >= 1.2 y deshabilita redirecciones.
  - Cifra el `device_token` en `<perfil>\cloud_sync.dpapi.json` con Windows DPAPI (`CryptProtectData`, por usuario; nunca texto plano en disco).
  - Soporta `bootstrap`, `enrolar`, `sincronizar` (envío inmediato al compartir hotspot) y `vigilar` (bucle offline-safe con backoff exponencial).

### 1.3 Pruebas automatizadas locales (sin red externa ni despliegues)
- `Alfa091\CloudflareWorker\local_d1_harness.mjs` y `test_cloudflare_worker.mjs` (13 aserciones): ejecutan `src/worker.js` sobre D1 real (`node:sqlite` en Node v24).
- `Alfa091\Integracion\test_cloud_sync_e2e.py` + `ProbarNubeGratis.ps1` (13 aserciones E2E): dos carros reales creados con `SyncLab.exe` → `sync_cloud.py` (DPAPI + política HTTPS) → `src/worker.js` + archivo SQLite D1, incluyendo ventas débito/crédito + legado, venta anulada, compras con nota de crédito, frontera medianoche/fin de mes Chile, reinicio Worker/D1 sin duplicados y revocación/rotación de credencial.

## 2. Build y paquete de entrega verificado

- **Build aprobado**: `Alfa091\Builds\20261207_202245_d97aab958e154dedbea521b31c8dc042` (31 objetivos x86, `/warnaserror+`, salida 0)
- **Entrega empaquetada**: `Alfa091\Entrega\0.9.1-laboratorio` (`manifest.json` + `fuentes_compiladas.json` + 6 ejecutables y `.exe.config`)

### Intento intermedio conservado como evidencia (no borrado)
- `Evidencias\A091N_20261207_202619_...`: primera corrida de `ProbarNubeGratis.ps1` detenida por `ExperimentalWarning` de `node:sqlite` en stderr bajo `$ErrorActionPreference='Stop'` en PowerShell 5.1 (corregido lanzando `node --no-warnings` con `ProcessStartInfo`).

## 3. Resultados finales verificados (todos exit code 0)

| Suite | Resultado | Evidencia / Laboratorio |
| --- | --- | --- |
| `node .\Alfa091\Integracion\test_panel.js` | **21/21 PASS** | Salida directa (exit 0) |
| `Alfa091\Scripts\ProbarNubeGratis.ps1` (Worker JS 13 + E2E DPAPI 13) | **26/26 PASS** | `Evidencias\A091N_20261207_202717_b26ee846831744c5a65b3819195bea61` / `N_20261207_202717_e28d0af15eca4181856ac05cdbcab1ce` |
| `Alfa091\Scripts\Probar.ps1` (25 suites C#/WinForms) | **1.000/1.000 PASS** | `Evidencias\A091P_20261207_202300_1b4e8f8ef50240c6bae8084824852d72` |
| `Alfa091\Scripts\ProbarComprasTarjetaSync.ps1` | **11/11 PASS** | `Evidencias\A091C_20261207_202749_0496c2836494425fb5e0bdca49a435fc` / `C_20261207_202749_810159624c984eab81036cadc3e707df` |
| `Alfa091\Scripts\ProbarTransversal.ps1` | **13/13 PASS** | `Evidencias\A091T_20261207_202824_7881c8efdb1f4ac381d7ba20adceb9bc` / `T_20261207_202824_50f35871a2244a34869fb7bb8e5523a6` |
| `Alfa091\Scripts\ProbarHardeningCentral.ps1` | **15/15 PASS** | `Evidencias\A091H_20261207_202852_62c664536cde43b2ae6762ff164cf9cf` / `H_20261207_202852_19f3c0a8345f47eaa4d42358503c8cfb` |
| `Alfa091\Scripts\ProbarLocalesVariables.ps1` | **34/34 PASS** | `Evidencias\A091V_20261207_202914_085fe7442bd840ada26546a6db302f40` / `V_20261207_202914_466e077b0ad942a081b2b9655ba40b1d` |
| `Alfa091\Scripts\ProbarIVAMensual.ps1` | **18/18 PASS** | `Evidencias\A091M_1cae6e56c927439c88b01531b3c583a0` / `M_1191adc4701c4060aba9443833a78c5f` |
| `Alfa091\Scripts\ProbarAperturaUI.ps1` | **54 + 20 + 17 PASS** | `Alfa091\Laboratorios\U_55686ca8d8054302a326e4c5a3ea7c6b` |
| `Alfa091\Scripts\ProbarSincronizacion.ps1` | **95/95 PASS** | `Evidencias\Alfa091_Sync_20261208_010132_134857cf046c4a9d8efdddb7e345fd0e` / `I_20261208_010132_f502080c80084b9386fe3ed9709c286b` |
| **Total verificado** | **1.324 PASS** | Todos con exit code 0 |

## 4. Pendientes fuera de laboratorio

- Publicación manual autorizada del Worker en una cuenta gratuita de Cloudflare (`npx wrangler login` / `d1 create` / `deploy` siguiendo `GUIA_DESPLIEGUE_CLOUDFLARE_GRATIS.md`) y prueba real desde hotspot celular + Mac/Brave real.
- Prueba física en papel térmico 80mm con la Xprinter XP-80U en el PC destino y validación P1 con Don Marco (catálogo vigente, packs, régimen tributario real).
