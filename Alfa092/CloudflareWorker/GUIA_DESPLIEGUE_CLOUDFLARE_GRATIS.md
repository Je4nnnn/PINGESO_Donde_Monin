# Guía de despliegue gratuito en Internet — Cloudflare Workers + D1 (DONDE MONIN · ALFA 0.9.2)

Esta guía despliega el **buzón central + panel web HTTPS** en la **capa gratuita de Cloudflare** (`$0/mes`) pensado para el escenario real de Don Marco:
- Los computadores quedan fijos en los food trucks y suben sus ventas apenas reciben señal del celular (hotspot).
- El Mac (o celular) de Don Marco consulta el panel HTTPS desde la casa o donde esté, **sin dejar ningún computador encendido 24/7**.
- El Worker responde en milisegundos las 24 horas (no «duerme» ni borra la base de datos).

> **Importante:** Este despliegue **NO** se ejecuta automáticamente sin autorización. Realízalo manualmente con la cuenta de Cloudflare del equipo o de Don Marco cuando decidan habilitar la prueba en Internet. Mantener en modo **laboratorio con datos ficticios** hasta completar la validación P1.

---

## Paso 1 — Crear cuenta gratuita y base D1 (una sola vez, ~5 minutos)

1. Crea una cuenta gratuita en https://dash.cloudflare.com (Workers + D1 Free Tier: 100.000 peticiones/día, 5 GB de base SQLite, 5 millones de lecturas/día y 100.000 escrituras/día — sobra para 2–4 food trucks).
2. En una consola normal dentro de `Alfa092\CloudflareWorker`:
   ```powershell
   cd C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa092\CloudflareWorker
   npx wrangler login
   npx wrangler d1 create donde-monin-d1
   ```
3. Copia el `database_id` que imprime Cloudflare y reemplaza `"REEMPLAZAR_CON_ID_D1"` en `wrangler.toml`.
4. Aplica el esquema SQLite en D1:
   ```powershell
   npx wrangler d1 execute donde-monin-d1 --remote --file=schema.sql
   ```
5. Configura un secreto único de bootstrap (mínimo 20 caracteres, **no guardarlo en Git**):
   ```powershell
   npx wrangler secret put BOOTSTRAP_SECRET
   ```
6. Despliega el Worker:
   ```powershell
   npx wrangler deploy
   ```
   Cloudflare entregará tu URL HTTPS permanente (por ejemplo `https://donde-monin-panel.<tu-subdominio>.workers.dev`).

---

## Paso 2 — Crear la clave administrativa inicial (una sola vez)

Desde PowerShell (usando una clave administrativa fuerte de 20–128 caracteres que solo conozca Don Marco / administrador):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa092\Scripts\SincronizarNube.ps1 `
  -Accion bootstrap -Url "https://donde-monin-panel.<tu-subdominio>.workers.dev"
```

El script pedirá el `BOOTSTRAP_SECRET` y la clave administrativa sin mostrarlos en pantalla. A partir de ese instante puedes abrir `https://donde-monin-panel.<tu-subdominio>.workers.dev` en el **Mac** o en el **celular** e ingresar con esa clave.

---

## Paso 3 — Enrolar cada food truck y guardar su token cifrado con Windows DPAPI

En cada PC del food truck (asegurándote de que su perfil local tiene `sync_installation` habilitada):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa092\Scripts\SincronizarNube.ps1 `
  -Accion enrolar -Url "https://donde-monin-panel.<tu-subdominio>.workers.dev" `
  -Perfil ".\Alfa092\Perfiles\CarroNorte" -NombreVisible "Food Truck Norte"
```

Esto:
1. Lee `truck_id`, `device_id` y `label` desde la base SQLite local del carro.
2. Registra el carro en Cloudflare D1 usando la clave administrativa (pedida en memoria sin eco).
3. Recibe un `device_token` único para ese carro y lo guarda **cifrado con Windows DPAPI (`CryptProtectData`)** dentro de la carpeta del perfil (`cloud_sync.dpapi.json`, sin texto plano).

---

## Paso 4 — Sincronizar desde cada carro cuando le comparten Internet del celular

- **Envío inmediato (1 vez, ideal cuando comparten hotspot 1 minuto):**
  ```powershell
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa092\Scripts\SincronizarNube.ps1 `
    -Accion sincronizar -Perfil ".\Alfa092\Perfiles\CarroNorte"
  ```
- **Modo vigilancia silenciosa en segundo plano (reintenta cada 15 segundos sin tocar la caja cuando no hay Internet):**
  ```powershell
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa092\Scripts\SincronizarNube.ps1 `
    -Accion vigilar -Perfil ".\Alfa092\Perfiles\CarroNorte" -IntervaloSeg 15
  ```

---

## Seguridad y respaldo

- **HTTPS obligatorio:** `sync_cloud.py` rechaza enviar tokens por `http://` hacia cualquier host que no sea `127.0.0.1` / `localhost`.
- **Sin secretos en texto plano:** el token del dispositivo queda cifrado por usuario en Windows DPAPI; en D1 solo viven hashes SHA-256.
- **Respaldo independiente:** sigue manteniendo los respaldos locales SQLite de cada carro (`Respaldar` en el POS) y exportaciones periódicas de D1 (`npx wrangler d1 export donde-monin-d1 --remote --output=backup_d1.sql`).
- **Sin amarre:** si más adelante optan por un VPS privado con PostgreSQL, el mismo `sync_cloud.py` funciona cambiando solo la URL HTTPS.
