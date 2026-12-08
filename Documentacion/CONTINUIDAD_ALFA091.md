# Continuidad técnica — ALFA 0.9.1 (DONDE MONIN)

## 1. Estado actual del proyecto

- **Última versión verificada y empaquetada**: `Alfa091` (`Alfa091\Entrega\0.9.1-laboratorio`).
- **Build aprobado**: `Alfa091\Builds\20261207_202245_d97aab958e154dedbea521b31c8dc042`.
- **Verificación ejecutada**: 1.324 aserciones en verde (JS panel 21/21, Cloudflare Worker D1 + E2E DPAPI 26/26, C#/WinForms 1.000/1.000 en 25 suites, Compras/Tarjeta sync 11/11, Transversal 13/13, Hardening 15/15, Locales variables 34/34, IVA mensual 18/18, Apertura UI 54+20+17, Sync completa 95/95).
- **Conservación**: `Prototipo` hasta `Alfa090` intactos (`Evidencias\A091_20261207_201543_2da5669ab4fa40199ae6a1f3b03fde11\alfa090_conservacion_final.json`).

## 2. Resumen acumulado de hitos recientes

- **`Alfa090`**: figuras vectoriales a color en pagos/UI (`IconArt.cs`, botones rápidos 1-clic) + integración completa de impresora térmica **Xprinter XP-80U (80mm ESC/POS)** (`ESC_POS_RAW` / `WINDOWS_GDI` / `FILE_PREVIEW`, corte automático parcial `GS V 66 0`, pulso opcional RJ11, 6ª pestaña en `Configuración`, auto-impresión aislada y botón *Reimprimir ticket*).
- **`Alfa091`**: backend gratuito completo **Cloudflare Workers + D1** (`Alfa091\CloudflareWorker\`) + agente HTTPS con cifrado **Windows DPAPI** (`sync_cloud.py` + `SincronizarNube.ps1`), probado de punta a punta localmente sin despliegues no autorizados.

## 3. Próximos pasos manuales / en terreno

1. **Despliegue gratuito en Cloudflare** (cuando decidas activarlo con tu cuenta): seguir `Alfa091\CloudflareWorker\GUIA_DESPLIEGUE_CLOUDFLARE_GRATIS.md` (`wrangler login`, `d1 create`, `d1 execute --file=schema.sql`, `secret put BOOTSTRAP_SECRET`, `wrangler deploy`) y probar desde hotspot celular → Mac/celular real.
2. **Prueba física en el PC destino**: instalar `XP80 Driver V7.77` en USB con rollo térmico 80mm cargado y probar venta + impresión + corte automático + sincronización HTTPS.
3. **Incorporar decisiones reales de Don Marco (P1)**: catálogo vigente, packs/combos, régimen tributario y compras reales.
