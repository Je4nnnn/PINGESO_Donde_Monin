# DONDE MONIN — ALFA 0.8.7 de laboratorio

Versión independiente sobre las fuentes de `Alfa086`, conservando intactas todas las versiones anteriores (`Prototipo` a `Alfa086`). Incorpora:
- **Visibilidad de estado de sincronización e historial de auditoría (`admin_audit`) en `Configuración`:** nueva 5.ª subpestaña *Sincronización y auditoría* en `ConfigurationForm` (solo lectura local SQLite, cero conexiones de red desde el POS, RBAC `ADMIN` para auditoría).
- **Hardening y respaldo verificado de la central (`lab.py`):** rate limiting de autenticación (`HTTP 429 Too Many Requests` + `Retry-After` + registro en `errors`), respaldo consistente vía SQLite Backup API con manifiesto SHA-256 (`backup-central`, `verify-backup`, `restore-central` no destructivo) y soporte opcional de TLS loopback (`--tls-cert` / `--tls-key` + `HSTS`).
- **Panel web (`panel.html`):** visualización explícita de ventas anuladas (`voided_sales` / `voided_gross`), manejo de `429` y sección colapsable `Gestión de locales registrados (ADMIN)` con confirmación explícita para alternar `ACTIVO` / `INACTIVO` sin borrar historia ni revocar credenciales.

Datos exclusivamente ficticios. No apta para producción ni para determinar el F29.

Pruebas reproducibles (ejecutar secuencialmente):

```powershell
node .\Alfa087\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa087\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa087\Scripts\ProbarHardeningCentral.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa087\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa087\Scripts\ProbarSincronizacion.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa087\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa087\Scripts\ProbarAperturaUI.ps1
```

Ver [entrega y pruebas](../Documentacion/ALFA087_ENTREGA_Y_PRUEBAS.md) y [continuidad](../Documentacion/CONTINUIDAD_ALFA087.md).
