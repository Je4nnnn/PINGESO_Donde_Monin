# ALFA 0.3 — resultado de importación local

14/11/2026. **Laboratorio, ventas simuladas.** Preparación autorizada por la instrucción de cargar una copia después de validar el importador. No se hizo una venta automatizada con datos comerciales ni se simuló una aprobación presencial del cliente.

Perfil independiente: `Alfa03/Perfiles/CatalogoMarco`. Base: `alfa01.sqlite`, esquema v2. No comparte SQLite, pendientes ni logs con Ficticio, Alfa01 o Alfa02.

| Resultado | Cantidad |
|---|---:|
| Registros del Excel | 82 |
| Productos nuevos importados | 82 |
| Existentes antes de importar | 0 |
| Productos rechazados | 0 |
| Errores críticos | 0 |
| Departamentos | 7 |
| Advertencias | 101 |
| Ventas en el perfil al entregar | 0 |

Advertencias: 82 de mayoreo cero, 18 valores históricos desconocidos (existencia/mínimo/máximo de seis filas) y un identificador largo no GTIN válido por su longitud. No se eliminaron ni corrigieron registros por esas advertencias. Existencia cero no desactiva automáticamente productos; tampoco certifica disponibilidad de los demás. Insumos permanece intacto.

Política aplicada **INSERT_NEW_SKIP_EXISTING_V1**: insertar solo códigos nuevos; nunca sobrescribir los existentes. El SHA256 del Excel es único por lote. Repetir exactamente el archivo devuelve cero nuevos; un archivo distinto clasifica los existentes iguales/potencialmente modificados y los omite, incluso después de una edición manual. Los registros omitidos conservan estado, ID, fecha de creación y precios actuales. Las filas fuente guardan referencias de lote y los valores históricos sin operar inventario.

La preparación local usó CatalogTools con destino nuevo y fuente validada; esa invocación explícita implementa la preparación pedida. El flujo interactivo exige vista previa y confirmación Sí/No predeterminada No antes de Apply. No hay importación silenciosa al arrancar.

Se reabrió el perfil desde otro proceso, ejecutó integridad SQLite, comparó todos los campos importables con la copia XLSX y verificó 82 productos, siete departamentos, cero nuevos/cambios detectados y cero ventas. **PASS, salida 0**. No se ensayó restauración destructiva sobre ese perfil: las restauraciones se prueban solo con datos ficticios.

## Informes y trazabilidad privados

- `Alfa03/Perfiles/CatalogoMarco/informe-importacion-privado.txt`: lista completa de códigos/descripciones/departamentos importados y advertencias. Exclusivamente local; no es un log de diagnóstico ni un archivo para publicación.
- `Alfa03/Perfiles/CatalogoMarco/origen-historico.txt`: hash y resumen de origen.
- Tablas `import_batches` e `import_rows`: fecha UTC, nombre/hash del archivo, cantidades, política, fila/hoja y datos históricos de existencia/mínimo/máximo.
- `Evidencias/Alfa03_Desarrollo_20261114_020345_402b6b1f7fcc4a2f9790559106011be4/preparacion_catalogo_resultado.json` y `perfil_catalogo_verificado_resultado.json`: exit 0; sus textos asociados contienen solo agregados de diagnóstico.

El original del escritorio y la copia conservan el SHA256 `222763B97F4EA6711324589BE7290A7F0AE602E511E517DD28EF4FAC849E1D3D`. No se modificaron Eleventa ni sus archivos internos.

Para evaluar desde cero el flujo de selección/preview/confirmación, abrir otro perfil con nombre nuevo, por ejemplo `DemoImportacion`, según ALFA03_GUIA_IMPORTACION.md. El perfil CatalogoMarco ya está cargado: reimportarlo será un no-op, no 82 duplicados.
