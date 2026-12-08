# DONDE MONIN — ALFA 0.9.0 de laboratorio

Incremento construido sobre `Alfa089` conservando intactas todas las versiones anteriores (`Prototipo`, `Alfa01`–`Alfa089`). Solo laboratorio con datos ficticios; **no apto para emisión tributaria SII ni uso comercial sin validación previa**.

## Novedades de ALFA 0.9.0

1. **Figuras vectoriales representativas a color (`IconArt.cs`, `ClassicTheme.cs`, `PaymentForm.cs`)**:
   - Figuras originales dibujadas con GDI+ (nítidas en Windows 10/11 sin depender de emojis monocromáticos ni copiar activos externos):
     - **Efectivo aplicado**: billete verde con `$`.
     - **Tarjeta débito**: tarjeta azul con chip y texto `DEBITO`.
     - **Tarjeta crédito**: tarjeta naranja/dorada con chip y texto `CREDITO`.
     - **Transferencia**: ícono banco/flechas `TRF`.
     - **Efectivo recibido**: billete + moneda de vuelto.
     - **Impresión**: impresora térmica con boleta.
   - Botones rápidos de 1 clic en `PaymentForm`: **Todo Efectivo**, **Todo Débito**, **Todo Crédito**, **Todo Transferencia**, más casilla **Imprimir comprobante térmico al confirmar**.
   - Íconos vectoriales a color actualizados en las 7 pestañas principales (`Ventas`, `Productos`, `Inventario`, `Corte`, `Reportes`, `IVA`, `Configuración`) y acciones clave (`Cobrar`, `Reimprimir ticket`, `Entrada`/`Salida` de caja, `Exportar CSV`/`HTML`, `Imprimir prueba`).
2. **Integración de impresora térmica Xprinter XP-80U (80mm ESC/POS) (`src/Printing/`)**:
   - Identificada en las fotos del equipo y acceso directo `XP80 Driver V7.77.lnk`: **Xprinter XP-80U** (80mm, 48 columnas Font A, 200mm/s, USB + Ethernet RJ45 + cajón RJ11 24V, comandos ESC/POS).
   - Tres modos de salida en `ThermalPrinter.cs`:
     - **`ESC_POS_RAW`** (recomendado para `XP-80U` vía `winspool.drv`, con corte automático parcial `GS V 66 0` y apertura opcional de cajón RJ11 `ESC p 0 25 250` solo al cobrar efectivo).
     - **`WINDOWS_GDI`** (compatible con *Microsoft Print to PDF* y cualquier impresora Windows).
     - **`FILE_PREVIEW`** (guarda `.txt` y `.escpos.bin` atómicos dentro de `Comprobantes\` del perfil para pruebas sin hardware).
   - **Aislamiento total de fallos**: la venta siempre se confirma en SQLite **antes** de imprimir; un error o desconexión de impresora nunca revierte ni bloquea la venta, y queda disponible el botón **Reimprimir ticket** en `Ventas (F1)`.
   - Nueva 6ª pestaña **Impresora térmica (XP-80U)** en `ConfigurationForm` (persistida en `printer_settings` con RBAC `ADMIN`, detección de impresoras Windows e **Imprimir ticket de prueba** con vista previa monoespaciada).

## Cómo conectar la Xprinter XP-80U en Windows

1. Conectar corriente (24V) y cable USB de la **Xprinter XP-80U** al PC y encenderla con rollo térmico de 80mm cargado.
2. Ejecutar manualmente el instalador `XP80 Driver V7.77.lnk` (`C:\XINYE POS Printer Driver\XP80 Driver V7.77\XP80 Driver V7.77.exe`) para registrar la impresora `XP-80` / `XP-80C` en Windows (el proyecto no instala drivers automáticamente).
3. Abrir `ALFA 0.9.0` → pestaña **Configuración** → **Impresora térmica (XP-80U)** → pulsar **Detectar impresoras** → seleccionar `XP-80` → modo `ESC_POS_RAW` → activar **Impresión de comprobantes** y **Corte automático** → **Guardar impresora** → **Imprimir ticket de prueba**.

## Comandos desde la raíz del proyecto

```powershell
node .\Alfa090\Integracion\test_panel.js
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\ProbarComprasTarjetaSync.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\ProbarTransversal.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\ProbarHardeningCentral.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\ProbarLocalesVariables.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\ProbarIVAMensual.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\ProbarAperturaUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa090\Scripts\ProbarSincronizacion.ps1
```
