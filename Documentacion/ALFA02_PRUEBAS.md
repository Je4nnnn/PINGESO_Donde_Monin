# DONDE MONIN ALFA 0.2 — pruebas y evidencias

Fecha: 14/11/2026. **Resultado final: PASS en las ejecuciones completadas del build de entrega. No apta para producción.** Se conservan ejecuciones fallidas intermedias y límites abiertos.

## Procedencia y reproducción

Todas las rutas son relativas a la raíz copiada del proyecto. No se usaron datos comerciales ni bases anteriores para ejecutar tests. Cada ejecución crea bases/perfiles ficticios nuevos.

- **D (protección/entrega):** `Evidencias/Alfa02_Desarrollo_20261114_005828_ba0af0ffcf604bc99c4eb6427c5c8376/`.
- **F (suite final):** `Evidencias/Alfa02_Pruebas_20261114_011006_84cedd8a4a284cab83298b1ccc27ea61/`.
- **Build final:** `Alfa02/Builds/20261114_011004_9a65651521554aeabf7a3627f35d7b57/`. Cinco ejecutables compilados x86 con csc Framework existente, optimización y advertencias como errores. Logs por target y fuentes.json.
- **Entrega:** `Alfa02/Entrega/0.2.0-laboratorio/`. Exe y config de UI y mantenimiento copiados del build final, sin recompilar. `D/entrega_sha256.json` permite cotejar los archivos.

Reproducir las tres suites (build/evidencia nuevos, no renueva los anteriores):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa02\Scripts\Probar.ps1
```

La suite ReliabilityTests.cs se conserva sin editar. Como sus tests de GUI esperan el ListBox anterior, se compila con la UI 0.1 conservada como fixture y los servicios copiados de Alfa02. **Sus tests de GUI no certifican la nueva pantalla**: esta la comprueba SalesUiTests. El complemento AuditRecoveryTests también permanece idéntico. Las siete fuentes de servicios compartidos son idénticas por SHA256 a Alfa01, no solamente equivalentes por revisión visual (`D/reutilizacion_sha256.json`).

## Resumen de ejecuciones finales

| Ejecución | Resultado | Evidencia |
|---|---|---|
| Baseline original, antes de programar | PASS: 83 comprobaciones, exit 0 | D/baseline_original.txt y baseline_resultado.json; build preservado |
| Suite original compilada con servicios Alfa02 | PASS: 83 comprobaciones, exit 0 | F/ReliabilityTests.txt y ReliabilityTests_resultado.json |
| Pantalla nueva y borrador | PASS: 43 comprobaciones en proceso principal, exit 0 | F/SalesUiTests.txt y SalesUiTests_resultado.json |
| Auditoría de recuperación original | PASS: 24 comprobaciones, exit 0 | F/AuditRecoveryTests.txt y AuditRecoveryTests_resultado.json |
| Ejecutable real de entrega | PASS: 3 aperturas/cierres, exit 0 en cada hijo y en supervisor | D/ejecutable_smoke.txt y ejecutable_smoke_resultado.json |
| Conservación previa al anexo | PASS: 177 originales y 35 archivos snapshot, cero cambios | D/conservacion_pre_anexo.json |
| Conservación final | PASS: verificación individual y anexo preservando prefijo | D/conservacion_final.json |

Las tres suites finales suman **150 comprobaciones en procesos principales (83+43+24)**. Además, el hijo de SalesUiTests que recupera una pendiente ejecuta 3 aserciones internas y devuelve 0; su salida está en apertura_cierre_4.txt. No se suman ejecuciones repetidas/baseline para inflar cobertura. El smoke de entrega tiene 3 comprobaciones adicionales independientes. F/resultado.json confirma exit 0 global.

## Casos y métodos

| Caso | Estado | Verificación |
|---|---|---|
| Código, Enter y varios productos | PASS | TEST-A×2 + TEST-B×1: dos líneas y $4.760; código desconocido no cambia carrito |
| Búsqueda | PASS | F3 abre formulario propio, filtro código/descripción sin SQL, selección agrega; mayúsculas no alteran coincidencia |
| Editar cantidades/quitar | PASS | F4/Enter cambia línea y total a $5.950; Supr quita línea seleccionada, $3.570 |
| Vaciar/cierre de borrador | PASS | Prompt inyectado responde No conservando líneas, Sí vacía sin ventas; cierre con No cancelado. Default No de MessageBox comprobado por código, no por automatización del diálogo real |
| Límites y cálculo único | PASS | DraftTicket delega dominio y conserva estado al rechazar cantidad 1.000, exceso monetario o línea 101; originales verifican demás límites y total máximo |
| Sin éxito antes de commit | PASS | Error de escritura inyectado mantiene líneas/pendiente, no recibo; reintento confirma mismo UUID y solo entonces limpia |
| Doble confirmación/edición/cierre | PASS | GateStore retiene escritor propio: segundo F12 no añade intento; controles/cierre bloqueados; BeginInvoke procesa mensajes durante espera |
| Commit sin respuesta | PASS | Excepción after-commit deja venta y pendiente; nueva UI reintenta mismo UUID sin duplicar |
| Pendiente al reiniciar UI | PASS | Proceso nuevo carga pendiente ya guardada, mantiene carrito bloqueado, no autoconfirma; F12 reconcilia una sola venta y archiva pendiente |
| Historial/respaldos fallidos | PASS | Error de lectura conserva lista previa y libera UI; error de respaldo no modifica ventas; respaldo real mediante botón crea snapshot/manifiesto |
| Inicio/cierre con ventas | PASS | Tres procesos nuevos con formulario real consultan automáticamente dos ventas y cierran; integridad y UUID preservados |
| Ejecutable entregado | PASS | ExecutableSmoke lanza exactamente el exe de Entrega con perfil Smoke ficticio nuevo, verifica ruta/PID/HWND del hijo propio, pide cierre normal WM_CLOSE y comprueba exit 0; repite tres veces |
| 1.000 ventas/restauración | PASS | Checkout registra 1.000 ventas/2.000 líneas; $4.760.000; relee todos los UUID/fingerprints, crea backup y restaura a destino nuevo; coteja todos los snapshots |
| Atomicidad y recuperación | PASS | Suite original y complemento terminan solo hijos propios after-header/before-commit/after-commit; otra instancia reconcilia sin parciales, duplicados ni pérdida de venta previa |
| Idempotencia/concurrencia | PASS | Mismo UUID no duplica, distinto contenido se rechaza; ocho escritores de prueba registran solo una venta |
| Errores de SQLite/integridad | PASS | Solo lectura, lock/timeout, SQLITE_FULL mediante límite de páginas de base ficticia, rollback parcial, base ajena/corrupta/versionada; integrity_check/foreign_key_check y sumas |
| Resoluciones | PASS parcial | Disposición de ventanas 1366×768, 1024×768 y 800×600: seis columnas, ticket de altura útil y controles clave dentro del área cliente; capturas propias revisadas visualmente |
| Funcionamiento local | PASS por revisión/ejecución local | Servicios existentes solo SQLite/archivos, búsqueda en memoria, sin rutas de red ni servicios; no se deshabilitó red del equipo como ensayo |
| DPI, lectores, periféricos, Lenovo y usabilidad Marco | NO VERIFICADO | No se generaliza geometría local a escalados, monitores o hardware no ensayados |
| Electricidad, fallo físico de disco/controlador y VFS/fsync | NO VERIFICADO | Interrumpir procesos no reproduce esas averías; no se apagó equipo ni llenó disco real |
| Jornadas prolongadas, backups externos y retención | NO VERIFICADO | Sigue abierto el informe de confiabilidad 0.1; este incremento no configura servicios ni destinos externos |

Las pruebas GUI se ejecutan con formularios propios transparentes, mensajes procesados y perfiles aislados. DrawToBitmap captura solo el formulario propio. No certifica respuesta de teclado humana en milisegundos ni apariencia a DPI arbitrario. Capturas finales: F/SalesUiTests_DatosFicticios/Ventas_1366x768.png, Ventas_1024x768.png y Ventas_800x600.png. No se accedió a ventanas o bases de Eleventa.

## Fallos intermedios conservados

No se declara «cero fallos históricos». Cada fallo detuvo la ejecución de las suites posteriores hasta corregirse:

| Ejecución | Estado histórico | Causa y resolución |
|---|---|---|
| Build 20261114_010522_b6cd2a647520462eb5dab704454c63f5 | FAIL de script después de compilar | Pipeline de strings no enlaza Get-FileHash; corregido con -LiteralPath. Logs de compilador conservados; no hubo prueba marcada PASS en esa invocación |
| Evidencias/Alfa02_Pruebas_20261114_010537_4da4b7cd6c4d45688cbd7ad7e7dcc4fb | FAIL UI, original 83 PASS | Espera incompleta antes del botón historial; complemento no ejecutado |
| Evidencias/Alfa02_Pruebas_20261114_010628_c98fbb500cfc4c1d85d73176032a07e4 | FAIL UI, original 83 PASS | Diagnóstico de estado/mismo fallo; preservado |
| Evidencias/Alfa02_Pruebas_20261114_010707_3c6dc89566274516ad436b2aba7f6a3c | FAIL UI, original 83 PASS | Diagnóstico identifica botón aún deshabilitado. Espera corregida sin relajar expectativa de conservación |
| Evidencias/Alfa02_Pruebas_20261114_010754_def10bdc495c474a94457340067bd1d2 | FAIL apertura nueva, original 83 PASS | Readiness anterior a Shown podía aceptarse prematuramente; controles inicialmente deshabilitados hasta consulta inicial |
| Evidencias/Alfa02_Pruebas_20261114_010829_b018e9777051481ea196cff2297619c6 | PASS 83+38+24 | Verificación completa tras correcciones; anterior a formato es-CL y ampliación F3/pendiente |
| F, build final | PASS 83+43+24 | Repetición justificada por cambios finales de presentación y ampliación de pruebas, más smoke posterior sobre copia idéntica |

No se reprodujo un fallo de almacenamiento en esos resultados intermedios: fallaron escenarios de interfaz/harness y se documentaron. La conclusión se limita al build final y casos ejecutados. No se implementan más módulos antes de evaluación manual de Ventas con Don Marco.
