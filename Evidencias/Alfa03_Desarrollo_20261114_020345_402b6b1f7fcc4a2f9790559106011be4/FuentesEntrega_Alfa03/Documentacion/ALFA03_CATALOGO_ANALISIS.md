# ALFA 0.3 — análisis y validación del catálogo

14/11/2026. Información comercial mantenida exclusivamente en el entorno local autorizado. No publicar DatosPrivados, perfiles, respaldos ni informes detallados sin revisión. Este informe contiene agregados, no el listado completo ni sus precios.

## Identificación del original

Se enumeraron los archivos del escritorio con nombres relacionados a exportación/catálogo. Hubo un único candidato: `C:\Users\Yvn\Desktop\exportacion catalogo.xlsx`, 10.692 bytes. No hubo selección entre originales ambiguos. SHA256 comprobado antes y después del trabajo:

`222763B97F4EA6711324589BE7290A7F0AE602E511E517DD28EF4FAC849E1D3D`

Copia de trabajo: `Alfa03/DatosPrivados/exportacion_catalogo_original.xlsx`, con el mismo hash. El original solo se abrió para lectura; no se automatizó Excel ni se accedió a Eleventa. La copia privada conserva los metadatos del libro: no se certifica ausencia de información identificable para una eventual transferencia.

## Libro y registros

Una hoja, Sheet1: 83 filas no vacías, un encabezado y **82 productos**. Se examinaron todas las filas y columnas de esa hoja; no hay otras hojas en workbook.xml. Los diez encabezados coinciden con el encargo: Código, Producto, P. Costo, P. Venta, P. Mayoreo, Departamento, Existencia, Inv. Mínimo, Inv. Máximo y Tipo de Venta.

| Validación | Resultado local |
|---|---|
| Códigos únicos | 82; duplicados 0, vacíos 0 |
| Filas completas duplicadas | 0 |
| Descripciones vacías | 0 |
| Campos textuales/celdas vacías | 0 celdas vacías entre las diez columnas; el guion histórico no se interpreta como valor conocido |
| Precios de venta inválidos/cero | 0; los 82 cumplen entero CLP positivo y límites del dominio |
| Costo/mayoreo | Los 82 registros se convierten explícitamente; mayoreo 0 en los 82 |
| Departamentos | 7, preservados con escritura original |
| Tipo de Venta | UNIDAD en 82 registros |
| Existencia cero | 19 |
| Existencia negativa numérica | 0 |
| Existencia desconocida '-' | 6; además mínimo y máximo desconocidos en esas seis filas |
| Fórmulas | 0 |

Los conteos informados de 82 productos, siete departamentos, códigos únicos y 19 existencias cero **coinciden** con el archivo local. Se agregan dos observaciones relevantes que no estaban en el resumen previo: seis existencias desconocidas y mayoreo cero en todo el archivo. El barrido inicial por prefijo '-' parecía identificar seis negativos; la conversión comprobada distingue el guion solitario y confirma **cero negativos numéricos**. No se usan esos datos como stock actual.

| Departamento original | Productos |
|---|---:|
| Bebidas | 48 |
| Cabritas | 2 |
| empanadas | 1 |
| Helados | 1 |
| Insumos | 24 |
| Jugos Naturales | 5 |
| Mote con Huesillos | 1 |

Insumos conserva sus 24 registros y su clasificación; no se excluye del catálogo ni recibe restricciones de venta inventadas. Activo en este laboratorio significa habilitación lógica de catálogo para simulación, **no disponibilidad comercial actual**.

## Códigos y conversión monetaria

Los códigos del archivo son cadenas XLSX compartidas, no celdas numéricas. Todos son dígitos, con longitudes: 2 (10), 3 (24), 11 (1), 12 (6), 13 (41). El archivo actual no contiene códigos con ceros iniciales; su conservación se comprueba adicionalmente con fixtures de hasta 35 dígitos. Se almacenan con bind_text en columnas TEXT; no pasan por Int64, decimal o double.

Los códigos cortos son identificadores internos, no se exige que sean códigos de barras. Los 47 códigos de longitud 12/13 pasan checksum GTIN. El identificador de 11 dígitos no pertenece a las longitudes GTIN admitidas: se advierte y conserva literalmente; no se rellena, corrige ni transforma en otro código. Esa advertencia no invalida su uso como identificador de producto.

Precios textuales `$1.500` se convierten a **1500** mediante patrón explícito de miles y entero de 64 bits, independiente de la cultura del equipo. El lector acepta precios numéricos XLSX solo si son enteros exactos; rechaza fracciones, exponentes y formatos ambiguos. `$1,500` y `$1.50` se rechazan en vez de adivinar. No usa punto flotante. Mayoreo cero se conserva como dato opcional presente y nunca sustituye PrecioVentaCLP.

## Evidencias locales

- `Alfa03/DatosPrivados/analisis_catalogo_validado.txt`: informe privado del lector definitivo, 82 filas válidas, 0 errores críticos, 101 advertencias por fila/columna.
- `Alfa03/DatosPrivados/analisis_inicial_resumen.json`: conteos preliminares; el prefijo negativo se corrige según lo explicado arriba. La lectura estructurada privada de trabajo no es un log de aplicación ni se distribuye.
- `Evidencias/Alfa03_Desarrollo_20261114_020345_402b6b1f7fcc4a2f9790559106011be4/origen_excel.json`: ruta, tamaño y hashes original/copia.
- Mismo directorio, `analisis_catalogo_resultado.json`: exit 0 del análisis con el importador implementado. Los diagnósticos no vuelcan nombres/precios del catálogo completo.

No se verificó cuándo se tomó realmente la fotografía comercial ni si refleja las existencias o precios vigentes hoy. Eso requiere confirmación de Don Marco. No hay validación tributaria, de packs, ingredientes o disponibilidad implícita.
