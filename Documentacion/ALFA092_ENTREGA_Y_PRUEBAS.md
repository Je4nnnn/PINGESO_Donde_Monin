# ALFA 0.9.2 — Entrega, Pruebas y Despliegue Cloudflare

## 1. Despliegue Cloudflare (Modo Laboratorio)
- **Cuenta:** `unabombermcgill@gmail.com` (`8e7d1ed07f820ddbcbf931ed5cfaba23`)
- **Base de datos D1:** `donde-monin-d1` (`39302ce9-440b-456d-9275-e83f738a8096`)
- **Subdominio:** `donde-monin-lab.workers.dev`
- **Worker:** `donde-monin-panel` (`https://donde-monin-panel.donde-monin-lab.workers.dev`)

## 2. Reglas de IVA confirmadas implementadas (04/12/2026)
- **POS C#:** `Alfa092/src/Reports/VatControl.cs`, `Alfa092/src/Persistence/SaleStore.cs`, `Alfa092/src/UI/SimpleVatView.cs`, `Alfa092/src/UI/ReportsForm.cs`, `Alfa092/src/UI/Program.cs`.
- **Cloudflare Worker / Web:** `Alfa092/CloudflareWorker/schema.sql`, `src/contracts.js`, `src/projection.js`, `src/worker.js`, `Alfa092/Integracion/panel.html`, `Alfa092/Integracion/monthly_vat.py`.
- **Casos de prueba Sección 8 (1 al 8):** Verificados en `VatControlTests.cs` (C#/SQLite) y `test_cloudflare_worker.mjs` (Worker + D1).

## 3. Pendientes de confirmación (Sección 6 — NO implementados)
- Parser RCV del SII, OCR de boletas/facturas, factura de compra a productor informal, PPM, postergación de IVA y descuento automático de `NOTA_CREDITO`.
