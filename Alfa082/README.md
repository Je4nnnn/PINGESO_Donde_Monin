# DONDE MONIN — ALFA 0.8.2: corrección de apertura de caja

Versión independiente de laboratorio. ALFA 0.8.1 y los dos laboratorios afectados se conservan sin modificar. No producción, datos comerciales, Eleventa ni internet.

La causa fue un campo visual predeterminado LAB-01 que no se actualizaba al local vinculado FoodTruck01. El servicio rechazaba correctamente ese origen, pero la UI ya había guardado el journal y mostraba un pendiente genérico. 0.8.2 consulta el vínculo real, muestra el local como solo lectura y hace prevalidación antes del journal. La protección transaccional de origen sigue activa.

## Validación manual sobre una copia preparada

Se preparó **C_6da7eef48830487ca8a5469eeffd8e6a** desde el laboratorio afectado de las 23:12, mediante lectura SQLite y verificación de hashes del origen. Esta copia conserva el pendiente original `ebdd1ac3-35d8-49a1-abef-1c0ecac0b197`; no se hicieron ventas adicionales ni se archivó su solicitud en esa copia preparada. Las pruebas de recuperación se ejecutaron en otras copias. El original continúa intacto, con su evidencia.

Desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa082\Scripts\IniciarFoodTruck.ps1 -Laboratorio C_6da7eef48830487ca8a5469eeffd8e6a -Local FoodTruck01
```

1. Abrir Corte y pulsar Consultar. El campo debe mostrar **FoodTruck01**, no editable. El historial inicial está cerrado. El estado explica que la solicitud antigua tiene origen incompatible.
2. Revisar el UUID y pulsar **Archivar solicitud no aplicada**. Confirmar solo si se desea recuperar ESTA COPIA. El servicio comprueba bajo transacción que no exista turno, comando, pago, movimiento, cierre, evento ni venta pendiente vinculada a ese UUID.
3. El archivo se conserva como `caja-no-aplicada-UUID-UUID.json`, junto con registro inmutable y auditoría. No se borra ni se cambia el contenido de la solicitud; ese UUID queda impedido de ejecución. Si existe cualquier efecto o no puede comprobarse, el archivo se rechaza y todo permanece pendiente.
4. Pulsar Abrir turno con fondo 0 y operador ficticio; confirmar Sí una vez. Debe aparecer un turno **abierto**, fondo 0, UUID nuevo, movimientos/cierre habilitados y apertura deshabilitada. Consultar de nuevo.
5. Registrar una venta ficticia con pago, consultar su turno, cerrar con el esperado y comprobar diferencia 0. Reiniciar el POS y consultar el historial.

Archivar una solicitud imposible no equivale a reintentarla con otro origen. Una apertura válida cuyo commit quedó incierto mantiene su UUID y usa Reintentar pendiente; **no** se ofrece archivarla como no aplicada. Nunca editar JSON/SQLite para cambiar LAB-01 o eliminar el pendiente.

Para comprobar sincronización de la copia, opcionalmente en otra consola:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa082\Scripts\IniciarIntegracion.ps1 -Laboratorio C_6da7eef48830487ca8a5469eeffd8e6a -Puerto 18081
```

Clave de laboratorio nueva y oculta; panel `http://127.0.0.1:18081`. El puerto 18081 evita interferir con un servidor 0.8.1 que el usuario mantenga abierto. La copia tiene central nuevo, sin copiar credenciales, y outbox reencolada SOLO en la copia. Se reenvía la historia confirmada con UUID originales y deduplicación; el pendiente no aplicado nunca se convierte en evento financiero. No apuntar copias a centrales ajenos ni operarlas como instalaciones comerciales.

## Crear otra copia y repetir pruebas

Con los POS y servidor del origen cerrados manualmente por el usuario, sin terminar procesos ajenos desde el agente:

```powershell
python -B .\Alfa082\Integracion\copiar_incidente.py I_20261116_231215_21ec5d30b1ae4b3082f10b906f49613d
```

Lee únicamente laboratorios generados dentro de Alfa081/Laboratorios, rechaza perfiles con usuarios/credenciales, exige identidades válidas, abre la base ro y utiliza SQLite backup hacia carpeta NUEVA de Alfa082. Copia solo journals permitidos y marcador, no Logs ni central anterior. Verifica hashes y conjunto de archivos antes/después. Si el origen está ocupado o cambia, no confirma la copia; conserva el intento para diagnóstico, nunca borra el origen. Cerrar todos los procesos del origen es precondición, no se promete una captura atómica de tres equipos activos.

Prueba automatizada del recorrido real (abre ventanas propias y confirma sus diálogos sobre datos ficticios nuevos):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa082\Scripts\ProbarAperturaUI.ps1
```

Fixture C# → formulario real/Corte/diálogo real/Sí → venta/pago/cierre → respuesta perdida y reinicio/reintento → API local/reenvío/deduplicación. Todo se conserva en un laboratorio U_UUID. No toca las copias preparadas ni los originales. No es aprobación humana ni prueba de energía física.

Regresión completa: `Alfa082/Scripts/Probar.ps1`. Integración de tres locales: `Alfa082/Scripts/ProbarSincronizacion.ps1`. Ambas generan evidencias nuevas; recompilar no reemplaza entrega automáticamente. `IniciarLaboratorio.cmd` abre Ficticio independiente, sin vínculo/sync implícitos.

Entrega: `Alfa082/Entrega/0.8.2-laboratorio/DondeMonin.Alfa082.exe`, configs, herramientas y CashOpenPath.exe para recorrido. API de prueba en Integracion. Usar la raíz completa copiada del proyecto; no instalar dependencias ni modificar políticas. Mantiene Framework 4.8.1/x86/winsqlite3/Python existentes. La sincronización tiene el alcance y limitaciones de 0.8.1; no añade módulos ni despliegue.

Ver [informe del incidente](../Documentacion/ALFA082_DIAGNOSTICO_Y_CORRECCION.md) y [continuidad](../Documentacion/CONTINUIDAD_ALFA082.md).
