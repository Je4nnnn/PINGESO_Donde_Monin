# DONDE MONIN ALFA 0.3 — laboratorio

Productos + importador XLSX local + Ventas simuladas. **No apta para producción.** No requiere Microsoft Excel; usa ZIP/XML del Framework ya instalado y SQLite del SO. Mantener dentro del proyecto completo. Requisitos observados: Windows/runtime Framework 4.8.1/x86 con winsqlite3; no se certifica otro hardware o SO por compilar aquí.

Inicio directo:

- `IniciarCatalogoMarco.cmd`: perfil histórico preparado, 82 productos, siete departamentos, inicialmente cero ventas.
- `IniciarLaboratorio.cmd`: perfil Ficticio separado con tres productos de demostración.

Ejecutable: `Entrega/0.3.0-laboratorio/DondeMonin.Alfa03.exe`, argumento opcional nombre simple de perfil, nunca una ruta a bases anteriores. Datos en `Alfa03/Perfiles/NOMBRE/alfa01.sqlite`; el nombre técnico se conserva, esquema ahora v2. F6 abre Productos, F8 importa, Ctrl+N/Ctrl+S crea/guarda, Esc vuelve a Ventas. Atajos de Ventas preservados.

Para empezar vacío e importar personalmente:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa03\Scripts\Ejecutar.ps1 -Perfil DemoImportacion
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa03\Scripts\Probar.ps1
```

Los tests generan XLSX/bases ficticias en Evidencias. Nunca usan CatalogoMarco ni las bases anteriores. Compilar.ps1 crea un build nuevo; no reemplaza automáticamente Entrega sin verificación. Las herramientas y lanzadores no fijan rutas del equipo original.

Leer `Documentacion/ALFA03_GUIA_IMPORTACION.md`, `ALFA03_CATALOGO_ANALISIS.md`, `ALFA03_IMPORTACION_RESULTADOS.md`, `ALFA03_CAMBIOS_Y_MIGRACIONES.md`, `ALFA03_PRUEBAS.md` y `ALFA03_DECISIONES_PENDIENTES.md`.

**Privacidad local:** DatosPrivados contiene copia Excel y materiales de análisis comercial. CatalogoMarco, sus logs/respaldos y su informe detallado son privados. No publicar/transferir el proyecto completo sin selección y revisión. Los logs técnicos normales no vuelcan el catálogo ni sus precios.

**Reglas de laboratorio:** existencias del Excel son históricas; '-' significa desconocido, no cero. No se descuenta inventario. Mayoreo cero no significa venta gratis. Insumos no se excluye. Reimportar no sobrescribe existentes, ni siquiera editados manualmente. Los tickets agregados conservan cotización; nuevas adiciones consultan catálogo vigente. Confirmación de venta solo después del commit y archivo de pendiente; si falta respuesta, reintentar la misma UUID.

**Volver:** cerrar Alfa03 y usar los ejecutables anteriores preservados, manteniendo sus propios perfiles. Copias recuperables de fuentes/builds en `Evidencias/Alfa03_Desarrollo_20261114_020345_402b6b1f7fcc4a2f9790559106011be4/Recuperable`; manifiesto relativo recuperables_sha256.json. Bases manuales Alfa01/Alfa02 intactas en sus ubicaciones originales. No hacer downgrade de un perfil v2 ni sobrescribirlo con una restauración.
