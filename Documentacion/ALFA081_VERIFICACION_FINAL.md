# ALFA 0.8.1 — anexo de cierre

16/11/2026. Complementa la entrega sin sustituir informes anteriores.

Se cotejaron los inputs C# del build final con las fuentes actuales y los cuatro ejecutables entregados con sus binarios de build: sin diferencias, versión del POS0.8.1.0. Todos los scripts PowerShell parsearon sin errores; Maintenance existe en la ruta corregida de restauración. No se modificó C# después de la regresión de795+11 ni del driver54.

Después de la integración95PASS se amplió el finally de la conexión Python para cerrar SQLite también si falla uno de sus PRAGMA de inicialización. Verificación focalizada: fallo de PRAGMA inyectado con cierre comprobado y conexión real/integrity_check del central existente, ambas PASS/exit0. Evidencia conexion_error_cierre.json en la auditoría. No cambia contrato ni procesamiento de eventos; se registra aparte y no se suma a las95 comprobaciones.

La sintaxis de JavaScript y de todos los Python se verificó con herramientas existentes; WebCrypto PBKDF2 coincide con Python usando datos aleatorios solo por pipe, sin imprimir ni persistir credenciales. No sustituye una prueba de navegador ni macOS. Los procesos de simulación/servicio/UI lanzados para pruebas se cerraron; no se dejó servidor publicado o en segundo plano.

Git local nuevo y manifiestos finales: la evidencia de auditoría registra el commit efectivo, archivos seleccionados, comparación byte por byte de blobs contra snapshot.sha256, estado limpio/sin remotos y hashes relativos de fuentes/API/panel/binarios. Los nombres de archivos/extensiones excluidos no prueban por sí solos ausencia absoluta de información sensible; la selección evita datos/perfiles/backups y se revisó el contenido añadido para no incorporar secretos operativos. Fixtures heredados conservan ejemplos ficticios explícitos.

Alcance de conservación: el manifiesto inicial PowerShell enumeró 1.026 archivos sin incluir el directorio oculto .git de Alfa08/Versionado. Todos los archivos de ese manifiesto conservan sus hashes y no aparecieron archivos nuevos en el mismo alcance. Los 158 archivos de metadatos Git detectados por el enumerador Python pertenecen a ese .git oculto; no son archivos nuevos creados en esta fase ni tienen hash inicial para comparación. Se verificó el repositorio anterior por separado con Git sin locks opcionales: commit8c26ecdf9412cb24c744412558adebded1fb8d8e, working tree limpio y cero remotos. No afirmar cotejo byte por byte de metadatos ocultos sin una línea base.

Las cifras de pruebas corresponden a ejecuciones específicas con salida/exit code; no se suman reejecuciones intermedias ni hijos como nuevos escenarios independientes. Continúan todas las limitaciones de laboratorio y la prohibición de producción/despliegue.
