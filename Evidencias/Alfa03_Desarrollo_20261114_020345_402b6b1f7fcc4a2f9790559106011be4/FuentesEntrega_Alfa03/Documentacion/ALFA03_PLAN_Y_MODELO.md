# ALFA 0.3 — plan, modelo y política de importación

14/11/2026. Desarrollo aislado en Alfa03; C#/WinForms x86 y runtime existente. No reutilizar Go. Prioridad: transacciones, snapshots de ventas, UUID y recuperación. No producción.

Protección inicial en Evidencias/Alfa03_Desarrollo_20261114_020345_402b6b1f7fcc4a2f9790559106011be4: manifiesto de archivos anteriores y copias Recuperable/Alfa01 y Recuperable/Alfa02 con fuentes y builds. Bases anteriores solo se leen para hash; no se abren con SQLite ni se migran. Regresiones de ambas versiones se ejecutan en destinos ficticios nuevos antes de programar.

Excel localizado inequívocamente en C:/Users/Yvn/Desktop/exportacion catalogo.xlsx. Copia privada local en Alfa03/DatosPrivados; no distribuir esa carpeta ni perfiles con catálogo real. Original no se modifica. Toda lectura/validación comercial se hace localmente, sin subir archivos o contenidos a servicios.

## Esquema v2

Se conserva products(code TEXT PRIMARY KEY, name, price) para continuidad del adaptador y snapshots de ventas. Se añade product_details, relación 1:1 con products: ProductId UUID único inmutable, código TEXT único sin distinción ASCII de mayúsculas, costo/mayoreo opcionales enteros, DepartamentoId, TipoVenta, Activo, fechas UTC y revisión para concurrencia optimista. departments conserva nombres exactos importados, sin crear categorías inferidas. schema_migrations registra v1→v2 dentro de BEGIN IMMEDIATE/COMMIT. La migración de una base anterior solo está permitida dentro de perfiles Alfa03/copias ficticias, nunca en originales.

import_batches registra hash de contenido, nombre del archivo, fecha, filas/nuevos/existentes y política; import_rows guarda cada fila fuente y existencias/mínimo/máximo textuales junto al ProductId, como fotografía histórica. No hay stock operativo ni descuento. Importación completa atómica: un error crítico revierte productos, departamentos, lote y metadatos. No se borran productos ni se modifican sales/sale_lines históricos. Backup incluye ambas partes del catálogo y trazabilidad.

## Política segura

Importador XLSX original de alcance acotado usando ZIP/XML del Framework, sin Excel ni paquetes externos. Examina todas las hojas, encabezados exactos, celdas string/número, duplicados, límites y errores; rechaza fórmulas, relaciones externas, formatos numéricos ambiguos para códigos y estructuras malformadas. Límites de tamaño/filas/XML protegen el proceso. Códigos se conservan como texto; celdas de código numéricas se rechazan para evitar pérdida previa de ceros/precisión. El archivo local analizado usa texto.

Precios CLP textuales: $1.500→1500 por patrón explícito de miles; no double ni heurísticas de cultura. Números XLSX se aceptan solo como enteros decimales exactos dentro de límites. Venta >0; costo/mayoreo opcionales pueden ser 0 y no habilitan otro precio de venta. '-' en stock significa desconocido, nunca cero. Se conservan los textos originales de stock y se emiten advertencias.

Solo se insertan códigos nuevos. Los existentes se clasifican iguales o potencialmente modificados; nunca se sobrescriben, incluso si fueron editados manualmente. Reimportar mismo hash es no-op verificable. Vista previa informa nuevos/existentes/cambios/errores antes de confirmación explícita predeterminada No. Si cambia el archivo desde la vista previa, se rechaza. Cada operación revalida dentro de la transacción para tolerar concurrencia.

Ventas usa un adaptador del mismo SaleStore, no otra base ni mecanismo de cobro. Comprueba existencia/actividad en la transacción; un reintento de UUID ya confirmado se reconcilia primero aunque el producto haya cambiado después. Precio/descripción de cada línea quedan como snapshot. Los productos del ticket ya agregado conservan su cotización; nuevas adiciones consultan el catálogo vigente. Desactivar un producto no borra su historial. Insumos no se excluye ni adquiere reglas inventadas.

## Puertas incrementales

1. Protección y regresiones originales.
2. Modelo/migración/importador y pruebas ficticias, antes de leer el catálogo con la implementación definitiva.
3. Productos integrado y catálogo vivo en Ventas, sin nuevos módulos.
4. Regresiones originales sobre código evolucionado más nuevas pruebas de v2, importación, snapshots, fallos y restore.
5. Solo después de pasar: preparar perfil comercial histórico independiente con copia Excel. No generar ventas automatizadas con datos comerciales. Mostrar advertencias y origen histórico. Volver al perfil Ficticio conserva ambos entornos.

No se implementan packs, compras, inventario operativo, IVA nuevo, pagos ni conexiones. Compatibilidad amplia XLSX, DPI/hardware y uso comercial prolongado siguen pendientes; no afirmar que el lector soporta cualquier planilla Excel.
