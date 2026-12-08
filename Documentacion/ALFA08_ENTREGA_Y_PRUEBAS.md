# ALFA 0.8.0 — entrega y pruebas de laboratorio

16/11/2026. Implementación aislada de ALFA07, sin bases comerciales ni servicios externos. No lista para ventas reales ni despliegue remoto. La sincronización implementada es de ventas; catálogo/precios/stock/configuración remotos tienen reglas diseñadas, sin aplicación automática.

## Auditoría inicial y conservación

AGENTS, contexto completo, continuidades 0.6/0.7 y entrega 0.7 leídos. Ausencia de `.git` en raíz comprobada; Git está instalado en PATH en este equipo, a diferencia del diagnóstico histórico. Se mantiene C# WinForms/x86 y Framework 4.8.1 existentes; proveedor POS winsqlite3 del SO, sin NuGet/SDK nuevo. Python existente 3.14.3/SQLite 3.50.4 se usa solo para integración/central de laboratorio.

Ventas, catálogo/inventario, caja/corte, reportes/IVA y configuración se verificaron mediante las trece suites conservadas. ALFA07 no tiene sincronización. Rutas originales: `Alfa07/Entrega/0.7.0-laboratorio`, `Alfa07/Perfiles/Ficticio/alfa01.sqlite`, journals y Logs en ese perfil; otros perfiles Bad07/R07 son fixtures históricos de pruebas/restauración. No se usaron sus bases como origen de simulación. Cada versión conserva perfiles independientes; los perfiles comerciales de etapas anteriores tampoco se usaron.

Auditoría `Evidencias/Alfa08_Auditoria_20261116_180935_01ab7b71cb614e0cb263946fd99d350c`: 646 archivos originales de Alfa07, SHA-256 antes/después, cero diferencias. En la primera regresión copiada, una ruta literal de restauración heredada creó un NUEVO perfil ficticio `Alfa07/Perfiles/R07_86e4c0500ed84b1eaa24411cd7a5cecc/alfa01.sqlite`. No modificó archivos existentes. Se conservó esa evidencia, se corrigieron todas las rutas de perfil/restauración en la copia 0.8 y se reejecutó regresión. No se oculta esa incidencia como aislamiento perfecto del primer intento.

ALFA07 permanece recuperable en su ubicación original, incluyendo ejecutable/config y fuentes, con los hashes iniciales para cotejo. No se migró ni sobrescribió ninguna base histórica.

## Artefactos

- Entrega: `Alfa08/Entrega/0.8.0-laboratorio/DondeMonin.Alfa08.exe` y config; versión 0.8.0.0.
- Driver de simulación: `SyncLab.exe`, compilado con las mismas fuentes C#; genera tres bases y ventas/outbox atómicas.
- API/worker/web: `Alfa08/Integracion/lab.py`, Python estándar existente; arranque interactivo explicado en README.
- Herramientas propias Maintenance/CatalogTools conservadas con rutas 0.8. No compartir perfiles/backups con credenciales locales.
- Build exacto: `Alfa08/Builds/20261116_181811_dd7a617cc9954f33b486eec8254c2ea9`, con logs de compilación y fuentes.json.
- Documentos: arquitectura/seguridad/conflictos, alojamiento y continuidad nuevos, sin reemplazar R1/R2 ni informes 0.7.
- Repositorio local seleccionado: `Alfa08/Versionado`; script GuardarVersionLocal.ps1 usa lista cerrada, sin bases/binarios/logs/perfiles ni remotos. La raíz histórica sigue sin .git. No hubo push ni cambios globales Git. Las claves ficticias de fixtures heredados son ejemplos de pruebas, nunca credenciales operativas.

## Resultados comprobados

| Verificación | Resultado / evidencia |
|---|---|
| Puerta ALFA07 copiada, antes de extensión | PASS, 795 aserciones, trece exit 0. Evidencias/Alfa08_Pruebas_20261116_180947_8ec531be103d4475b28cd5e4dc211a39. |
| Regresión final C#/WinForms/SQLite con extensión | PASS, 795 aserciones, trece exit 0 y resultado global 0. Evidencias/Alfa08_Pruebas_20261116_181818_db34a92a34ba47babfb3c5735efd6bad. |
| HTTP/SQLite/outbox/procesos/autorización/sesión | PASS, 50 comprobaciones, exit 0. Evidencias/Alfa08_Sync_20261116_182318_e4aa0819e64b448cac1e8234717c7084. |
| Tres aperturas/cierres del binario entregado, perfil ficticio nuevo | PASS, tres exit 0. Entrega/0.8.0-laboratorio/smoke.txt y smoke_resultado.json. |
| Apertura/cierre del binario con cada base de integración | PASS, FoodTruck01/02/03, ventana propia y exit 0; smoke_sync.json. No prueba aprobación visual. |
| Integridad histórica ALFA07 | PASS, 646 archivos previos sin cambios; perfil NUEVO incidental documentado arriba. |
| Custodia persistente DPAPI | FAIL DE ENTORNO al proteger la credencial; no se guardó texto plano. Se sustituyó por sesión efímera explícita. Custodia persistente queda NO VERIFICADA. |
| macOS/Safari físico, tres equipos físicos, energía/red real prolongada | NO VERIFICADO. Simulación con tres bases y procesos propios en Windows; sin certificación de hardware remoto. |
| HTTPS público, PostgreSQL, hardening, recuperación de desastre físico | NO VERIFICADO / diseñado para fase posterior. Ningún despliegue. |

795 son aserciones principales, no escenarios de aceptación independientes. La regresión: Reliability83, SalesUI43, Catalog64, CatalogUI18, AuditRecovery24, Reports62, ReportsUI289, Cash51, CashUI24, Stock41, StockUI21, Admin55, AdminUI20. Se conservan tests/errores/capturas y limitaciones anteriores; no se declara resuelta causalmente toda incidencia histórica UIA/PaintPrivate.

## Prueba del criterio principal

Laboratorio final `Alfa08/Laboratorios/I_20261116_182318_7860ad3f73db46dea73bc1dbd10971ef`:

| Origen | Ventas aceptadas | Total CLP |
|---|---:|---:|
| FoodTruck01 | 4 | 25.420 |
| FoodTruck02 | 4 | 37.320 |
| FoodTruck03 | 4 | 49.220 |
| Consolidado | 12 | 111.960 |

IVA estimado 11.400; bruto afecto 71.400, exento 28.560, sin clasificar 12.000. Snapshot comercial por venta, no impuesto a pagar. Los precios actuales del catálogo se cambiaron después de vender y los snapshots históricos quedaron intactos.

Driver C#: commit/reintento del mismo UUID no duplica; fallo antes del commit revierte venta/outbox; trigger de fallo de inserción outbox revierte venta; integrity_check y conciliación local. Integración: servidor ausente con operaciones locales ya confirmadas; backoff durable; ACK perdido después del commit central; envío parcial de dos operaciones; reconexión; recibo repetido; rechazo de UUID con metadata/payload alterados y suplantación; roles separados; revocación/rotación; conciliación exacta por local/consolidada; reenvío de eventos previamente ACK; reinicio del servidor en otro proceso con mismos recibos; sesión real en proceso nuevo con clave por pipe anónimo de prueba y sin persistirla; credencial ADMIN anterior revocada por sesión nueva. El reenvío de perfil recuperado se representa restableciendo solo sus estados de transporte en el fixture, no prueba pérdida física/restauración completa de una instalación.

## Intentos intermedios conservados y límites

Primera integración: DPAPI_FAILED tras pasar generación C#/atomicidad. Segunda: la aserción de rotación usó por referencia el diccionario de claves actualizado; obtuvo 409 de origen porque ya estaba usando la clave NUEVA, no la anterior. Se corrigió el fixture copiando el diccionario y se comprobó 401 para la clave antigua; no fue una aceptación del token revocado. Se conservan resultados parciales en sus carpetas Integracion_*. No sumar suites intermedias a la cifra final.

Un comando inicial de compilación del smoke usó rutas con `/` que el csc legado interpretó incorrectamente (CS1504); se corrigió a rutas absolutas Windows. Compilación corregida exit 0 y tres aperturas/cierres comprobados; no se atribuye ese error de invocación al POS. Una consulta de reporte eligió por orden alfabético una corrida fallida; no alteró datos; los resultados finales usan la ruta exacta anterior.

Queda diseñado, no implementado: exportación de operaciones no comerciales distintas de ventas (caja/stock/configuración/catálogo), inbox descendente, resolución administrativa de conflictos, enrolamiento persistente de equipos, TLS remoto/PostgreSQL, expiración/MFA/rate limit integral, exportación de errores offline y recuperación/clonación completa. No declarar completadas esas capacidades ni habilitar producción. El resultado demostrado es consolidación diferida de ventas ficticias sin pérdida ni duplicación bajo los fallos ensayados.
