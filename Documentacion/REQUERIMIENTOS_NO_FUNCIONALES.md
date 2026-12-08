# Requerimientos no funcionales

| ID | Condición propuesta | Verificación necesaria | Estado |
|---|---|---|---|
| DM-N01 | No depender de red ni otro POS para venta local | Desconectar red, confirmar, reiniciar y conciliar | Exigido U, no implementado durablemente |
| DM-N02 | Bajo consumo y arranque rápido en hardware antiguo | Medir readiness, RAM y latencia con catálogo/carga representativa | B propone <3s/<100 MiB, no aprobado ni demostrado |
| DM-N03 | Durabilidad transaccional y recuperación | Corte antes/después de commit, disco lleno, reinicio | Pendiente |
| DM-N04 | Teclado, legibilidad, contraste y escalado | Operador completa tarea en pantalla/resolución real, foco y errores | Pendiente; 800x600 es objetivo a revisar |
| DM-N05 | Acceso autenticado y autorización por local | Pruebas de denegación en servicio y UI; revocación y auditoría | Propuesta |
| DM-N06 | TLS, secretos protegidos y mínimos datos | Revisión de transporte, almacenamiento y logs | Sin conexión implementada |
| DM-N07 | Restauración sin depender de sincronización | Restore aislado con integridad, conteos y reenvío idempotente | RPO/RTO/retención por validar |
| DM-N08 | Mantenibilidad y despliegue reproducible | Capas, migraciones, versiones, compilación limpia y rollback | Demo compila; arquitectura objetivo pendiente |
| DM-N09 | Conectividad intermitente y consumo acotado | ACK perdido, duplicados, desorden, backoff y lotes pequeños | Diseño sin prueba |
| DM-N10 | Datos atrasados explícitos | Fecha de último envío/recepción y antigüedad por punto | Propuesta |
| DM-N11 | Plataforma y periféricos compatibles | Matriz OS/runtime/x86/impresora/lector/cajón | Solo entorno actual y GUI parcial probados |
| DM-N12 | Privacidad y trazabilidad | Logs sin secretos/comerciales; exportación autorizada y revisión | Aplicado en esta inspección, producción pendiente |

No fijar métricas de disponibilidad, volumen, costo o retención sin carga, presupuesto y responsables. Antes de producción conectada, acordar Windows soportado y mantenimiento. No concluir seguridad del PC por Full Access ni por éxito de compilación.
