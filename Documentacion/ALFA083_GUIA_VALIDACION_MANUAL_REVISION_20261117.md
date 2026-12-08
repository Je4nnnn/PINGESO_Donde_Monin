# Guía de validación manual de ALFA 0.8.3 — revisión 17/11/2026

Preparada, no ejecutada en esta revisión. No acredita aceptación de Don Marco. Mantener el ejecutable y todos los laboratorios previos intactos. Esta guía complementa el manual entregado y corrige la expectativa de que el programa actual ya admite un número variable de locales.

## Preparación para una futura sesión manual

Usar únicamente un laboratorio NUEVO y ficticio; no iniciar sesiones sobre los laboratorios históricos indicados en documentos anteriores, porque la sesión renueva credenciales y el worker escribe confirmaciones. Ejecutar desde la raíz del proyecto en PowerShell normal, sin elevación:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\ProbarIVAMensual.ps1
```

Este script existente crea un laboratorio nuevo `M_<identificador>` y evidencias nuevas, sin recompilar ni modificar los anteriores. Esperar exit 0; si falla, conservar su salida y detener el recorrido. Anotar el nombre impreso después de LABORATORIO; usar solo ese nombre en los comandos siguientes, sustituyendo `NOMBRE_NUEVO` (no una ruta ni un nombre histórico):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\IniciarFoodTruck.ps1 -Laboratorio NOMBRE_NUEVO -Local FoodTruck01
```

El fixture genera ventas con fecha Chile de la ejecución: FoodTruck01 $15.000 sin clasificar; FoodTruck02 $11.900 afecta ficticia; FoodTruck03 $1.190 exenta ficticia + $2.380 no afecta ficticia. Consolidado recibido: $30.470, IVA conocido $1.900, desconocidas $15.000, hipótesis $2.395. Son ejemplos técnicos, no tratamientos tributarios aprobados para productos reales. Si se cruza de día/mes, registrar fechas y consultar rango explícito.

## Pruebas locales y comprensión

| ID | Acción manual | Resultado esperado |
|---|---|---|
| VM-01 | En FoodTruck01 abrir IVA (F9), elegir Hoy; luego Mes actual | En este laboratorio nuevo, ambos incluyen la venta ficticia $15.000. Mostrar fecha y alcance local, no consolidado. IVA conocido «Sin determinar», pendientes de clasificar $15.000 e hipótesis separada $2.395. |
| VM-02 | Mes anterior y rango personalizado de un día sin ventas; volver al día del fixture | Período vacío no inventa ventas ni determina un impuesto definitivo de $0. Al volver reaparece el importe correspondiente. Fechas inicial/final deben coincidir con lo pedido. |
| VM-03 | Pedir a Don Marco explicar con sus palabras cada cifra, antes de darle la explicación | Debe distinguir venta bruta, IVA conocido, reserva orientativa, compras sin validar e impuesto definitivo no determinado. Preguntar «¿Estos $2.395 ya se deben pagar?»; respuesta esperada: es solo hipótesis de ventas sin clasificar. Registrar confusiones y cambios de texto propuestos, sin atribuir aprobación automática. |
| VM-04 | Abrir «Ver detalle del cálculo» y volver al resumen | Detalle coherente con ventas confirmadas. Hipótesis nunca sumada al IVA conocido; desconocida no convertida en exenta. No editar clasificación para hacer desaparecer la advertencia de la primera venta. |
| VM-05 | Exportar resumen CSV del mes | Archivo nuevo con fecha de generación, período, alcance y advertencias; hipótesis separada, crédito/pago no determinados. Revisar localmente, sin compartir credenciales ni información comercial. |
| VM-06 | En FoodTruck02 del MISMO laboratorio nuevo abrir IVA Hoy | Venta afecta ficticia $11.900 e IVA contenido conocido $1.900. Reserva es orientativa según política local, no impuesto definitivo; crédito y pago siguen no determinados. Cerrar la ventana de prueba antes de continuar si no se necesita. |

Para VM-06 usar el mismo comando de inicio, con `-Local FoodTruck02`. No cambiar régimen ni políticas de las versiones anteriores. A resolución pequeña comprobar scroll, contraste, seis tarjetas y selectores accesibles. Registrar si Don Marco encuentra el detalle sin ayuda.

## Venta offline y actualización del panel después de recibirla

1. Mantener cerrado el servidor central de este laboratorio nuevo. En FoodTruck01 consultar Corte; abrir un turno ficticio con fondo $0 si no existe uno abierto, confirmar una sola vez y verificar que figure abierto. Si aparece CAJA PENDIENTE o error, detener y registrar UUID técnico sin reintentar como operación nueva.
2. En Ventas elegir TEST-C, cuyo precio de catálogo ficticio es $1.000 en el fixture, cantidad 15. Verificar total $15.000 antes de confirmar; registrar una sola venta ficticia, pago simulado coherente. No modificar precios ni clasificaciones para forzar el resultado. Anotar el UUID del comprobante técnico si está disponible y la hora.
3. Volver a IVA Hoy/Mes actual: si ambas ventas están en ese período, total local $30.000, desconocidas $30.000 e hipótesis $4.790 (dos ventas redondeadas), IVA conocido sin determinar. Si la fecha cambió, usar rango que incluya ambas y dejarlo registrado. Esto comprueba actualización local sin conexión.
4. En otra consola normal iniciar la sesión central del laboratorio NUEVO:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa083\Scripts\IniciarIntegracion.ps1 -Laboratorio NOMBRE_NUEVO
```

5. Ingresar y repetir una contraseña administrativa ficticia propia de 20–128 caracteres cuando la consola la pida sin eco. No ponerla en comandos, capturas, logs o esta guía. Abrir Brave en `http://127.0.0.1:18080` e ingresar esa contraseña. Mantener la consola abierta; el worker envía pendientes cada pocos segundos. La sesión administrativa vence: si pierde autorización, iniciar sesión según procedimiento existente; no quitar autenticación.
6. Seleccionar FoodTruck01 y el período que incluye las ventas. Pulsar Actualizar. Tras recepción, comprobar $30.000 recibidos y la hipótesis $4.790, sin duplicación. Si el worker ya envió antes de abrir el navegador, no afirmar haber visto la transición; registrar que solo se verificó el resultado recibido.
7. Para observar la transición sin alterar laboratorios previos: dejar panel visible con su cifra recibida; terminar SOLO la consola central propia con Ctrl+C, realizar otra venta ficticia de importe anotado en el POS abierto, volver a iniciar esa misma sesión NUEVA y autenticarse otra vez. Antes de recuperar el servidor, el panel debe advertir fallo de consulta y no presentar cifras antiguas como vigentes. Después de recepción/Actualizar, debe aumentar exactamente por esa venta, conservando desconocidas e hipótesis separadas. No detener servicios ajenos ni tocar firewall.
8. Para comprobar el refresco automático, con sesión autorizada y panel visible confirmar otra venta ficticia anotada mientras worker y servidor funcionan. Esperar la siguiente consulta de unos 30 segundos, además del envío, y comprobar incremento exacto sin pulsar Actualizar. No exigir una latencia de tiempo real. Si falla, registrar hora/estado de recepción para distinguir transporte de consulta visual.
9. Elegir Todos: con una sola venta adicional de $15.000 sobre el fixture, total esperado $45.470 e IVA conocido $1.900; sin clasificar $30.000, hipótesis $4.790. Sumar por separado cualquier venta adicional de los pasos 7/8. Es un consolidado de TRES locales ficticios; no denominarlo consolidado de los dos locales comerciales actuales. Revisar última recepción, pendientes conocidos y advertencias. Aun «al día» solo describe la última información recibida.
10. Cerrar turno ficticio conciliando el saldo esperado mostrado con los pagos registrados; no tomar ventas antiguas sin turno del fixture como recaudación del turno nuevo. Cerrar y reabrir POS de este laboratorio nuevo; comprobar persistencia de Reportes/IVA. Cerrar sesión web, verificar limpieza de cifras y terminar la consola central propia.

## Dos locales registrados y ampliación: prueba bloqueada por diseño actual

No se puede completar con ALFA 0.8.3 sin implementar el registro dinámico: API, selector y scripts fijan tres locales y el total espera tres. Filtrar uno, desconectar el tercero o revocar su credencial no demuestra funcionamiento con exactamente dos registrados. No borrar FoodTruck03 ni editar SQLite/constantes. Mantener este punto como NO IMPLEMENTADO; no marcarlo PASS por sumar manualmente dos filas.

Criterios de aceptación para una futura implementación autorizada, no pasos ejecutables hoy:

| ID | Escenario futuro | Aceptación requerida |
|---|---|---|
| LOC-M1 | Registrar solo dos locales ficticios | Selector/lista solo esos dos; total concilia ambos; inexistente tercero no cuenta como pendiente. |
| LOC-M2 | Uno de los dos no ha enviado | Visible como registrado, con estado de sincronización pendiente/desactualizado; total recibido identificado como incompleto. No inferir que está inactivo. |
| LOC-M3 | Inactivar un establecimiento | Distinguir estado de negocio de sincronización/credenciales; conservar historia. Inclusión de históricos según política antes validada con Don Marco y alcance visible. |
| LOC-M4 | Registrar otro y después un cuarto | Alta autorizada por configuración/enrolamiento, sin cambiar código o recompilar POS, UUID/credenciales propios, no duplicar ni modificar ventas previas. Mostrar pendiente de primera recepción. |

## Registro de resultados

Crear una hoja NUEVA dentro de `Evidencias`, con identificador de sesión, fecha, versión/build, laboratorio nuevo, resolución/navegador, ID de prueba, esperado, observado y estado PASS/FAIL/NO VERIFICADO/NO IMPLEMENTADO. No registrar contraseñas ni datos reales. Las pruebas de esta guía parten NO VERIFICADO; LOC-M1–M4 están NO IMPLEMENTADO por revisión de código. Anotar las respuestas de comprensión de Don Marco solo con su autorización, sin datos tributarios personales. Un PASS automático anterior no sustituye esta sesión manual.

Detener ante pérdida/duplicación, IVA definitivo inventado, apertura pendiente, excepción o exposición de credenciales. Conservar evidencias sin reparar bases manualmente. Esta validación no habilita producción ni despliegue remoto. Fuentes y estado de requisitos: `REQUISITOS_LOCALES_REVISION_20261117.md`; alcance tributario sin cambios: `ALFA083_IVA_Y_COMPRAS.md`.
