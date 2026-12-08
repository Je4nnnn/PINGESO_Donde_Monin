# Entrega ALFA 0.8.7 — laboratorio (visibilidad sync/auditoría POS, rate limit, respaldo central y panel admin), 25/11/2026

Continuación independiente en `Alfa087` sobre `Alfa086`, conservando intactas todas las versiones anteriores (`Prototipo` a `Alfa086`). Datos exclusivamente ficticios. No apta para producción ni para determinar el F29.

Ejecutables empaquetados en `Alfa087/Entrega/0.8.7-laboratorio` (`manifest.json` + `fuentes_compiladas.json`).

## Cambios principales implementados

1. **POS `Configuración` — 5.ª subpestaña «Sincronización y auditoría» (`AdminService.cs`, `ConfigurationForm.cs`):**
   - `AdminService.SyncStatus()` (solo lectura SQLite, cero llamadas de red): expone identidad local (`label`, `truck_id`, `device_id`), contadores del outbox (`TotalEvents`, `Acknowledged`, `Pending`, `FailedReview`, `AuthRequired`), `LastAckUtc` y `LastErrorCode`.
   - `AdminService.AuditHistory(limit)` (permiso `ADMIN` cuando hay usuarios configurados): consulta los registros inmutables de `admin_audit` ordenados del más reciente al más antiguo.
   - Integrado en `ConfigurationForm` (`SyncStatusBox`, `AuditHistoryGrid`, `RefreshSyncAudit`).
2. **Hardening y respaldo verificado de la central (`Alfa087/Integracion/lab.py`):**
   - **Rate limiting en autenticación:** tras superar el límite de fallos consecutivos (`401`) por `(IP, rol)` dentro de la ventana, responde `HTTP 429 Too Many Requests` con cabecera `Retry-After` y registra `AUTH_RATE_LIMITED` en `errors`. Bloquear `ADMIN` no detiene el transporte `DEVICE`.
   - **Respaldo y restauración verificada de `central.sqlite`:** comandos CLI y funciones `backup_central` (SQLite Backup API + manifiesto `ALFA087_CENTRAL_BACKUP_V1` con SHA-256 y conteos), `verify_central_backup` (detecta alteraciones) y `restore_central` (no destructiva en carpeta nueva).
   - **Soporte opcional TLS loopback:** `Server(..., tls_cert, tls_key)` con TLS ≥ 1.2 + `HSTS`, manteniendo estrictamente `127.0.0.1` en servidor y cliente.
3. **Panel web (`Alfa087/Integracion/panel.html`, `test_panel.js`):**
   - Muestra aviso explícito de ventas anuladas (`voided_sales` / `voided_gross`) cuando existan.
   - Maneja `HTTP 429` limpiando resultados previos y advirtiendo espera.
   - Agrega sección colapsable `Gestión de locales registrados (ADMIN)` para alternar `ACTIVO`/`INACTIVO` vía `POST /api/locations/status` con confirmación explícita.

## Resultados comprobados (25/11/2026)

| Grupo | Resultado y evidencia |
| --- | --- |
| Compilación x86 `/warnaserror+` (28 targets) | **PASS**, build `20261125_042708_b791c5710c3d4efb8ad3473e74c936c7`; entrega `Alfa087/Entrega/0.8.7-laboratorio`. |
| Suites C#/WinForms (22 suites) | **PASS 949 comprobaciones** (940 heredadas + 9 `AdminSyncAuditTests`), exit 0: `Evidencias/A087P_20261125_042719_e408bb43361f4adfb561fe28899fca1d`. |
| Hardening, rate-limit `429` y respaldo/restauración central | **PASS 15 comprobaciones**, exit 0: `Evidencias/A087H_20261125_042942_5b58d39f67e540328e9e5c36ff901fec` · Lab `H_20261125_042942_958295af52a6478d93719a2fd987b290`. |
| Locales variables + `SALE_VOIDED` end-to-end | **PASS 34 comprobaciones**, exit 0: `Evidencias/A087V_20261125_042945_4e8dd360eb4c4ed584f4aa1069ef64a9`. |
| IVA mensual HTTP real | **PASS 18 comprobaciones**, exit 0. |
| Recorrido real caja UI + central | **PASS 54 + 20 + 17**, exit 0. |
| Sincronización 3 locales | **PASS 95 comprobaciones**, exit 0: `Evidencias/Alfa087_Sync_20261125_043023_d617f8ac5803494bb96fb6d4cd456e23`. |
| JavaScript panel (DOM simulado) | **PASS 19 comprobaciones** (15 heredadas + 4 nuevas), exit 0. |
| Conservación `Alfa086` | Verificada contra manifiesto SHA-256 inicial (389 archivos visibles) en `Evidencias/A087_20261125_042003_3b64eb9234ac40d0b36599f5caae28bd`. |
| TLS con certificados reales, uso humano, Brave físico, macOS, Lenovo | **NO VERIFICADO / PENDIENTE.** |
