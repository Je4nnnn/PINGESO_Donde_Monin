# Entrega ALFA 0.8.4 — laboratorio (cardinalidad variable de locales), 25/11/2026

Continuación independiente en `Alfa084` sobre las fuentes de `Alfa083`, conservando intactas todas las versiones anteriores (`Prototipo` a `Alfa083`). Datos exclusivamente ficticios. No apta para producción ni para determinar el F29. No abrir bases/perfiles de versiones anteriores (`sync_schema` v3 y `central.sqlite` schema 3).

Ejecutables empaquetados en `Alfa084/Entrega/0.8.4-laboratorio`: `DondeMonin.Alfa084.exe`, `SyncLab.exe`, `VatFixture.exe`, `CashOpenPath.exe`, `Maintenance.exe`, `CatalogTools.exe`, archivos `.exe.config`, `fuentes_compiladas.json` y `manifest.json`. API/panel en `Alfa084/Integracion`; scripts en `Alfa084/Scripts`. Misma plataforma existente: C# WinForms x86 (`.NET Framework 4.8.1`), `winsqlite3.dll`, Python 3 estándar loopback y Node solo para verificar JS. Sin instalaciones ni servicios externos.

## Cambios principales implementados (`LOC-03` / `LOC-04`)

1. **POS C# y scripts sin lista fija de 3 locales:**
   - `Alfa084/src/Sync/Outbox.cs`: elimina `CHECK(label IN ('FoodTruck01','FoodTruck02','FoodTruck03'))` y admite cualquier código válido `^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$` con `Outbox.ValidateLabel`. Agrega sobrecarga `EnableLaboratory(path, label, truckId, deviceId)` validando UUIDs canónicos distintos. Incrementa `sync_schema` a versión `3` para rechazar perfiles v2 de 0.8.3 sin migración silenciosa.
   - `Alfa084/src/UI/Program.cs` y `Alfa084/Scripts/IniciarFoodTruck.ps1`: aceptan cualquier código de local válido en `--laboratorio-sync` / `-Local` sin cambiar código ni recompilar el POS.
   - `Alfa084/tools/SyncLab.cs`: conserva el fixture heredado de 3 locales y agrega `--init-local` y `--add-sale` para crear/operar locales dinámicos arbitrarios con el motor C# real.
2. **Registro central dinámico con dimensiones separadas (`Alfa084/Integracion/lab.py`, `projection.py`, `monthly_vat.py`):**
   - Esquema central `schema = '3'` con tabla `locations` (`truck_id`, `code`, `display_name`, `business_status` `ACTIVE`/`INACTIVE`, `created_utc`, `updated_utc`, `revision`) vinculada por clave foránea desde `devices(truck_id)`.
   - Flujo administrativo auditable e idempotente para alta de locales y cambio de estado de negocio: endpoints `ADMIN` (`GET /api/locations`, `POST /api/locations`, `POST /api/locations/status`) y comandos CLI (`register-local`, `set-location-status`). Rechaza identidades clonadas (`409`) y accesos desde rol `DEVICE` (`401`).
   - Separación estricta de tres dimensiones: **estado de negocio** (`ACTIVE`/`INACTIVE`), **credencial** (`VIGENTE`/`REVOCADA`/`VENCIDA`) y **sincronización conocida** (`SIN_PRIMERA_RECEPCION`, `PENDIENTES_O_PARCIAL`, `AL_DIA_SEGUN_ULTIMO_INFORME`, `INFORMACION_ANTIGUA`, `REQUIERE_REVISION`, `DISCREPANCIA_ENTIDADES`, `CREDENCIAL_REVOCADA`/`CREDENCIAL_VENCIDA`).
   - Completitud `sync_complete` calculada contra el conjunto real de locales incluidos en el alcance (nunca contra el número 3). Con 2 locales registrados y sincronizados, `sync_complete = True`.
   - **Política de locales inactivos transparente (sin decisión silenciosa):** parámetro explícito `include_inactive=1|0` (por defecto `1` para no ocultar ventas históricas), informando en `vat_summary` los locales incluidos, inactivos excluidos, pendientes de primera sincronización y nota visible de que la política predeterminada queda pendiente de validación con Don Marco. Las ventas históricas nunca se borran y la recepción tardía se acepta sin pérdida ni duplicación.
3. **Panel web dinámico (`Alfa084/Integracion/panel.html`, `test_panel.js`):**
   - Elimina opciones fijas de 3 locales en HTML; `<select id="truck">` se puebla dinámicamente desde `/api/report` (incluyendo etiqueta `[INACTIVO]`).
   - Agrega checkbox `Incluir locales inactivos en totales` y columnas separadas para `Estado negocio`, `Credencial` y `Estado sincronizacion`. Conserva CSP por hash SHA-256, token solo en memoria y sondeo de 30 s solo visible y autorizado.

## Resultados comprobados (25/11/2026)

| Grupo | Resultado y evidencia |
| --- | --- |
| Compilación x86 `/warnaserror+` (23 targets) | **PASS**, build `20261125_010348_be20201c3ff142a0a057a2cb5d8bc3d4`; entrega `Alfa084/Entrega/0.8.4-laboratorio`. |
| Suites C#/WinForms (17 suites) | **PASS 861 comprobaciones** (853 heredadas + 8 nuevas en `SyncIntegrityTests`), exit 0: `Evidencias/A084P_20261125_010357_7be2335b8b6f435a8f8975f4240902ae`. |
| Locales variables HTTP/CLI (`LOC-M1` a `LOC-M4`) | **PASS 30 comprobaciones**, exit 0: `Evidencias/A084V_20261125_010612_fd6ab0d80d3b4d1ebad92558022df91c` · Lab `V_20261125_010612_b3b5a2c1a2df4c09848ad4968dfa6782`. Cubre 2 locales registrados, 1 sin primera recepción, inactivación con historia y recepción tardía, revocación separada de negocio, alta de 3.º (API) y 4.º (CLI) sin recompilar POS, idempotencia, rechazo de clonación, CSV y reinicio central. |
| IVA mensual HTTP real (regresión 3 fixtures) | **PASS 18 comprobaciones**, exit 0: `Evidencias/A084M_1993951266774f6c8f3ad555f6986600` · Lab `M_03c082b02b7d4a998fbe4db9e3b70a0f`. |
| Recorrido real de caja UI + central | **PASS 54 fixture + 20 UI real + 17 central**, exit 0: Lab `Alfa084/Laboratorios/U_029a09fa3a184f7c95fc979e1b34baed`. |
| Transporte/regresión sincronización 3 locales | **PASS 95 comprobaciones** (incluye 54 driver C# no sumadas aparte), exit 0: `Evidencias/Alfa084_Sync_20261125_010637_244355a1d6a64722999e9e6aa233a83d` · Lab `I_20261125_010637_6a9812c667aa43c9810c688d87dadad3`. |
| JavaScript real del panel con DOM simulado | **PASS 15 comprobaciones** (9 heredadas + 6 nuevas de selector dinámico, inactivos y estados separados), exit 0. No certifica navegador físico. |
| Conservación `Alfa083` | Verificada contra manifiesto SHA-256 inicial (1.031 archivos visibles) en `Evidencias/A084_20261125_005549_46cdfe04c9484467861dc2df06accd9b`. |
| Uso humano, Brave físico, macOS, Lenovo, compras reales, HTTPS/red real | **NO VERIFICADO / PENDIENTE.** |

## Límites y pendientes que permanecen abiertos

- Validación manual con Don Marco (comprensión de IVA/hipótesis/reserva, política predeterminada de locales inactivos, nombres definitivos de los 2 locales operativos, compras/crédito fiscal y régimen tributario).
- Compras persistentes y crédito fiscal siguen diferidos (`PurchaseDraft` no persistente; crédito e impuesto a pagar siempre `NO DETERMINADO`).
- Sincronización en red real (HTTPS, alojamiento central, enrolamiento remoto entre equipos físicos, custodia persistente / causa DPAPI `Win32=2`) sigue pendiente.
- Pruebas físicas en Brave, macOS, Lenovo C225 y cortes eléctricos reales siguen pendientes.
