# Continuidad ALFA 0.8.4

25/11/2026. Incremento independiente en `Alfa084` que cierra la brecha técnica de **cardinalidad variable de locales (`LOC-03` / `LOC-04`)** documentada en `REQUISITOS_LOCALES_REVISION_20261117.md`, conservando intacta `Alfa083` y todas las versiones anteriores. Leer `AGENTS.md`, `CONTINUIDAD_DONDE_MONIN_ANTIGRAVITY.md`, `Alfa084/README.md`, `ALFA084_ENTREGA_Y_PRUEBAS.md` y `REQUISITOS_LOCALES_REVISION_20261117.md` antes de continuar.

Build final verificado: `20261125_010348_be20201c3ff142a0a057a2cb5d8bc3d4`; entrega en `Alfa084/Entrega/0.8.4-laboratorio`. Resultados automatizados PASS: 861 C#/WinForms, 30 locales variables (`LOC-M1`–`LOC-M4`), 95 sincronización, 18 IVA mensual HTTP, 15 JS/DOM simulado y recorrido real de caja 54+20+17. Todos son resultados de laboratorio con datos ficticios; no certifican aceptación humana, Brave físico, macOS, Lenovo ni uso en producción.

Decisiones técnicas vigentes en `Alfa084`:
- `sync_schema` v3 (local) y `central.sqlite` schema 3 (central): no abrir ni migrar perfiles o laboratorios de `Alfa083` ni anteriores.
- `locations` en central almacena `truck_id` (UUID estable), `code` único (`^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$`), `display_name`, `business_status` (`ACTIVE`/`INACTIVE`) y `revision`, separado de `devices` y `credentials`.
- `sync_complete` se evalúa contra el conjunto exacto de locales incluidos en el alcance seleccionado, nunca contra una constante fija de 3.
- Inclusión de locales inactivos en totales consolidados expuesta mediante `include_inactive=1|0` y checkbox explícito en `panel.html` (política predeterminada sujeta a validación de Don Marco; historia nunca borrada).
- Un alta de 3.º o 4.º local no requiere modificar código ni recompilar `DondeMonin.Alfa084.exe`.

Próximos pasos recomendados:
1. Ejecutar validación manual con Don Marco (incluyendo el laboratorio de 2 locales `V_...` o uno nuevo creado con `ProbarLocalesVariables.ps1` / `ProbarIVAMensual.ps1`) y cerrar las preguntas abiertas de IVA, compras, locales inactivos, packs y anulaciones.
2. Según las respuestas de Don Marco: planificar **P2 (Compras persistentes y respaldos)** y **P3 (Sincronización en red real / HTTPS / custodia de credenciales / consulta desde Mac)** en el siguiente incremento versionado (`Alfa085`), sin sobrescribir `Alfa084`.

Git local cerrado en `Alfa084/Versionado` (sin remotos, bases, binarios ni secretos). No publicar ni desplegar sin autorización expresa.
