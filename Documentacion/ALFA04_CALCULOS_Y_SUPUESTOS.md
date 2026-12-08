# ALFA 0.4 — cálculos y supuestos administrativos

14/11/2026. Implementación de laboratorio autorizada; no es una determinación tributaria. No se consultaron datos internos de Eleventa ni se clasificó el catálogo real. La documentación histórica se conserva.

## Fuente y tiempo

El reporte consulta `sales` y `sale_lines`, que solo se incorporan mediante el commit transaccional existente. No lee borradores ni journals como ventas; una solicitud pendiente que ya alcanzó commit sí aparece, una sola vez por UUID, aunque aún no se haya mostrado su recibo. Los importes, códigos, nombres, precios y cantidades proceden de snapshots históricos, nunca del precio vigente.

Se conserva `created_utc` en formato UTC roundtrip. La fecha de negocio es la conversión de **creación de la solicitud confirmada**, no una nueva fecha de commit ni el reloj local arbitrario del equipo. Una pendiente creada antes de medianoche pertenece a ese día cuando se confirma después. Esta decisión conserva el modelo anterior y requiere revisión con Don Marco. No se inventó un timestamp histórico de confirmación.

Zona explícita: `Pacific SA Standard Time`, Chile continental/Santiago, reglas disponibles en Windows. No se declara válida para Magallanes, Aysén, territorio insular ni locales cuya zona deba acordarse. La zona no se toma de la configuración local del equipo. Día: fecha local desde su inicio hasta el siguiente día; rango inclusivo de fechas. Mes: primer a último día calendario local. Consulta UTC amplia de ±15 h seguida de filtro local exacto; así no se convierten medianoches locales inexistentes o ambiguas durante DST. El historial del principal usa la misma zona. Pruebas específicas incluyen medianoche, cambio de mes, salto DST y dos instantes distintos de la hora repetida con offsets diferentes. Cambios futuros de reglas Windows requieren regresión.

## Clasificación y configuración

Extensión de esquema versionada por `report_migrations` v1, conservando `PRAGMA user_version=2` del catálogo/ventas. `tax_products` contiene únicamente asignaciones explícitas con evidencia. Al confirmar se copia tratamiento, tasa y evidencia a `sale_tax`, por UUID/posición y dentro de la **misma transacción** que venta/líneas. Reintentos recuperan el commit previo antes de volver a clasificar. No hay reclasificación de ventas históricas desde el catálogo.

Tratamientos: AFECTA, EXENTA y SIN_CLASIFICAR. Una línea sin snapshot previo es SIN_CLASIFICAR; desconocido jamás significa exento ni impuesto cero demostrado. Si hay importes desconocidos, el IVA mostrado es una estimación **incompleta del subconjunto clasificado**. Las categorías de cantidad de ventas pueden superponerse en tickets mixtos; la cantidad total cuenta UUID únicos.

`report_settings` es configuración persistida validable: fila única id=1; tasa `rate_bp` y factor de reserva `reserve_bp` enteros entre 0 y 10000, con CHECK y validación de lectura. Unidad: 100 puntos base = 1%. Regla de redondeo obligatoria `SALE_RATE_AWAY_FROM_ZERO`. Configuración inválida produce error, nunca un valor silencioso. No se añadió un editor tributario ni un procedimiento para alterar SQL comercial.

Valores iniciales **solo como supuestos de demo**: tasa 1900 puntos base (19%); reserva 10000 puntos base (100% del IVA contenido identificado). Estos valores no son validación normativa. La tasa se congela en cada nueva línea afectada al commit. La reserva es un escenario administrativo del reporte con configuración actual explícita; puede cambiar sin modificar ventas ni su IVA histórico. Históricos con otra tasa usan su snapshot, visible en detalle/CSV.

Solo al crear por primera vez `Alfa04/Perfiles/Ficticio`: TEST-A AFECTA y TEST-B EXENTA con evidencia `EJEMPLO_FICTICIO_NO_VALIDACION_TRIBUTARIA`. TEST-C, productos nuevos e importados carecen de asignación. Otro nombre de perfil comienza vacío. No se copió CatalogoMarco. El catálogo Excel no contiene evidencia tributaria suficiente; ni departamento ni precio ni tipo de venta determinan afectación. Si se interrumpe la preparación inicial, no se reclasifican retrospectivamente datos ni se sustituye la base.

## Fórmulas

Todo CLP es entero de 64 bits; la división utiliza `decimal`, nunca `double`. Operaciones acumuladas con comprobación de overflow. Para cada venta y grupo de tasa histórica:

```
IVA contenido = redondear(bruto afecto × tasa_bp / (10000 + tasa_bp))
Base neta imponible estimada = bruto afecto − IVA contenido
Bruto total = bruto afecto + bruto exento + bruto sin clasificar
IVA del período = suma de IVA redondeado por venta/grupo de tasa
Reserva administrativa = redondear(IVA del período × reserva_bp / 10000)
```

Redondear: al peso, `MidpointRounding.AwayFromZero`. No se redondea cada línea separadamente ni se calcula nuevamente un impuesto sobre el bruto agregado mensual. Dos líneas afectas de $3 en una venta a tasa 19% generan $1, mientras redondearlas individualmente daría $0: la suite verifica expresamente esa diferencia. La base neta excluye importes exentos y desconocidos.

Ejemplo ficticio: TEST-A $1190 × 2 y TEST-B $2380 × 1: bruto $4760, bruto afecto $2380, neto afecto $2000, IVA estimado $380, exento $2380, reserva de escenario $380. Añadir en otra venta TEST-C $1000: bruto del período $5760, desconocido $1000 e IVA identificado $380 **incompleto**. Una tercera venta de A a $1500 añade IVA $239: bruto acumulado $7260 e IVA $619; la primera mantiene precio $1190.

**Impuesto definitivo pagadero: NO DETERMINADO.** No se deduce de estas ventas. No existen compras/crédito fiscal, ajustes tributarios, declaraciones, documentos ni otros elementos necesarios validados. Reserva, IVA contenido e impuesto pagadero son conceptos separados.

## Decisiones pendientes con Don Marco y contador

- Zona y corte de día; tratamiento de pendientes confirmadas al día siguiente y eventual necesidad de hora de confirmación adicional.
- Afectación por producto, evidencia y responsable de mantenerla; comportamiento de productos de Insumos sin inventar permisos.
- Tasas, períodos de vigencia, documentos fuente y regla de redondeo por venta/grupo; tratamiento de cambios futuros.
- Porcentaje/base de reserva, utilidad de la estimación parcial y forma de mostrar advertencias.
- Reporte diario/mensual requerido, agrupaciones, uso del CSV y control de acceso administrativo (sin usuarios/permisos implementados).
- Compras/crédito fiscal/ajustes y obligaciones reales: fuera de esta alfa, no inferidos ni implementados.
