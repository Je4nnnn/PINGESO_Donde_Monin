# DONDE MONIN — ALFA 0.8.6 de laboratorio

Versión independiente sobre las fuentes de `Alfa085`, conservando `Alfa085` y todas las versiones anteriores intactas. Incorpora:
- **Anulaciones de ventas auditadas (`sale_voids`)** bajo permiso `ADMIN` sin borrar ventas históricas, con compensación atómica de inventario (`VOID_RETURN`) y caja en turno abierto (`OUT`, sin mutar cortes cerrados), exclusión transparente en Reportes/IVA/CSV y sincronización append-only (`SALE_VOIDED`).
- **Mermas diferenciadas en inventario (`WASTE`)** en dominio, botón `Merma` de `InventoryForm`, kardex y contrato de sincronización.
- **Portabilidad de reloj Chile** en la central Python (`zoneinfo.ZoneInfo('America/Santiago')` con fallback Win32).
- Conserva todas las capacidades de `Alfa084` (cardinalidad variable de locales) y `Alfa085` (compras locales persistentes e importación controlada CSV/XLSX en `IVA (F9)`).

Datos exclusivamente ficticios. No apta para producción ni para determinar el F29. No abrir perfiles/bases de versiones anteriores (`sync_schema` v4 / `central.sqlite` schema 4).

Desde la raíz del proyecto:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa086\Scripts\Ejecutar.ps1 -Perfil DemoMarco
```

Pruebas reproducibles (ejecutar secuencialmente; crean carpetas nuevas sin reutilizar laboratorios históricos):

```powershell
node .\Alfa086\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa086\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa086\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa086\Scripts\ProbarSincronizacion.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa086\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa086\Scripts\ProbarAperturaUI.ps1
```

Ver [entrega y pruebas](../Documentacion/ALFA086_ENTREGA_Y_PRUEBAS.md) y [continuidad](../Documentacion/CONTINUIDAD_ALFA086.md).
