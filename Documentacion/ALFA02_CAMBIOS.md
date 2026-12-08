# DONDE MONIN ALFA 0.2 — cambios y entrega

Fecha: 14/11/2026. Versión ejecutable: 0.2.0.0 / 0.2.0-alpha-laboratorio. **Solo laboratorio, no apta para ventas comerciales.** Incremento limitado a Ventas.

## Pantalla entregada

Implementación original Windows Forms con barra superior compacta, acceso Ventas, entrada por código/cantidad, búsqueda por código o descripción, ticket central con número de línea más Código/Descripción/Precio/Cantidad/Importe, total CLP destacado y cobro simulado F12. Formato de presentación es-CL; no cambia cálculos ni contenido del fingerprint.

Se puede agregar con Enter/F2, seleccionar una línea y cambiar cantidad con F4/Enter, quitar con Supr cuando el ticket tiene foco, y vaciar con confirmación predeterminada No. F1/Ctrl+L vuelve al código; F3 abre búsqueda, flecha abajo pasa a resultados, Enter agrega y Esc cancela. Cada agregado conserva una línea independiente: no se impone una regla nueva de fusionar productos iguales.

Se mantienen historial de últimas 20 ventas, consulta automática al abrir, botón Recuperadas, pendiente durable/reintento, respaldo manual y logs. Recuperadas actualiza el historial, no restaura respaldos. El borrador previo al primer cobro permanece en memoria; cerrar con líneas sin intento de guardado solicita confirmación de descarte. Una pendiente durable no se puede editar/vaciar y sobrevive al cierre.

El trabajo de confirmación, respaldo y consulta del historial se ejecuta fuera del hilo de interfaz. Mientras hay almacenamiento en curso se bloquean doble cobro, edición y cierre. Los errores de historial conservan la lista anterior; un fallo de historial posterior al commit no convierte una venta guardada en una supuesta venta ausente. El mensaje de confirmación incierta orienta a reintentar el mismo UUID.

## Reutilización y refactorización acotada

Los siete archivos de servicios originales se copiaron sin modificar: Domain/Sale.cs, Application/Checkout.cs, Infrastructure/Profile.cs, Persistence/Sqlite.cs, SaleStore.cs, ProfileData.cs y Recovery/SqliteBackup.cs. Se conservan sus namespaces Alfa01 para demostrar identidad por hash. También permanecen idénticos los dos tests originales copiados, Maintenance.cs y App.config. La ventana anterior se conserva idéntica como fixture de pruebas.

Solo se añade `Alfa02/src/Application/DraftTicket.cs` para preparar cambios del carrito sobre una copia. Valida mediante SaleLine/SaleRequest y toma su Total; la interfaz no replica sumas ni límites. Un cambio inválido no deja un borrador parcialmente modificado. La identidad fija de preview vive únicamente en memoria para validar el borrador: nunca se envía al repositorio; Checkout crea el UUID durable real.

No hay segundo adaptador/proveedor de almacenamiento, nueva transacción, migración de esquema, framework nuevo o red. Se mantiene SQLite v1 y el nombre técnico alfa01.sqlite dentro de un perfil distinto. La nueva ventana está en DondeMonin.Alfa02.UI, conectada a los mismos ISaleStore/Checkout/IBackupService. No se reutiliza ningún recurso gráfico propietario.

## Protección de ALFA 0.1

Alfa01 y su base manual permanecen en su ubicación y sin cambios; no se ejecutó SQL contra bases anteriores. Antes de programar se hizo copia recuperable verificable de 35 archivos, incluido build original, y baseline original 83 PASS. La relación completa está en `ALFA02_PLAN_DESARROLLO.md` y los manifiestos del directorio de desarrollo.

Se verificaron 177 archivos previos sin cambios antes del anexo de continuidad. La única modificación histórica posterior permitida es un anexo al final de `Documentacion/CONTINUIDAD_CODEX.md`, con copia de sus bytes previos y comprobación de que se preservan como prefijo. Nuevos archivos, builds, perfiles de prueba y evidencias se agregaron con destinos propios. No se reemplazaron informes.

## Problemas detectados y resueltos

- El primer script de compilación compiló los ejecutables, pero falló al pasar una lista de strings por pipeline a Get-FileHash en PowerShell. Se corrigió usando -LiteralPath; build previo conservado.
- Las pruebas de error de historial accionaron un botón aún deshabilitado durante una transición asíncrona. Se corrigió la espera del harness para exigir que código e historial estén disponibles y que la consulta efectivamente se haya ejecutado. Se conservaron tres ejecuciones fallidas, sin reclasificarlas.
- La prueba de apertura en proceso nuevo detectó controles inicialmente habilitados antes de procesar Shown y la primera consulta. Se añadió estado de inicialización: las acciones se habilitan al completar ese ciclo. Se conserva la ejecución fallida y se verificó de nuevo la suite completa.
- No se reprodujeron fallos de atomicidad, idempotencia ni pérdida de ventas confirmadas. Los fallos intermedios de UI/harness no se confunden con una certificación general de persistencia.

## Iniciar y recuperar

**Doble clic en `Alfa02/IniciarLaboratorio.cmd`.** Usa la entrega verificada `Alfa02/Entrega/0.2.0-laboratorio/DondeMonin.Alfa02.exe` y su config. Mantener dentro del proyecto completo. Perfil predeterminado: `Alfa02/Perfiles/Laboratorio`, independiente de `Alfa01/Perfiles/Laboratorio`. La nueva aplicación acepta solo nombre de perfil, no una ruta hacia bases anteriores.

Para recompilar y abrir desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa02\Scripts\Ejecutar.ps1
```

Se requiere el runtime Framework 4.8.1 existente y SQLite del sistema; no se instaló nada ni se certificó compatibilidad en otro SO/hardware. `Alfa02/README.md` detalla uso, pruebas y restauración a perfil nuevo. Los respaldos se restauran con la herramienta preservada, sin reemplazar bases existentes.

## Pendientes y decisión

La pantalla y su integración están comprobadas en los escenarios automatizados de laboratorio documentados en ALFA02_PRUEBAS. Puede mostrarse a Don Marco **como demostración ficticia**. No se incorporaron otros módulos. Falta su evaluación de legibilidad, teclado, claridad de cobro/pendiente y flujo de atención, además de DPI, hardware destino, uso prolongado, recuperación operativa y respaldos independientes. Cortes eléctricos e I/O físico siguen sin verificar. No hay aceptación comercial, pagos, documentos tributarios, inventario, sincronización ni panel Mac.
