# DONDE MONIN — ALFA 0.9.0: Entrega, alcance y evidencia de pruebas

- **Versión**: `0.9.0-laboratorio`
- **Base de partida**: `Alfa089` (conservada intacta)
- **Uso**: Laboratorio con datos ficticios (`NO_APTO_LABORATORIO`). El comprobante impreso incluye explícitamente `COMPROBANTE INTERNO · NO VALIDO COMO BOLETA SII`.

## 1. Cambios implementados

### 1.1 Figuras vectoriales representativas en pagos y navegación POS
- `Alfa090\src\UI\IconArt.cs`: figuras GDI+ originales (56×32 para medios de pago: `CASH` billete verde `$`, `DEBIT` tarjeta azul `DEBITO`, `CREDIT` tarjeta naranja `CREDITO`, `TRANSFER` banco/flechas `TRF`, `CHANGE` billete + moneda vuelto, `PRINTER` impresora térmica; más íconos vectoriales a color 18×18 para todas las acciones y pestañas del POS).
- `Alfa090\src\UI\ClassicTheme.cs`: integra `IconArt.ActionIcon` en todos los botones y barra de navegación principal.
- `Alfa090\src\UI\PaymentForm.cs`: incorpora las 6 figuras junto a cada campo, 4 botones rápidos 1-clic (`Todo Efectivo`, `Todo Débito`, `Todo Crédito`, `Todo Transferencia`) y casilla `PaymentPrintReceipt` (*Imprimir comprobante térmico al confirmar*).

### 1.2 Integración de impresora térmica Xprinter XP-80U (80mm ESC/POS)
- Hardware identificado desde fotografías y acceso directo `XP80 Driver V7.77.lnk`: **Xprinter XP-80U** (80mm, 48 columnas Font A, 200mm/s, USB + Ethernet + RJ11 24V, ESC/POS).
- `Alfa090\src\Printing\PrinterModel.cs` y `PrinterSchema.cs`: tabla `printer_settings` y `printer_migrations` (desactivada por defecto en perfiles nuevos para no interferir con pruebas sin hardware).
- `Alfa090\src\Printing\ReceiptFormatter.cs`: formato 48 columnas (80mm) y 32 columnas (58mm) + stream nativo ESC/POS (`ESC @`, encabezado centrado doble alto/ancho, tabla de líneas CLP, total CLP, desglose Efectivo/Débito/Crédito/Transferencia/Vuelto, leyenda `NO VALIDO COMO BOLETA SII`, corte parcial `GS V 66 0` y pulso opcional de cajón RJ11 `ESC p 0 25 250` solo en cobros con efectivo y nunca en reimpresiones).
- `Alfa090\src\Printing\ThermalPrinter.cs`: modos `ESC_POS_RAW` (P/Invoke `winspool.drv` para `XP-80` / `XP-80C`), `WINDOWS_GDI` (`PrintDocument` compatible con *Microsoft Print to PDF*) y `FILE_PREVIEW` (archivos atómicos `.txt` y `.escpos.bin`). RBAC `ADMIN` + auditoría `PRINTER_CONFIG`.
- `Alfa090\src\UI\ConfigurationForm.cs` y `Program.cs`: 6ª pestaña **Impresora térmica (XP-80U)** con detección de impresoras Windows, guardado y **Imprimir ticket de prueba** + vista previa; auto-impresión post-`COMMIT` aislada de errores y botón **Reimprimir ticket** en `Ventas (F1)`.

### 1.3 Pruebas agregadas
- `Alfa090\tests\PrinterUiTests.cs` (24 aserciones): formato 48/32 cols, comandos ESC/POS (`ESC @`, `GS V 66 0`, pulso RJ11 condicional), RBAC `ADMIN`/`OPERATOR`, persistencia SQLite, `FILE_PREVIEW`, fallo aislado de impresora inexistente, `IconArt`, `PaymentForm` (figuras + botones 1-clic) y `ConfigurationForm` (6ª pestaña + ticket de prueba).

## 2. Build y paquete de entrega verificado

- **Build aprobado**: `Alfa090\Builds\20261204_003002_89cf48f2f87c4a029f8bd33813529e07` (31 objetivos x86, `/warnaserror+`, salida 0)
- **Entrega empaquetada**: `Alfa090\Entrega\0.9.0-laboratorio` (`manifest.json` + `fuentes_compiladas.json` + 6 ejecutables y `.exe.config`)

### Intento intermedio conservado como evidencia (no borrado)
- `Alfa090\Builds\20261204_002910_5bce87b7c185499994ba7959f140b005`: propiedad `Product.Description` → `Product.Name` en `PrinterModel.cs`.

## 3. Resultados finales verificados (todos exit code 0)

| Suite | Resultado | Evidencia / Laboratorio |
| --- | --- | --- |
| `node .\Alfa090\Integracion\test_panel.js` | **21/21 PASS** | Salida directa (exit 0) |
| `Alfa090\Scripts\Probar.ps1` (25 suites C#/WinForms) | **1.000/1.000 PASS** | `Evidencias\A090P_20261204_003018_f87e609da87d4273875936cc50c06aba` |
| `Alfa090\Scripts\ProbarComprasTarjetaSync.ps1` | **11/11 PASS** | `Evidencias\A090C_20261204_003320_da4110bcd2774eb5b7f43ff66c0320ef` / `C_20261204_003320_65b0a857cbc1450ea5e6ae7824a413c8` |
| `Alfa090\Scripts\ProbarTransversal.ps1` | **13/13 PASS** | `Evidencias\A090T_20261204_003342_045b70656233455980427b8e631dea87` / `T_20261204_003342_2f465a3aedb542879b14d20c82964e90` |
| `Alfa090\Scripts\ProbarHardeningCentral.ps1` | **15/15 PASS** | `Evidencias\A090H_20261204_003402_15ad5967a47a4d0186db44673a8a6a70` / `H_20261204_003402_9af800cb6bf74e3dbc4425a7111c5fe3` |
| `Alfa090\Scripts\ProbarLocalesVariables.ps1` | **34/34 PASS** | `Evidencias\A090V_20261204_003425_68beba2e60954fbda5c2ecc48509ae13` / `V_20261204_003425_597e2d680ea44b77b4fe53a0e17634a3` |
| `Alfa090\Scripts\ProbarIVAMensual.ps1` | **18/18 PASS** | `Evidencias\A090M_377336b183d44996b6257ef0fd91fff8` / `M_3f4c0c74d2244e7e8a7e94582de5d457` |
| `Alfa090\Scripts\ProbarAperturaUI.ps1` | **54 + 20 + 17 PASS** | `Alfa090\Laboratorios\U_cd805257bba743c28b4b14c99d687803` |
| `Alfa090\Scripts\ProbarSincronizacion.ps1` | **95/95 PASS** | `Evidencias\Alfa090_Sync_20261204_003558_02800a278d414c769b7fd9101f874334` / `I_20261204_003558_f7192a442547435db12101c1d16bd574` |
| **Total verificado** | **1.298 PASS** | Todos con exit code 0 |

## 4. Pendientes físicos fuera de laboratorio

- Prueba física de impresión en papel térmico 80mm con la **Xprinter XP-80U** conectada por USB tras instalar manualmente `XP80 Driver V7.77` en Windows (en este PC todavía no figura `XP-80` entre las impresoras instaladas).
- Validación de reglas de negocio reales, catálogo vigente, packs/combos, prueba en PC Lenovo objetivo y despliegue remoto autorizado.
