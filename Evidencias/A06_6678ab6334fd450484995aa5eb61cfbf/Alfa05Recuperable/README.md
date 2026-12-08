# DONDE MONIN ALFA 0.5 — caja y turnos de laboratorio

Inicio: `IniciarLaboratorio.cmd`. Ejecutable: `Entrega/0.5.0-laboratorio/DondeMonin.Alfa05.exe`, versión 0.5.0.0. Mantener dentro del proyecto completo. Perfil independiente `Alfa05/Perfiles/Ficticio`, sin copiar bases históricas ni catálogo comercial. Framework 4.8.1 y winsqlite3 x86 existentes; funcionamiento local sin servicios externos.

## Simular una jornada

1. Abrir Corte desde la barra común. Registrar food truck ficticio, operador y fondo inicial; pulsar Abrir turno y confirmar. Solo un turno abierto por perfil.
2. Volver a Ventas mediante F1. Agregar productos con los atajos existentes. F12 abre la confirmación de pagos simulados del turno activo.
3. Indicar efectivo aplicado, tarjeta y/o transferencia. Deben sumar el total. Efectivo recibido debe cubrir el efectivo aplicado; el cambio es recibido menos efectivo aplicado. Sin efectivo aplicado, recibido debe ser cero. Confirmar explícitamente. Cancelar conserva el borrador sin registrar venta.
4. En Corte, registrar entradas/salidas ficticias con importe y motivo. Consultar para refrescar el saldo; el efectivo esperado usa fondo + efectivo aplicado + entradas − salidas, no el recibido antes de cambio.
5. Ingresar efectivo contado y Cerrar turno. La diferencia no modifica ventas. Seleccionar un turno del historial muestra sus medios de pago y diferencia. Un cierre confirmado es inmutable; solo el reintento del mismo comando durable devuelve el resultado previo.
6. Reportes incluye ventas y pestaña Cortes por fecha de cierre Chile. CSV sigue exportando ventas, no cortes. IVA conserva sus fórmulas, desconocidos separados y advertencias.

Sin turno, la aplicación ofrece continuar explícitamente en modo legado: venta sin asignación de turno ni información de pago. Es compatibilidad de laboratorio, no una política comercial aprobada. No se inventan pagos de ventas anteriores ni se modifica su UUID.

## Recuperación

Ante una venta incierta, F12 reintenta el mismo UUID, turno y pagos del pendiente. No crear otra venta ni borrar `pendiente.json`. El cierre del turno se rechaza mientras exista una venta pagada pendiente sin resolver.

Ante una operación de caja incierta, Corte congela los datos y ofrece Reintentar pendiente; se conservan después de reiniciar en `caja-pendiente.json`. No registrar la misma entrada/salida como otra operación. Las ventas nuevas se detienen mientras exista ese comando pendiente; una venta ya pendiente conserva su reintento. Archivos ilegibles deben conservarse para diagnóstico, sin borrarlos para desbloquear.

Respaldar usa la API SQLite consistente y verifica integridad, incluidos pagos y cortes. Es copia local en el mismo disco: no reemplaza un respaldo independiente. Los backups incluyen operaciones confirmadas de SQLite, no solicitudes pendientes en archivos; conservar el perfil original para reconciliarlas. Restaurar.ps1 crea un perfil nuevo y nunca reemplaza uno existente. No abrir una base ALFA 0.5 con ejecutables antiguos para escribir en ella.

## Scripts

Desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa05\Scripts\Ejecutar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa05\Scripts\Probar.ps1
```

La suite genera otro build y perfiles ficticios únicos; no sustituye la entrega. Instrucciones, migración, resultados y límites en `Documentacion/ALFA05_ENTREGA_Y_PRUEBAS.md`. Continuidad en `Documentacion/CONTINUIDAD_ALFA05.md`.

Inventario operativo y Configuración siguen pendientes de ALFA 0.6/0.7. No hay comunicación remota ni outbox implementada. El diseño futuro está en `Documentacion/ALFA08_DISENO_SINCRONIZACION_DIFERIDA_R1.md`.

**Solo laboratorio: no apto para producción, ventas reales, cobros bancarios ni documentos tributarios.**
