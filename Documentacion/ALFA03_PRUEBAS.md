# ALFA 0.3 — pruebas, resultados y límites

14/11/2026. Pruebas automatizadas exclusivamente sobre bases y XLSX ficticios nuevos. El perfil comercial histórico solo se preparó y verificó en lectura; no se usó para pruebas destructivas ni ventas automatizadas. Ninguna operación en Eleventa.

## Evidencia exacta

- **D:** `Evidencias/Alfa03_Desarrollo_20261114_020345_402b6b1f7fcc4a2f9790559106011be4/` (protección, diagnósticos, baseline, preparación y smoke).
- **F:** `Evidencias/Alfa03_Pruebas_20261114_022631_06a4a0bc2d5042c483d438c7bab4368c/` (suite final).
- **Build final probado:** `Alfa03/Builds/20261114_022628_0026b3f815164e67ba2ee1f1facdb130/`.
- **Entrega:** `Alfa03/Entrega/0.3.0-laboratorio/`. UI, mantenimiento y herramienta de catálogo copiados del build probado; ver hashes finales en D/entrega_sha256_final.json. CatalogProfileCheck se compiló aparte, contra Maintenance de entrega, como herramienta verificadora de solo comprobación.

Compilador csc del Framework existente, x86, optimización y advertencias como errores, sin paquetes nuevos. Reproducir desde raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa03\Scripts\Probar.ps1
```

Cada invocación crea build y evidencias nuevos. El supervisor drena stdout/stderr asíncronamente, registra PID/exitCode y tiene timeout; solo puede terminar el proceso propio que acaba de crear. La suite nueva de UI usa Application.Run y Control.CheckForIllegalCrossThreadCalls=true. No hay PASS basado solamente en que se haya creado un archivo.

## Suites finales

| Suite | Resultado | Evidencia |
|---|---|---|
| ReliabilityTests (aserciones 0.1) | PASS, 83, exit 0 | F/ReliabilityTests.txt y resultado individual |
| SalesUiTests (aserciones 0.2) | PASS, 43 principales, exit 0 | F/SalesUiTests.txt y resultado individual |
| CatalogTests | PASS, 64, exit 0 | F/CatalogTests.txt y resultado individual |
| CatalogUiTests | PASS, 18, exit 0 | F/CatalogUiTests.txt y resultado individual |
| AuditRecoveryTests | PASS, 24, exit 0 | F/AuditRecoveryTests.txt y resultado individual |
| Ejecutable de entrega | PASS, tres aperturas/cierres normales, exit 0 | D/smoke_entrega.txt y smoke_entrega_resultado.json |
| Perfil comercial preparado | PASS: 82 productos, 7 departamentos, cero ventas, integridad y coincidencia con origen | D/perfil_catalogo_verificado.txt y resultado, sin listar catálogo completo |

Las cinco suites suman **232 comprobaciones principales (83+43+64+18+24)**. El hijo de SalesUiTests conserva además tres aserciones internas de recuperación; no se inflan conteos con baseline o ejecuciones repetidas. El smoke es adicional. Todos los exit codes finales son 0. Hubo fallos intermedios, documentados abajo; no se afirma cero fallos históricos.

Las suites 0.1/0.2 se compilan con sus ventanas históricas como fixtures y los servicios evolucionados; no certifican la UI nueva por sí mismas. CatalogUiTests verifica la ventana 0.3 y su integración. ReliabilityTests/AuditRecoveryTests conservan sus aserciones; SalesUiTests conserva las suyas y solo mueve SetCompatibleTextRenderingDefault al runner que inicia el loop real.

## Matriz de casos

| Caso | Estado | Método |
|---|---|---|
| CLP y precisión | PASS | $1.500→1500, $1.500.000, número XLSX entero; fracciones/separadores ambiguos y venta cero rechazados; opcionales cero/NULL distintos |
| Código largo/ceros iniciales | PASS | Fixture de 35 dígitos, bind_text y typeof(code)=text; código numérico XLSX rechazado para evitar pérdida previa |
| XLSX válido/esquema | PASS | Headers, filas, inline strings; original real con shared strings se analiza íntegramente después de validar el lector |
| Malformados y duplicados | PASS | No-ZIP, encabezado ajeno, fórmula, código numérico/vacío, descripción vacía, precio inválido y códigos duplicados dentro/entre hojas: Apply no deja importación parcial |
| Preview alterado/origen cambiado | PASS | Apply relee el archivo bloqueado; no confía en el objeto de UI; rechaza hash diferente después de preview |
| Reimportación | PASS | Mismo hash devuelve 0 y un lote; otro archivo omite existentes, identifica cambios y preserva edición manual |
| Migración versionada | PASS | Fixture v1 con venta: fallo antes de commit revierte DDL/user_version; reintento migra v2 y conserva fingerprint de venta |
| Edición/concurrencia | PASS | Reapertura conserva ID/precio/descripción; revisión obsoleta falla; excepción antes de commit no cambia precio |
| Activar/desactivar | PASS | UI y repositorio conservan identidad; activos vuelven a búsqueda; no hay borrado físico de producto |
| Venta integrada | PASS | UI edita catálogo, agrega con Enter/F2 varios productos y confirma $5.100 ficticios; nueva consulta usa precio vigente |
| Históricos | PASS | Cambiar precio/descripción/activo después de confirmar no modifica líneas/fingerprint/total previos |
| Existente/inactivo | PASS | CommitLive rechaza venta nueva inexistente/inactiva; mismo UUID ya confirmado reconcilia aunque luego se desactive |
| Importación atómica | PASS | Excepción después de fila revierte productos/departamentos/lote/filas |
| Interrupciones importando | PASS | Hijos propios Environment.Exit(61) después de fila, antes y después de commit; otro proceso reintenta sin duplicar; integridad posterior |
| Fallos SQLite | PASS | Importación en solo lectura no confirma ni altera catálogo. Suites previas: bloqueo/timeout, SQLITE_FULL real por límite de páginas ficticias, rollback, log fallido, bases corruptas/ajenas/ausentes |
| Backup/restore | PASS | Snapshot y restauración real a destino nuevo conservan productos, ProductId, import_rows y venta histórica; integridad completa |
| 1.000 ventas y recuperación anterior | PASS | 1.000 ventas/2.000 líneas, sumas, UUID/fingerprints completos, restauración y procesos nuevos, sin duplicación de reintentos |
| UI de importación | PASS | Preview no escribe; No conserva base vacía; Sí muestra confirmación solo tras Apply; advertencias visibles |
| UI Productos | PASS | Lista/búsqueda, crear, validar precio, editar, desactivar/reactivar, detalle e identidad; reabrir conserva catálogo |
| Navegación | PASS | F6 abre Productos desde Ventas y vuelve; F1/F2/F3/F4/F12 anteriores y bloqueo de edición/cierre en guardado continúan cubiertos |
| Geometría | PASS parcial | Productos 1366×768 y 800×600; columnas desplazables en ventana menor. Ventas anterior 1366×768/1024×768/800×600; capturas propias de 0.3 e integración |
| Conservación | PASS | D/conservacion_pre_documentos.json: 324 previos y 70 de copias recuperables, cero cambios; verificación final separa únicamente anexo de continuidad preservando prefijo |
| Original Excel | PASS | SHA256 original/copia idéntico antes y después; origen nunca modificado |
| Energía/disco físico/VFS | NO VERIFICADO | Terminar un hijo no reproduce corte de energía, pérdida del disco ni fsync defectuoso |
| Excel arbitrario | NO VERIFICADO | Lector de subconjunto controlado, no certificación de todos los XLSX, fechas, formatos, fórmulas o exportadores |
| Escalado, periféricos y jornada real | NO VERIFICADO | No se certifican DPI variados, lector físico, Lenovo, uso prolongado ni aceptación de Don Marco |

La relectura del perfil comercial es una comprobación no destructiva de preparación, no una suite de pruebas con sus productos. No se creó ninguna venta en ese perfil. Los archivos, backups y capturas de CatalogTests/CatalogUiTests son ficticios y están separados de DatosPrivados/CatalogoMarco.

## Incidencias y correcciones conservadas

1. **Baseline UI original bloqueado:** D/baseline_ui_timeout.json y Alfa02_SalesUiTests.txt. Se verificó ruta del SalesUiTests.exe recién creado bajo la copia única y se terminó solo ese proceso propio. Diagnóstico posterior con detección de acceso cruzado reveló continuación en ThreadPool después del diálogo de búsqueda; hubo también excepción interna de pintura de DataGridView. No fue evidencia de pérdida SQLite.
2. **Runner corregido:** D/ui_thread_error.txt conserva la excepción de acceso a SearchProduct desde otro hilo. Application.Run real mantiene el contexto; configuración de render se ejecuta antes de crear ventanas. Primer intento con configuración tardía falló y se conserva. No se corrigió ocultando excepciones: la detección entre hilos permanece activada.
3. **Confirmación del baseline con fuente anterior:** D/LegacyUiBaseline.txt (43 PASS, exit 0) compila fuentes 0.2 preservadas y las mismas aserciones bajo runner corregido. D/Alfa01_ReliabilityTests_resultado.json y Alfa02_ReliabilityTests_resultado.json: 83 PASS cada una; D/AuditOriginal_resultado.json: 24 PASS usando binarios anteriores. Son verificaciones de los originales, no modificaciones a ellos.
4. **Supervisor inicial:** D/ReliabilityTests_v2_1_resultado.json tiene exitCode null por el objeto Start-Process; se clasifica NO VERIFICADO el exit de esa invocación, aunque imprimió 83. Se sustituyó por ProcessStartInfo/WaitForExit/ExitCode y salida drenada, verificando 0 en ejecuciones posteriores.
5. **Fixture XML defectuoso:** `Evidencias/Alfa03_Pruebas_20261114_021814_14147f928532462782bbd91d654d72e2`: falló al generar un URI como XName. Corregido el generador ficticio; no el archivo comercial. Suite se detuvo antes de las posteriores.
6. **Compilación de test UI:** `Alfa03/Builds/20261114_022413_ecd9958b03f141a9851f4fe9273a8f77`: faltaba using de dominio en CatalogUiTests. Se conservó log y corrigió antes de ejecutar.
7. **Ejecuciones completas previas:** 021835_9656804dde0740f3b5ce3c7866f981ae (83+43+57+24); 022124_cd21aecc808343739577639b68e78fd1 (mismo grupo); 022429_78365aa630b449a492043d48025958b5 (añade UI 18). F añade migración/hash de origen/GTIN y termina 232 principales PASS.

Los errores se corrigieron antes de preparar el catálogo real. No se reclasificaron salidas fallidas históricas como PASS. Permanecen pendientes protección eléctrica/almacenamiento físico, respaldos externos y cancelación segura de pendientes: no se implementaron módulos adicionales para resolverlos por inercia.
