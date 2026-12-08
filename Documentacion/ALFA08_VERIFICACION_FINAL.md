# ALFA 0.8 — anexo de cierre verificable

16/11/2026. Complementa entrega y continuidad sin sobrescribirlas.

Git local: primer snapshot 9e4b015c854c3802b71bc3a0b966aecb645a5b63, seguido de ba29d5de92f2f7fd09d6b5eb930545076bf7aaf4 con `.gitattributes * -text`. Esta regla conserva bytes y evita que la configuración global de finales de línea cambie los hashes al recuperar fuentes. Se cotejaron 82 archivos seleccionados del commit con `snapshot.sha256` recuperando cada blob desde Git: PASS, exit 0. Sin remotos y working tree limpio en esa verificación. Cambios posteriores de documentación/scripts se conservan en otro commit; su ID queda en la evidencia final, sin autorreferenciar el manifiesto.

Panel: sintaxis del JavaScript embebido verificada con Node existente, exit 0. Derivación PBKDF2-SHA256/WebCrypto de la página comparada con Python usando clave aleatoria solo por pipe: coincide, exit 0, sin imprimir/persistir la clave ni el token. Esto verifica el algoritmo de login, no sustituye prueba de navegador ni Safari/macOS físico.

La suite final de integración permanece en 50 PASS, exit 0; estos cuatro controles de cierre se registran aparte, no se suman como nuevas ventas ni escenarios comerciales. El smoke independiente y el de tres perfiles del POS tienen exit 0; la consola de servicio no queda ejecutándose tras las pruebas.

El manifiesto original del build, heredado de 0.7, incluía src/tests/Maintenance pero no todas las herramientas adicionales. Se amplió el script futuro para incluir todos los `.cs` de tools. Los hashes complementarios de cierre incluyen también SyncLab.cs y los archivos Python/documentos/scripts. No se cambió el C# entregado después de su regresión ni se reemplazó el manifiesto original.

Pendientes continúan explícitos: navegación humana/macOS, entorno remoto HTTPS/PostgreSQL, custodia persistente, sincronización de operaciones distintas de ventas e inbox descendente. No existe declaración de producción ni autorización de despliegue.
