# ALFA 0.3 — componentes y migraciones

14/11/2026. La versión anterior no se reemplazó: desarrollo en Alfa03 y entrega ejecutable 0.3.0.0. C#/WinForms x86, Framework 4.8.1 y SQLite del SO existente. No instalaciones, nuevo proveedor, servicios o conexiones.

## Archivos principales

| Archivo en Alfa03 | Cambio frente a la copia de ALFA 0.2 |
|---|---|
| src/Domain/Sale.cs | Sin cambios: límites, cálculos, snapshots y fingerprint |
| src/Application/Checkout.cs | Sin cambios: UUID, journal previo, confirmación tras commit y archivo de pendiente |
| src/Application/DraftTicket.cs | Sin cambios: borrador validado mediante dominio |
| src/Infrastructure/Profile.cs | Sin cambios: exclusión de perfil, rutas, journal y log de mejor esfuerzo |
| src/Persistence/Sqlite.cs | Bind de NULL y consulta de tipo NULL, necesarios para precios/departamento opcionales; durabilidad y ABI conservadas |
| src/Persistence/SaleStore.cs | Migración v1→v2, catálogo activo SQLite y CommitLive; conserva transacción encabezado/líneas y reconciliación UUID antes de validar catálogo actual |
| src/Persistence/ProfileData.cs | Inicialización con o sin tres productos ficticios; marcador de laboratorio 0.3; perfiles viejos no se regeneran |
| src/Persistence/CatalogSchema.cs | Migración versionada transaccional, restricciones y triggers de identidad/no eliminación |
| src/Catalog/ProductCatalog.cs | Entidades, administración, revisión optimista, departamentos e integración CatalogSalesStore |
| src/Catalog/XlsxImport.cs | Lector ZIP/XML limitado, conversión CLP, preview, validación y Apply atómico/idempotente |
| src/Recovery/SqliteBackup.cs | Mismo Backup API; manifiesto admite y verifica esquema real 1/2; restore nuevo e integridad |
| src/UI/Program.cs | Navegación Productos F6, catálogo vigente al agregar/buscar, perfil Alfa03; cobro sigue simulado |
| src/UI/ProductSearchForm.cs | Búsqueda reutilizada, namespace/títulos de laboratorio para catálogo importado |
| src/UI/ProductsForm.cs | Lista/búsqueda, crear/editar, activar/desactivar, detalle histórico e importación |
| src/UI/ImportPreviewForm.cs | Preview por fila, advertencias, errores y confirmación explícita antes de escribir |
| src/Version.cs | 0.3.0.0 / 0.3.0-alpha-laboratorio |
| tools/CatalogTools.cs | Análisis local y preparación explícita de perfil nuevo; diagnósticos agregados |
| tests/CatalogTests.cs, CatalogUiTests.cs | Escenarios nuevos de catálogo y UI con fixtures exclusivamente ficticios |
| tests/LegacyUiEntry.cs, SalesUiTests.cs | Runner real Application.Run y bootstrap de fuente copiada; aserciones 0.2 conservadas |
| Scripts, README y lanzadores | Build/pruebas nuevos, inicio por perfil y restauración a destino nuevo |

Todos estos son archivos de la copia Alfa03. Ninguna fuente de Alfa01/Alfa02 se modificó. Namespace técnico Alfa01/Alfa02 en servicios conservados no indica acceso a sus perfiles. ReliabilityTests y AuditRecoveryTests se mantienen como suites copiadas; fixtures gráficos históricos permiten distinguir regresión anterior de la UI nueva.

## Migración v1→v2

Aplicada por CatalogSchema.Ensure dentro de BEGIN IMMEDIATE/COMMIT, con rollback de DDL, registros y user_version ante error. Se prueba tanto un fallo antes del commit como una migración exitosa de una base v1 ficticia con venta previa, cuyo fingerprint se conserva.

- `products` conserva código TEXT, descripción/name y precio de venta/price, evitando reescribir el formato histórico de ventas.
- `product_details` añade ProductId UUID PK, código UNIQUE NOCASE y FK a products, costo/mayoreo INTEGER opcionales, departamento FK opcional, tipo de venta, activo 0/1, fechas UTC y revisión >0. Triggers bloquean cambios de ID/código/fecha de creación y eliminación física. La edición usa revisión esperada para rechazar sobrescritura concurrente.
- `departments` mantiene nombre único exacto; la importación no normaliza empanadas ni crea nombres inferidos. Una edición manual puede elegir/escribir un nombre deliberadamente; no crea un departamento General por defecto.
- `schema_migrations` registra versión 2 y fecha UTC. user_version pasa de 1 a 2 en la misma transacción.
- `import_batches` conserva lote/hash único/nombre/fecha/cantidades/política. `import_rows` enlaza cada fila con ProductId, fingerprint de origen y stock/mínimo/máximo textuales históricos. No se interpreta como inventario operativo.

Las bases anteriores quedan en sus carpetas y no se migran. El ejecutable solo acepta nombres de perfil dentro de Alfa03/Perfiles. Ficticio se crea con tres productos; otros nombres nuevos se crean vacíos. Un esquema desconocido se rechaza; no hay downgrade. No abrir v2 con versiones antiguas.

## Ventas, catálogo e historial

La UI consulta productos activos de tipo UNIDAD al agregar/buscar; ese es el único tipo que el dominio de cantidades enteras tiene validado. Otros tipos se conservarían y advertirían sin inventar una conversión. El archivo real contiene exclusivamente UNIDAD. Insumos no tiene un filtro especial.

CatalogSalesStore usa el mismo SaleStore y base. CommitLive valida existencia/activo/tipo **dentro** de la transacción, después de reconciliar UUID ya confirmado. Una venta nueva no puede confirmar un producto inexistente o inactivo. Un reintento de una venta confirmada sigue funcionando aunque el producto cambie o se desactive después.

Las líneas conservan código, descripción, precio unitario, cantidad e importe usados al agregarlas; cambiar el catálogo no recalcula tickets ya agregados ni ventas históricas. Para usar un precio nuevo en un borrador, quitar y volver a agregar esa línea. No hay descuento de stock, precio automático de mayoreo ni regla de packs/IVA nueva.

Si se desactiva una línea mientras sigue en un borrador, la validación transaccional puede rechazar el intento y conservar su solicitud pendiente. No editar/borrar pendiente.json. Evaluar la operación en Productos y reintentar la misma identidad; cancelación explícita de pendientes no se añadió en este incremento y debe diseñarse antes de producción.

## Protección y recuperación

324 archivos anteriores se verificaron sin cambios antes de anexar continuidad. Copias recuperables de 70 archivos en `Evidencias/Alfa03_Desarrollo_20261114_020345_402b6b1f7fcc4a2f9790559106011be4/Recuperable`, con manifiesto relativo. Incluyen fuentes/tests/scripts/tools/config y builds ejecutables de 0.1/0.2. Las bases manuales originales permanecen en su lugar con hashes controlados; no se copiaron archivos activos como si fueran backups SQLite.

La única modificación histórica final es un anexo a Documentacion/CONTINUIDAD_CODEX.md; se conserva copia anterior y se verifica su prefijo byte por byte. Los documentos nuevos de ALFA03 son aditivos. El original Excel queda intacto. No hubo interacción nueva con Eleventa.

No se implementaron inventario, compras, packs, facturación, pagos, impuestos definitivos, sincronización ni panel Mac. No se certifica producción por pasar estas pruebas.
