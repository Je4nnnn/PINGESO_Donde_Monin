# Entrega ALFA 0.8.3 — laboratorio, 17/11/2026

Continuación independiente en `Alfa083`, sin bases comerciales ni migración de laboratorios anteriores. Ejecutable `Alfa083/Entrega/0.8.3-laboratorio/DondeMonin.Alfa083.exe`, auxiliares SyncLab, VatFixture, CashOpenPath, Maintenance y CatalogTools, configuraciones y manifiestos. API/panel en `Alfa083/Integracion`; scripts de inicio y pruebas en `Alfa083/Scripts`. Framework/winsqlite3/Python ya existentes; ninguna instalación o contratación. No apta para producción.

## Funcionamiento entregado

IVA local: seis indicadores, período mensual inicial, Hoy/Mes actual/Mes anterior/rango, detalle contable, cuatro tratamientos tributarios, actualización al entrar y volver desde Ventas, exportación CSV con fecha/alcance/advertencias. $15.000 sin clasificar muestra «Sin determinar», estimación incompleta e hipótesis separada $2.395. No modifica ventas, precios históricos, turnos, UUID ni historial. Clasificación explícita solo futura y régimen descriptivo con permiso ADMIN y auditoría. No clasificación automática de importados.

Panel: consulta mensual autenticada de registros efectivamente recibidos, filtros por local, total, desglose diario/mensual y medios informados, estado/antigüedad/pendientes conocidos por equipo; detalles históricos de caja/inventario y errores. Actualización manual y cada 30 segundos visible/autorizado. CSV administrativo. No promete tiempo real ni que no existan nuevas operaciones offline. Una fuente faltante/antigua/conflictiva impide presentar el alcance recibido como completo.

Sincronizados realmente: ventas con snapshots/precios/clasificación del origen y medios de pago cuando informados, movimientos de inventario y operaciones/turnos/cortes de caja; catálogo observado por origen, sin autoridad remota. Siguen pendientes compras, régimen/clasificación administrativa como configuración compartida, descarga de catálogo/precios y cambios remotos. No se mezclan existencias ni caja entre locales.

Compras persistentes/interfaz se separaron como siguiente incremento por riesgo de reconocer crédito sin validación documental. Hay contrato no persistente y pruebas conservadoras; no hay registro de facturas, crédito validado ni pago determinado. Antecedentes tributarios reales, régimen, remanentes y ajustes faltan. Ver `ALFA083_IVA_Y_COMPRAS.md` para fuentes oficiales y alcance del redondeo histórico conservado.

## Resultados comprobados

| Grupo | Resultado y evidencia |
|---|---|
| Compilación x86 con advertencias como errores | PASS, build `20261117_005302_975dc1f44d564c699a2d8d39d568857f`; manifiesto de fuentes en build/entrega. |
| Regresión heredada C#/WinForms | PASS 821 comprobaciones, 15 suites. |
| Nuevas pruebas IVA dominio | PASS 21: cuatro tratamientos, histórico intacto, hipótesis por venta, régimen descriptivo, compras inválidas/pendientes sin crédito, CSV sin sobrescritura, bloqueo de escritura, reinicio. |
| Nueva interfaz real WinForms automatizada | PASS 11: resumen inicial visible, 15000/2395, consulta al volver, períodos, persistencia, hilo UI y capturas 1366/1024/800. No equivale a aprobación humana. |
| Evidencia de las 17 suites anteriores | `Evidencias/A083P_20261117_005312_e2cd20124da242a9a66f2e48409eb4b4`: resultado global exit 0, 853 comprobaciones; salidas y exit por suite. |
| Transporte/regresión tres locales | PASS 95, exit 0: `Evidencias/Alfa083_Sync_20261117_005531_bacce4b58835429daed94fe53ff6550c`; incluye fixture C# con 54 verificaciones, no sumadas otra vez. 18 ventas/87 eventos iniciales, desconexión, socket cortado tras commit, ACK, desorden, duplicados, reinicios, permisos/revocación, 32 consultas concurrentes, conciliación IVA/caja/inventario, integridad. |
| IVA mensual HTTP real | PASS 18, exit 0: `Evidencias/A083M_f80f0a03b569486abe512435a9d749ff`. Tres bases nuevas: total ficticio $30.470, IVA conocido $1.900, desconocidas $15.000, hipótesis $2.395. Local desconectado/antiguo, mezcla exenta/no afecta, períodos vacíos, rango inválido, autorización CSV, reenvío y reinicio. |
| JavaScript real con DOM simulado | PASS 9, exit 0: `Evidencias/A083Web_ff63496e0a124bd69b180f8cd13908d0`; sondeo condicionado, render, desglose, logout/401, sin almacenamiento de token. No certifica navegador físico. |
| Recorrido de caja en formularios reales con entrega | PASS 20 UI + 17 central, exit 0, además fixture 54 no sumado: `Alfa083/Laboratorios/U_ebff46ab38c94f308f5a0b79c73c6b24`. Confirma una sola vez, recupera apertura, venta/cierre y reenvío exacto de 93 eventos. |
| Conservación 0.8.2 | PASS 560 archivos visibles del manifiesto inicial, cero cambios. `Evidencias/A083_208322aa38ba4a6dbaf68503b6bf0be0/alfa082_conservacion_final.json`. Git anterior limpio/sin remotos, commit `44ae081e72304e52f51e309968e71e8bfeed69c6`. No incluye comparación byte a byte de metadatos ocultos Git. |
| Uso humano, Brave físico, macOS, hardware/DPI/energía | NO VERIFICADO. Recorrido propuesto en manual. A 800×600 se requiere scroll del resumen; no se asegura comodidad sin revisión humana. |
| Régimen/antecedentes y crédito fiscal real/F29 | NO VERIFICADO; funcionalidad de pago real bloqueada por diseño. |

## Fallos conservados y correcciones

Intentos anteriores no se borraron: compilaciones fallidas y evidencia `A083P_20261117_004254_3d38ec1243314530b3df39f233c5f441` por SQLITE_BUSY; integración concurrente inicial `Alfa083_Sync_20261117_004255_fd00a13ca9b44fb6b8f235c9678cf7d1` con 503. La enumeración repetida de zonas Windows dentro de lecturas alargaba su duración; se precarga/cachea la definición, conservando fecha actual por consulta. Las pruebas finales concurrentes pasan. El BUSY de la regresión simultánea no demuestra por sí solo esa misma causa; la regresión completa final se ejecutó secuencialmente y pasó, sin relajar validaciones de integridad. No hay evidencia de pérdida o duplicación en esos intentos.

La nueva prueba visual detectó que Insert de la pestaña previa a crear handle no la presentaba en el control nativo. Se construye el resumen primero; capturas finales revisadas. Se corrigieron también sincronización de espera de tests al cerrar/reabrir durante una consulta; no se quitó la protección de cierre ni la comprobación de hilo UI. Evidencias fallidas `A083P_20261117_004556_265f146faff94dc6a8841319c261ae32`, `A083P_20261117_004916_c3be85a8f5cb49a78ff208f7323190f1` y `A083Visual_*` se conservan. Los PASS finales no sustituyen las verificaciones humanas pendientes.

## Límites de entrega

Solo perfiles nuevos 0.8.3. No abrir bases anteriores para probar NO_AFECTA. No hay actualización bidireccional ni reclasificación histórica. Se conserva política administrativa local de reserva; panel usa 100% de IVA conocido con alcance completo, supuesto visible. Pago y crédito siempre no determinados. Credenciales efímeras y HTTP solo loopback; DPAPI persistente, HTTPS y equipos remotos pendientes. Sin conexión al SII, Eleventa o internet de despliegue.

Git nuevo seleccionado en `Alfa083/Versionado`, sin remotos. Se excluyen bases, perfiles, evidencias, binarios y secretos operativos. ID efectivo y comprobación del snapshot quedan en la auditoría final, fuera del commit para evitar autorreferencia. No se publica nada.
