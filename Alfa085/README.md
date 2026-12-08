# DONDE MONIN — ALFA 0.8.5 de laboratorio

Versión independiente sobre las fuentes de `Alfa084`, conservando `Alfa084` y todas las versiones anteriores intactas. Incorpora **registro persistente local de compras, revisión documental auditable, importación controlada CSV/XLSX e integración administrativa en `IVA (F9)`** (sin crear pestaña principal «Compras»), manteniendo la cardinalidad variable de locales de `Alfa084`. Datos exclusivamente ficticios. No apta para producción ni para determinar el F29. No abrir perfiles de versiones anteriores.

Desde la raíz del proyecto:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa085\Scripts\Ejecutar.ps1 -Perfil DemoMarco
```

- `F9` abre **IVA** (con subpestañas *Resumen sencillo*, *Ver detalle del cálculo*, *Antecedentes y clasificación futura* y *Compras y respaldo (admin)*).
- `F7` abre **Reportes**.
- Ejecutables en `Alfa085\Entrega\0.8.5-laboratorio`. Requiere Windows con `.NET Framework 4.8.1` existente y `winsqlite3.dll`, sin instalar dependencias. La central usa Python estándar existente. No se certifica macOS, Brave ni Lenovo sin pruebas reales.

Pruebas reproducibles (ejecutar secuencialmente; crean carpetas nuevas sin reutilizar laboratorios históricos):

```powershell
node .\Alfa085\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa085\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa085\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa085\Scripts\ProbarSincronizacion.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa085\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa085\Scripts\ProbarAperturaUI.ps1
```

Las compras se guardan localmente en `alfa01.sqlite` (tablas inmutables `purchases` y `purchase_history` con auditoría `ADMIN`) y **no se sincronizan todavía** con la central hasta validar semántica, permisos y reglas tributarias con Don Marco. Toda compra nueva o importada ingresa en estado `REGISTRADO` (crédito `0`); el paso a `VALIDADO_CON_RESPALDO` exige permiso `ADMIN`, documento acreditable con IVA > 0, referencia de respaldo externo y motivo, y aun así el **impuesto definitivo del SII / F29 permanece siempre `NO DETERMINADO`**.

Ver [entrega y pruebas](../Documentacion/ALFA085_ENTREGA_Y_PRUEBAS.md) y [continuidad](../Documentacion/CONTINUIDAD_ALFA085.md).
