# Revisión de requisitos y decisiones: locales actuales y expansión

Fuente: instrucción expresa del equipo del 17/11/2026, posterior a la entrega ALFA 0.8.3. Este anexo actualiza el alcance vigente de `07_REQUERIMIENTOS.md`, `REQUERIMIENTOS_FUNCIONALES.md`, `MATRIZ_DECISIONES.md`, `09_ARQUITECTURA_PROPUESTA.md` y las continuidades anteriores, sin reescribir sus evidencias. Las menciones históricas a tres locales no constituyen confirmación de tres establecimientos operativos actuales. Tampoco se modifica AGENTS.md: su referencia histórica a tres POS se interpreta con esta aclaración expresa del usuario.

## Confirmado por el equipo

| ID | Requisito vigente | Alcance |
|---|---|---|
| LOC-01 | Dos food trucks operativos actualmente | Tercer food truck corresponde a expansión futura. No se han confirmado aquí sus nombres comerciales, códigos definitivos ni asignación a equipos físicos. |
| LOC-02 | Conservar los tres food trucks ficticios existentes | FoodTruck01/02/03 siguen siendo fixtures de laboratorio; no eliminar, renombrar ni desactivar sus registros para aparentar la situación comercial. |
| LOC-03 | Cantidad variable de locales registrados | Sin límite funcional fijo de tres; un alta futura no debe requerir cambiar lógica comercial, listas de códigos en el programa ni recompilar el POS. Capacidad técnica máxima se medirá posteriormente. |
| LOC-04 | Panel limitado al registro autorizado de locales | Mostrar solo registrados dentro del alcance administrativo autorizado; distinguir activos/inactivos y situación de sincronización. Un local futuro no registrado no debe aparecer como desconectado ni reducir la completitud del consolidado. |
| LOC-05 | Conservar independencia offline | SQLite, inventario, caja, turnos e identidad por local; outbox y ventas históricas intactas. El alta de otro local no afecta el cobro de los existentes. |
| LOC-06 | En esta revisión, solo documentación y guía | No implementar registro dinámico, otra versión, nuevos estados, migraciones ni cambios del panel. No modificar datos o laboratorios anteriores. |

## Decisiones de arquitectura para una implementación posterior

Dirección adoptada para satisfacer LOC-03/04, todavía NO implementada: registro central de locales con UUID estable, código único y nombre visible; estado de negocio activo/inactivo independiente de sus instalaciones. Una instalación posee identidad y credencial propias vinculadas a su local, con permisos explícitos. Las etiquetas visuales no sustituyen la identidad durable. La cardinalidad proviene del registro autorizado, no de constantes FoodTruck01/02/03. Los fixtures conservan sus tres identidades.

Separar dos dimensiones: (1) actividad del establecimiento; (2) sincronización conocida: sin primera recepción, pendientes conocidos, al día según última recepción, desactualizado o error/conflicto. Revocar una credencial es una acción de seguridad y no equivale a inactivar un establecimiento. Sin conexión reciente no demuestra local inactivo; pendientes cero no demuestra ausencia de ventas offline nuevas.

Definir el conjunto de locales incluidos antes de agregar y mostrarlo con fecha de recepción. Verificar completitud contra ese conjunto registrado, no contra el número tres. Un cuarto local no registrado no cuenta como faltante. Un local registrado pendiente de primera sincronización debe advertirse si pertenece al alcance seleccionado. Conservar ventas históricas de locales inactivos y permitir identificarlas sin mezclarlas o borrarlas. La política predeterminada de inclusión de inactivos en totales queda pendiente de validación: ninguna decisión silenciosa se implementa en este anexo.

El alta futura debe ser un flujo administrativo autorizado de registro/enrolamiento, asignación de instalación y configuración del POS, con auditoría e idempotencia; no un cambio de código ni clonado de UUID/credenciales. Inactivación no borra historia, stock, caja o eventos pendientes. Reactivación, traslados/reemplazo de equipo y recepción tardía requieren políticas explícitas antes de programarse. No se introducen cambios remotos de inventario/precios por este requisito.

## Estado real de ALFA 0.8.3 revisado en solo lectura

| Evidencia de código | Límite actual |
|---|---|
| `Alfa083/Integracion/lab.py`: LABELS, provision, worker y comandos de credenciales | Lista fija de tres instalaciones de laboratorio; sin alta dinámica de locales de negocio. |
| `Alfa083/Integracion/monthly_vat.py`: validación de truck y sync_complete | Solo acepta los tres nombres; consolidado general espera tres, o uno para filtro individual. No representa un conjunto configurable de dos. |
| `Alfa083/Integracion/panel.html`: selector de local | Opciones fijas de tres. Filtrar uno por vez no equivale a consolidar exactamente dos registrados. |
| `Alfa083/Scripts/IniciarFoodTruck.ps1`: ValidateSet | Solo inicia los tres perfiles previstos por la simulación. |
| `credentials.active`, revocación y enrolamiento en API | Estado de credencial; no es un registro activo/inactivo de establecimiento. |

Conclusión: IVA y sincronización de laboratorio siguen disponibles según entrega anterior, pero LOC-03/04 no están satisfechos por el ejecutable actual. No se afirma que dos locales registrados o una cuarta alta funcionen. No borrar FoodTruck03, editar SQLite, revocar su token ni cambiar constantes para intentar aprobar esa prueba. Se registra como brecha funcional pendiente, sin nueva fase de implementación autorizada.

Última entrega: build `20261117_005302_975dc1f44d564c699a2d8d39d568857f`; Git seleccionado `Alfa083/Versionado`, commit `d15728ef7ea22be598f4baaf28356dc278e0180a`, limpio y sin remotos al revisar. Los 853/95/18/9 PASS son resultados históricos documentados, no nuevas ejecuciones de esta revisión. No se recompiló ni repitió regresión por un cambio exclusivamente documental.

## Pendiente de validar con Don Marco

- Nombres/códigos definitivos de los dos locales y correspondencia con equipos; no asumir que la numeración ficticia identifica locales reales.
- Quién puede registrar, inactivar/reactivar o autorizar nuevas instalaciones; alcance por usuario.
- Inclusión predeterminada de inactivos en reportes históricos; tratamiento visible de operaciones tardías y de un local registrado que aún no opera.
- Umbral de antigüedad útil con conectividad ocasional, vocabulario de estados y comportamiento esperado de las alertas.
- Comprensión de IVA conocido/parcial, hipótesis, reserva e impuesto definitivo; porcentaje de reserva y antecedentes tributarios siguen sin validación real.
- Usabilidad en el equipo habitual, Brave y prueba real en Mac. No confirmar compatibilidad por diseño o DOM simulado.

La existencia actual de dos locales y la necesidad de cardinalidad variable están confirmadas por el equipo. Las políticas detalladas anteriores no se presentan como aprobadas por Don Marco. Guía concreta: `ALFA083_GUIA_VALIDACION_MANUAL_REVISION_20261117.md`.
