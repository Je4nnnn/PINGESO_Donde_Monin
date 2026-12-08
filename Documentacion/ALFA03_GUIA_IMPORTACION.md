# ALFA 0.3 — ejecución e importación

Solo laboratorio. Los registros comerciales importados son una fotografía histórica; el cobro es simulado y no emite documentos ni descuenta stock. Mantener el proyecto completo en disco local, con el Framework 4.8.1 existente. No mover el exe aislado ni instalar dependencias por iniciativa propia.

## Abrir

- **Catálogo histórico ya cargado:** doble clic en `Alfa03/IniciarCatalogoMarco.cmd`.
- **Entorno ficticio independiente:** doble clic en `Alfa03/IniciarLaboratorio.cmd`.
- Ejecutable exacto: `C:\Users\Yvn\Desktop\DondeMonin_Analisis\Alfa03\Entrega\0.3.0-laboratorio\DondeMonin.Alfa03.exe` junto a su config. La ruta de ejecución se resuelve desde la raíz copiada, no está fijada en el programa.

Para un perfil nuevo vacío y probar personalmente la importación:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa03\Scripts\Ejecutar.ps1 -Perfil DemoImportacion
```

Solo `Ficticio` recibe los tres productos de demostración al crearse. Otros perfiles nuevos comienzan vacíos. Nunca se usan Alfa01/Alfa02. Reabrir un nombre existente conserva sus datos; no vuelve a inicializarlo.

## Importar una copia

1. En el perfil nuevo, abrir **PRODUCTOS (F6)** y **Importar Excel (F8)**.
2. Elegir `Alfa03/DatosPrivados/exportacion_catalogo_original.xlsx` (copia local verificada). Se puede seleccionar el original del escritorio: igualmente solo se lee, pero se recomienda la copia para evaluación.
3. Revisar resumen, filas y panel de advertencias. Para este libro: 82 productos, 0 errores críticos, 101 advertencias descritas en el informe. No todas las advertencias significan producto inválido.
4. La política indica insertar nuevos y conservar existentes. Revisar diferencias potenciales; no se ofrece sobrescritura automática de una edición manual.
5. Presionar Confirmar importación y responder Sí deliberadamente; No es la opción predeterminada. Esperar confirmación del commit antes de cerrar.
6. Volver a Productos, buscar códigos/descripciones y revisar departamento, tipo, estado y fotografía histórica.
7. Repetir el mismo archivo debe indicar que ya fue importado: cero nuevos, sin duplicados. Si cambia el archivo desde preview, se rechaza y debe prepararse otra vista previa.

Con errores críticos se deshabilita importar y no se guarda una parte del catálogo. No corregir el Excel original: si hace falta preparar otro formato, usar otra copia, verificar códigos y documentar diferencias. Celdas numéricas para códigos se rechazan; convertir a texto después de perder ceros/precisión no recupera mágicamente el original.

## Administrar y vender en laboratorio

- Productos: buscar código/descripción; Nuevo/Ctrl+N crea, Guardar/Ctrl+S confirma. Código y ProductId de un producto guardado son inmutables; no hay eliminación física.
- Precio de venta es entero CLP positivo. Costo/mayoreo son opcionales; vacío significa desconocido, cero presente no significa vender gratis. Tipo se consulta, no se inventa una conversión; departamento puede elegirse o escribirse deliberadamente al guardar.
- Para desactivar/reactivar cambiar Activo y Guardar. Activo no indica stock disponible. Los Insumos permanecen clasificados como en el origen.
- Volver a Ventas/Esc. Ingresar código y Enter, F3 buscar, F4 modificar cantidad y Enter aplicar; Supr quita la línea seleccionada; F12 confirma una venta **simulada**.
- Nuevos agregados consultan precio actual. Un ticket ya agregado conserva su cotización; para usar otro precio quitar/agregar la línea. Ventas confirmadas nunca cambian por editar catálogo.
- Si una venta falla o queda pendiente, no crear otra ni borrar JSON/journals. Puede haber commit sin respuesta. Reintentar la misma solicitud conserva UUID e idempotencia. Un producto desactivado durante un borrador puede requerir revisión en Productos antes de reintentar; cancelación formal de pendientes sigue pendiente de diseño.
- Respaldar desde Ventas crea snapshot SQLite y manifiesto que incluyen catálogo, lotes y ventas confirmadas; no el borrador/pendiente todavía no confirmada. El respaldo local no cubre pérdida de todo el disco.

Restauración a un nombre de perfil nuevo:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa03\Scripts\Restaurar.ps1 -Respaldo RUTA_DEL_BACKUP -PerfilNuevo RestauradaDemo
```

Un destino existente se rechaza. No abrir esquema v2 con versiones viejas ni restaurar sobre bases manuales históricas.

## Prueba manual prioritaria

En DemoImportacion, completar importación y comprobar los 82 productos/departamentos; editar un precio y descripción; desactivar y comprobar que no se agrega; reactivar; agregar varios productos y verificar el ticket; confirmar una venta simulada. Cerrar y reabrir **el mismo perfil**, comprobar catálogo, UUID y total. Editar otra vez el producto y consultar la venta previa: conserva su precio/descripción originales. Reimportar el Excel: no pisa la edición manual. Registrar lo observado como evidencia nueva, no como aprobación comercial.

Con Don Marco evaluar legibilidad a su resolución/escalado, teclado y lector físico, claridad de la confirmación incierta, preferencia de líneas repetidas y la clasificación/uso real de Insumos. No hacer cobros comerciales ni inferir disponibilidad de las existencias exportadas.
