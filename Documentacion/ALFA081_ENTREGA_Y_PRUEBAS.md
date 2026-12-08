# ALFA 0.8.1 — entrega, pruebas y limitaciones

16/11/2026. Versión independiente en Alfa081, continuando los servicios C#/WinForms/SQLite existentes. No instalación, datos comerciales, conexión a Eleventa, contratación ni despliegue remoto. No apta para producción.

## Auditoría y conservación

Leídos AGENTS, contexto completo, README/entrega/continuidad de 0.8 y antecedentes de 0.7. Código 0.8 realmente implementaba solo venta v1, outbox atómica, API/worker loopback y web de consulta; pagos/caja/stock/catálogo remotos no estaban transportados. Se conservaron esas limitaciones y sus pruebas como antecedente.

Git anterior en `Alfa08/Versionado`: limpio, commit `8c26ecdf9412cb24c744412558adebded1fb8d8e`, sin remotos; raíz sin .git. No se modificó ese repositorio. Nuevo snapshot seleccionado en `Alfa081/Versionado`, sin remotos, con fuentes/scripts/HTML/documentos por lista cerrada; excluye bases, perfiles, binarios, logs y secretos. `.gitattributes * -text` conserva bytes recuperables. ID del nuevo commit y cotejo de blobs quedan en la evidencia final de auditoría para evitar autorreferencia.

Auditoría `Evidencias/Alfa081_Auditoria_20261116_191218_05f5d3582d394e34a3918d343e9ce5b2`: manifiesto inicial de **1.026 archivos de Alfa07 y Alfa08**, comparación posterior **cero diferencias**. No se usaron bases históricas como fixtures. La regresión de venta v1 ejecuta el driver 0.8 original con salida dirigida expresamente a carpetas NUEVAS de Alfa081. No altera la entrega ni perfiles anteriores. ALFA07/0.8.0 siguen recuperables.

Herramientas presentes: Framework 4.8.1/csc x86, winsqlite3 del SO, Python 3.14.3/SQLite 3.50.4; Node existente para sintaxis/WebCrypto. Ninguna dependencia instalada. Rutas de datos 0.8.1: `Alfa081/Perfiles` para POS normal y `Alfa081/Laboratorios/I_fecha_uuid/FoodTruck01/02/03/alfa01.sqlite` más central.sqlite para simulación. Journals y Logs dentro de cada perfil; credenciales de sync exclusivamente en memoria.

## Entrega

| Artefacto | Ruta |
|---|---|
| POS y config 0.8.1.0 | Alfa081/Entrega/0.8.1-laboratorio/DondeMonin.Alfa081.exe |
| Driver C#, config y herramientas propias | Mismo directorio: SyncLab.exe, Maintenance.exe, CatalogTools.exe |
| Build exacto verificado | Alfa081/Builds/20261116_193219_3a42348e6dd741999b5dda29bf4cddd7 |
| API, worker, validadores, proyección, panel | Alfa081/Integracion/lab.py, contracts.py, projection.py, panel.html |
| Instrucciones reproducibles | Alfa081/README.md y Scripts/ProbarSincronizacion.ps1, IniciarIntegracion.ps1, IniciarFoodTruck.ps1 |
| Arquitectura/autoridad y seguridad | ALFA081_ARQUITECTURA_Y_AUTORIDAD.md, ALFA081_SEGURIDAD.md |
| Continuidad | CONTINUIDAD_ALFA081.md |

La entrega C# depende del runtime existente, no es autocontenida. API/panel se ejecutan desde Integracion dentro de la raíz completa copiada. No existe paquete remoto ni instalador del sistema. Se conservan namespaces técnicos de versiones previas por continuidad, pero perfiles, binarios y versión son independientes.

## Resultados finales comprobados

| Verificación | Resultado y evidencia |
|---|---|
| Regresión heredada (ALFA07/08) | **795 PASS**, trece procesos exit 0. Suite final A081P_20261116_193225_7912d3f0ecb543da9d0c049e307b7372. |
| Integridad nueva de outbox | **11 PASS**, proceso SyncIntegrityTests exit 0 en misma suite; global exit 0 con 14 procesos. |
| Driver C# con interrupciones POS | **54 PASS**, exit 0, stdout dentro del laboratorio final; incluye dos procesos interrumpidos por local y rollback por tipo de evento. |
| Integración final desde binarios entregados | **95 PASS**, exit 0: Evidencias/Alfa081_Sync_20261116_194304_bab898b9125a42efb1b1598433f5569d. Su primera comprobación valida el driver anterior: no sumar ese driver dos veces como escenarios independientes. |
| Regresión del contrato v1 con driver 0.8 intacto y API nueva | **13 PASS**, exit 0: Evidencias/A081L_a598f5daacd1458da0f491d1d34f7cf8. Conserva 12 ventas/111960/IVA11400; pagos sin especificar. |
| Puerta inicial de integración 0.8 copiada antes de extender | **50 PASS**, exit 0: Alfa081_Sync_20261116_191346_27a60c2a633b40c1bd8c5f6d823d7c7f. |
| POS final real, perfil nuevo | **3 aperturas/cierres PASS**, exit 0 en Entrega/0.8.1-laboratorio/smoke.txt y smoke_resultado.json. |
| POS final con las tres bases de integración | **3 aperturas/cierres PASS**, ventana/ruta de hijo propio y exit 0 en smoke_sync.json. No prueba interacción humana ni apariencia aprobada. |
| JavaScript/Python/WebCrypto | PASS sintaxis y derivación PBKDF2 interoperable, exit 0, sin imprimir secretos: auditoría/web_crypto_syntax.json. NO VERIFICADO navegador físico/macOS. |
| DPAPI CurrentUser | **FAIL de entorno**, Win32 2 en sonda, sin secreto persistido; causa raíz NO VERIFICADA. Estrategia de sesión en memoria probada. |

795 = Reliability83 + SalesUI43 + Catalog64 + CatalogUI18 + AuditRecovery24 + Reports62 + ReportsUI289 + Cash51 + CashUI24 + Stock41 + StockUI21 + Admin55 + AdminUI20. Son aserciones principales, no aceptación comercial. Los once controles nuevos verifican, entre otros, venta/stock/caja sin evento, hash alterado con trigger restaurado, esquema anterior, inmutabilidad y ACK sin recibo/fecha. Toda corrupción es deliberada en COPIAS ficticias; la fuente queda íntegra.

## Conciliación de tres locales

Laboratorio final: `Alfa081/Laboratorios/I_20261116_194304_dcb8ea8621d143cab3d04cadf5975e8c`. Cada local genera 29 eventos: 6 ventas, 15 movimientos de stock, 4 snapshots de producto, 1 apertura, 2 movimientos de caja y 1 corte. **87 eventos**, sin pérdida/duplicación bajo los fallos ensayados.

| Origen | Ventas | Total CLP | IVA estimado | Stock A | Stock B | Efectivo | Tarjeta | Transferencia | Caja esperada/contada |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| FoodTruck01 | 6 | 27.800 | 2.280 | 92 | 46 | 11.020 | 9.830 | 6.950 | 21.820 |
| FoodTruck02 | 6 | 39.700 | 4.180 | 192 | 96 | 14.590 | 14.590 | 10.520 | 36.190 |
| FoodTruck03 | 6 | 51.600 | 6.080 | 292 | 146 | 18.160 | 19.350 | 14.090 | 50.560 |
| Consolidado monetario | 18 | **119.100** | **12.540** | No sumar | No sumar | **43.770** | **43.770** | **31.560** | Cortes separados |

Fuente independiente de comparación: `expected.tsv`, generado por SalesReports C#, stock/caja local después de operaciones confirmadas. Central compara pagos/cortes por turno y origen, secuencias, kardex y cantidades. Bruto afecto 78.540, exento 28.560, sin clasificar 12.000. No estimar impuesto sobre sin clasificar. Precio actual TEST-A cambia a9999/revisión2 después de vender; snapshots históricos permanecen intactos, incluso con llegada invertida del catálogo.

## Fallos ensayados y cobertura

Servidor ausente con ventas/operaciones confirmadas; persistencia/backoff por evento; ACK perdido tras commit central; lote parcial; corte recibido antes de apertura/ventas; catálogo nuevo antes de snapshot viejo; duplicados y UUID/secuencia/referencia reutilizados; payload/totales/pago inválidos; suplantación; 32 lecturas/duplicados concurrentes con 8 workers; reinicio central en proceso nuevo con mismos recibos; fallo tardío de worker sin degradar ACK; ACK nulo rechazado; status anterior al último evento; credenciales revocadas/vencidas, sesiones rotadas y reinscripción explícita sin revivir token; puerto exclusivo y CSP por hash.

Los procesos POS de fixture terminan mediante Environment.Exit antes/después del commit, dejando journal durable. El padre reabre y reintenta el mismo UUID, confirma una sola venta y conserva pago/stock/impuesto/outbox. Es interrupción de proceso ensayada, no corte físico de energía. La simulación representa tres bases en un equipo, no tres equipos físicos certificados.

## Incidencias intermedias conservadas

1. Puerta inicial de regresión: AdminTests rechazó ruta de restauración demasiado larga al añadir un carácter a Alfa081. No alteró backups ni bases previas. Se acortó el prefijo de nuevas evidencias a A081P, sin relajar BackupPaths; Admin55/UI20 pasaron en A081B_a5f65220204a4d6fb3da980b3f91d604 y luego toda la suite pasó con la extensión.
2. Dos intentos iniciales de integración fallaron en una aserción de backoff mal planteada: se medía la suma de intentos de todos los eventos, aunque otros eventos elegibles pueden avanzar, y la llamada offline de estado consume tiempo. Fixture corregido: próximo intento futuro de prueba y contador del MISMO evento. No se falsean como PASS; carpetas 192629 y192735 permanecen.
3. Intento 192846 pasó conciliación pero agotó5s al probar segunda sesión: Windows permitía reutilizar el puerto de HTTPServer y la consola nueva llegó a solicitar clave. Se corrigió uso exclusivo del puerto y reserva antes de rotar. Suites posteriores verifican rechazo de segunda sesión y continuidad de la activa. El timeout del fixture terminó únicamente su proceso hijo.
4. El supervisor PowerShell inicial abortaba por stderr de Python antes de registrar exit code. Se cambió a ProcessStartInfo con stdout/stderr separados y resultado persistido. No se borraron salidas intermedias.
5. Se corrigió en 0.8.1 la ruta heredada de Scripts/Restaurar.ps1 que apuntaba a una entrega0.7 inexistente bajo la carpeta nueva. El ejecutable Maintenance entregado y los servicios de restauración siguen sujetos a perfil nuevo e integridad; no se modificó el script de 0.8 anterior.

No se identificó pérdida/duplicación de operaciones aceptadas en los fixtures finales. No se afirma ausencia universal de errores. Todas las limitaciones previas de hardware/DPI/jornada/energía/UIA y validación comercial permanecen.

## Pendientes explícitos

- NO VERIFICADO: Mac/Safari y navegación humana, tres equipos/red real, jornada prolongada, energía/almacenamiento físico, dispositivos y seguridad integral del SO.
- No implementado: HTTPS remoto/PostgreSQL, inscripción protegida durable de instalaciones, descarga/inbox, catálogo global autorizado, cambios remotos de inventario/precios/configuración, resolución administrativa de conflictos y distribución de secretos a equipos reales.
- Solo consulta de snapshots de producto/origen; cambios de clasificación/políticas hechos fuera de los servicios no se convierten automáticamente en snapshots. Clasificación histórica de cada venta sí viaja.
- Web muestra datos recibidos y antigüedad; puede desconocer pendientes offline. Listas/reportes del laboratorio recorren eventos y no representan paginación/retención/capacidad de producción. Importes extraordinarios más allá de precisión segura del navegador requieren representación decimal/string en una futura API de producción.
- Backup y sincronización son independientes. Restauración completa/clonación/reinscripción todavía exige diseño/ensayo adicional. No migrar bases0.8 automáticamente ni modificar identidades para eludir un conflicto.

Resultado: envío diferido ampliado, consultas y conciliación de operaciones ficticias de tres locales; no autorización de producción ni inicio de implementación remota.
