# Continuidad técnica — ALFA 0.9.0 (DONDE MONIN)

## 1. Estado actual del proyecto

- **Última versión verificada y empaquetada**: `Alfa090` (`Alfa090\Entrega\0.9.0-laboratorio`).
- **Build aprobado**: `Alfa090\Builds\20261204_003002_89cf48f2f87c4a029f8bd33813529e07`.
- **Verificación ejecutada**: 1.298 aserciones en verde (JS 21/21, C#/WinForms 1.000/1.000 en 25 suites incluyendo `PrinterUiTests` 24/24, Compras/Tarjeta sync 11/11, Transversal E2E 13/13, Hardening central 15/15, Locales variables 34/34, IVA mensual 18/18, Apertura UI 54+20+17, Sync completa 95/95).
- **Conservación**: `Prototipo` hasta `Alfa089` intactos (`Evidencias\A090_20261204_002141_e6eb20cf2ca440f6b261e3b5436130ed\alfa089_conservacion_final.json`).

## 2. Resumen de novedades `Alfa090`

- **Figuras vectoriales a color (`IconArt.cs`)**: billete verde (`$`), tarjeta azul `DEBITO`, tarjeta naranja `CREDITO`, transferencia `TRF`, vuelto y impresora térmica en `PaymentForm` + botones rápidos 1-clic + íconos vectoriales a color en todas las pestañas y acciones clave del POS.
- **Impresora térmica Xprinter XP-80U (80mm ESC/POS)**: soporte nativo `ESC_POS_RAW` (`winspool.drv`), `WINDOWS_GDI` (PDF/Windows) y `FILE_PREVIEW`, corte automático parcial `GS V 66 0`, pulso opcional RJ11, 6ª pestaña en `ConfigurationForm`, auto-impresión aislada post-`COMMIT` y botón **Reimprimir ticket** en `Ventas (F1)`.

## 3. Próximo paso físico inmediato

1. Conectar la **Xprinter XP-80U** por USB e instalar manualmente `XP80 Driver V7.77.lnk` en Windows.
2. Probar en `Alfa090` → **Configuración** → **Impresora térmica (XP-80U)** → **Detectar impresoras** → **Imprimir ticket de prueba** y luego confirmar una venta ficticia verificando corte automático y legibilidad del rollo de 80mm.
