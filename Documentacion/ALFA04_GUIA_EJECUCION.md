# ALFA 0.4 — ejecución y pruebas manuales prioritarias

14/11/2026. Laboratorio solamente, sin ventas reales. No abrir Eleventa, Excel original ni bases manuales de otras alfas para estas pruebas. Los pasos siguientes son una guía reproducible; no representan una aceptación humana ya realizada.

## Iniciar

Ejecutable exacto:

`C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa04\Entrega\0.4.0-laboratorio\DondeMonin.Alfa04.exe`

Forma cómoda: doble clic en `Alfa04/IniciarLaboratorio.cmd`. Alternativas desde la raíz:

```powershell
& .\Alfa04\Entrega\0.4.0-laboratorio\DondeMonin.Alfa04.exe Ficticio
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\Ejecutar.ps1 -Perfil Ficticio
```

No requiere internet ni Excel instalado. Conservar el exe y su config dentro del proyecto. Runtime Framework 4.8.1 y winsqlite3 del Windows existente; no se instaló ni cambió el framework. Portabilidad/hardware de otro equipo no certificados. Una copia transferible exige auditoría propia de datos privados; no enviar todo el proyecto sin revisión.

Perfil independiente: `Alfa04/Perfiles/Ficticio/alfa01.sqlite`. En la entrega inicial se comprobaron **tres productos y cero ventas**. TEST-A $1190 (afecto demo), TEST-B $2380 (exento demo), TEST-C $1000 (sin clasificar). No representan disponibilidad ni tratamiento real. Conservar el perfil después de probar: no borrarlo para repetir. Otro nombre nuevo empieza vacío y no recibe clasificación demo. Si ya hay ventas manuales al repetir, comparar incrementos anotados en lugar de esperar totales desde cero.

## Recorrido con resultados esperados desde la entrega vacía

1. **Ventas/F1:** código TEST-A, cantidad 2, Enter. TEST-B, cantidad 1, Enter. Total **$4760**. Confirmar F12 como venta ficticia y anotar UUID; esperar «guardada».
2. **Reportes:** Hoy debe mostrar una venta, bruto $4760 y dos líneas. Detalle histórico: A precio $1190/cantidad 2/importe $2380; B precio $2380/cantidad 1. Mes debe incluir la misma operación. Seleccionar un día vacío: cero operaciones/$0. Volver a Hoy.
3. **IVA:** Hoy: bruto $4760; afecto $2380, neto $2000, IVA contenido $380, exento $2380, desconocido $0, reserva escenario $380. **Pagadero NO DETERMINADO.** Revisar y desplazar Supuestos para ver tasa, redondeo y reserva.
4. Dejar Reportes abierto, activar Ventas/F1, vender TEST-C × 1 por $1000. Reconsultar Hoy: dos ventas/bruto **$5760**. IVA conserva $380 identificado, pero muestra $1000 SIN CLASIFICAR y advertencia de estimación incompleta. Desconocido no debe aparecer como exento.
5. Productos/F6: modificar solo TEST-A a $1500; guardar y volver. Vender A × 1, confirmar. Reportes del día: tres ventas/bruto **$7260**; IVA identificado **$619** ($380+$239). La primera venta mantiene A a $1190, cantidad 2: no cambia por el catálogo actual. Por producto separa filas de A por precio histórico.
6. **CSV:** Consultar el período correcto y exportar a `Alfa04/Exportaciones` con un nombre nuevo. Debe contener cuatro líneas de detalle más encabezado en este recorrido. Revisar UUID, precios y cantidades con editor local; campos de texto pueden llevar apóstrofo protector. No sobrescribir CSV anterior ni elegir una carpeta fuera del proyecto. CSV no emite documento tributario.
7. Cerrar todas las consultas y el POS. Reabrir el **mismo perfil Ficticio**: los tres UUID, catálogo modificado, totales y snapshots IVA deben permanecer. Reconsultar fecha anotada si cambió el día del negocio.
8. Repetir búsquedas F3, cantidades F4, navegación Ventas/Productos/Reportes/IVA y cierre/reapertura a 1366×768 y 800×600. Comprobar teclado y legibilidad con Don Marco, incluso scroll de supuestos/tablas. La sesión humana/hardware real sigue pendiente aunque las pruebas automáticas pasen.
9. Si aparece un error de almacenamiento o confirmación incierta, **no crear otra venta**: anotar UUID/mensaje, conservar perfil/logs y reintentar la misma solicitud según el flujo existente. Si aparece excepción UI, detener ese escenario y conservar captura/tipo/pila si están disponibles. No borrar journals ni modificar la base.

Las ventanas administrativas no refrescan solas al vender: pulsar Hoy/Mes/Consultar. Cada tabla muestra hasta 500 filas, mientras resumen/CSV incluyen todo el resultado válido. Un error borra resultado de esa consulta y deshabilita CSV hasta recuperar una consulta completa.

## Respaldo y reproducción técnica

Usar Respaldar del principal tras terminar la operación pendiente. Respaldo local en el mismo disco no sustituye una copia independiente. Restaurar únicamente a perfil nuevo:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\Restaurar.ps1 -Respaldo "RUTA_DEL_PROYECTO\backup-....sqlite" -PerfilNuevo Restaurado04
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\Ejecutar.ps1 -Perfil Restaurado04
```

Sustituir el marcador por la ruta real del backup con su manifiesto. No usar como destino Ficticio ni un perfil histórico existente. La restauración conserva tasas/clasificaciones históricas; no prepara otra demo retrospectivamente.

Pruebas automáticas, solo bases ficticias nuevas:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\ProbarPrincipal.ps1 -Modo normal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\ProbarPrincipal.ps1 -Modo observed
```

Son procesos propios; el supervisor solo puede finalizar sus hijos creados para probar. No ejecutar el harness histórico fallido como aceptación. Ver `ALFA04_PRUEBAS.md` para incidencias preservadas y límites de evidencia.
