# Incidente de apertura FoodTruck01 — diagnóstico y ALFA 0.8.2

16–17/11/2026. Prioridad exclusiva: resolver apertura/recuperación de caja. No se alteraron bases originales, operaciones comerciales, Eleventa, servicios externos ni políticas del equipo. Las pruebas y copias permanecen dentro del proyecto.

## Hallazgo en solo lectura

Laboratorios localizados bajo Alfa081/Laboratorios:

| Laboratorio | UUID OPEN pendiente | Truck en journal | Local persistido | Turno activo / comando / evento de ese UUID |
|---|---|---|---|---|
| I_20261116_220039_6e82259c7f9a4b0fa93fc62ce80f2cb0 | 52352e9e-0715-4c97-966b-20830722cc39 | LAB-01 | FoodTruck01 | Ninguno |
| I_20261116_231215_21ec5d30b1ae4b3082f10b906f49613d | ebdd1ac3-35d8-49a1-abef-1c0ecac0b197 | LAB-01 | FoodTruck01 | Ninguno |

Ambos tienen fondo 0 en la solicitud, turno inicial cerrado y6ventas del fixture en FoodTruck01. La segunda incidencia no necesita ninguna venta adicional. No se inspeccionaron nombres de productos ni operadores libres para diagnosticarla. quick_check=ok, foreign_key_check sin incidencias; journal válido, fingerprint verificable en copia. Central no contiene el UUID pendiente. Las lecturas usaron URI SQLite mode=ro/query_only y snapshot de lectura; hashes antes/después del perfil sin cambios durante la consulta.

Logs originales: `caja_guardar System.InvalidOperationException hresult=-2146233079`. En el segundo caso: UTC2026-11-17T02:18:56.1309925Z, correspondiente a23:18:56 del16/11 en Chile. Los logs deliberadamente no guardan mensajes/payloads. Una sonda C# de solo lectura sobre la misma condición obtuvo exactamente:

> La caja debe usar el food truck vinculado al inventario de este perfil

Origen: `StockSchema.CheckTruck`, llamado por `CashService.Execute` antes del INSERT de apertura. No es un error de fondo 0 (permitido), clasificación/venta, mapeo del UUID, SQL constraint, HTTP, ACK ni corrupción. No hay evidencia de bloqueo SQLite como causa primaria. El rechazo se reproduce sin servidor ni ventas nuevas.

Evidencia de lectura: `Evidencias/A082Diag_20261116_232125_c58b40c01b6f4d0295af2f68ca1cc520/diagnostico_solo_lectura.json` y `excepcion_guard_solo_lectura.txt`. Solo etiquetas técnicas/contadores/identificadores necesarios; sin credenciales ni operadores exportados.

## Causa raíz y flujo

`Alfa081/src/UI/CashForm.cs` construye CashTruck con el literal LAB-01 y Reload solo consulta historial; nunca carga la identidad StockLocal/sync del perfil. El CLI selecciona correctamente la carpeta FoodTruck01, pero eso no modifica automáticamente el TextBox. LAB-01 no es un alias autorizado de FoodTruck01.

Secuencia al confirmar Sí una vez:

1. Begin construye CashCommand con Truck=LAB-01 y UUID nuevo.
2. Write guarda el journal durable ANTES de ejecutar el servicio.
3. Execute abre BEGIN IMMEDIATE, valida permisos y luego CheckTruck compara con el vínculo persistido FoodTruck01. Lanza InvalidOperationException antes de insertar turno/activo/comando/auditoría/outbox.
4. El catch revierte la transacción. UI conserva solicitud y muestra error genérico.
5. Reload sobrescribe el detalle visible con CAJA PENDIENTE y deshabilita nuevas aperturas. Reintentar reutiliza correctamente el mismo UUID/cuerpo, pero encuentra exactamente el mismo rechazo determinista.

Por tanto, el pendiente es real como archivo de intención, **pero no es una apertura aplicada ni un fallo transitorio**. La integridad del backend evitó asignar caja al local incorrecto. Desactivar esa protección, editar el journal o reinterpretar LAB-01 silenciosamente habría sido una corrección insegura.

## Por qué las pruebas anteriores no lo detectaron

- El driver de integración construía CashCommand con label FoodTruck01/02/03 explícito y utilizaba directamente CashService, no el formulario para abrir un turno nuevo después del corte inicial.
- CashUiTests usaba perfil sin local vinculado y rellenaba manualmente LAB-UI: caso válido de modo legado.
- StockUiTests vinculaba el inventario con la etiqueta predeterminada LAB-01, coincidente con CashForm; no representaba un perfil FoodTruck01 ya enlazado por la simulación.
- Los smokes de entrega solo abrían/cerraban ventanas, sin confirmar operaciones. Las95 comprobaciones probaron su alcance, no este recorrido manual. Los PASS anteriores se conservan, sin presentarlos como cobertura del caso ausente.

## Reproducción automatizada con interfaz real

`Alfa082/Diagnostico/Repro081.exe` fue compilado con las fuentes ORIGINALES0.8.1 y runner conservado en evidencia como CashOpenPath081_antes.txt. Un fixture adicional, sin tocar los afectados, quedó en `Alfa082/Laboratorios/B_f7123cb78e29458aad8e261976c67ae1`.

Application.Run/WinForms real, formulario principal visible, navegación Corte/Consultar, fondo 0, operador ficticio, diálogo MessageBox real y botón Sí pulsado una vez mediante mensajes exclusivamente a la ventana/botón del propio proceso/hilo verificados. No se sustituyó IUserPrompts por true. Resultado: defecto reproducido, journal pendiente, cero filas nuevas, reintento mismo UUID vuelve a rechazar. **9 comprobaciones de reproducción PASS/exit 0**: significan que se reprodujo el fallo esperado, no que0.8.1 funcione.

Captura real revisada: `B_f7123cb78e29458aad8e261976c67ae1/Resultado_apertura.png`, con LAB-01, turno inicial cerrado, botones deshabilitados y pendiente. La captura nativa PrintWindow de algunos diálogos resultó negra: se conserva pero NO se usa como evidencia visual válida. La confirmación real sí se verificó por ventana/clase/hilo/PID/IDYES del proceso propio. Las capturas WinForms del resultado son válidas y fueron inspeccionadas; no hay aprobación humana inventada.

## Corrección en carpeta independiente Alfa082

- View consulta identidad StockLocal/sync e historial en el mismo snapshot. Inconsistencia de etiquetas entre vínculos falla cerrada. CashTruck muestra el origen persistido, ReadOnly y sin tabulación editable cuando está vinculado; modo legado sin vínculo sigue explícito.
- Begin bloquea reentradas durante preparación, hace Preflight de permisos/origen ANTES del journal y vuelve a validar bajo la transacción del backend. No se cambiaron protecciones SQL ni reglas para permitir LAB-01 en FoodTruck01.
- El estado de una solicitud incompatible se distingue del resultado incierto/transitorio. No se reescribe UUID, hash, Truck ni contenido de un pendiente existente.
- Recuperación estrecha y explícita: solo OPEN de origen incompatible y ausencia de todo efecto. Bajo BEGIN IMMEDIATE se verifican turnos, comandos, activo, pagos, movimientos, cierres, outbox/UUID de turno y venta pendiente. Si cualquiera existe o no puede verificarse, no se archiva.
- Registro nuevo aditivo `cash_rejected_opens` con fingerprint/UTC/código e inmutabilidad; auditoría técnica en la misma transacción. Ese UUID queda no ejecutable. El journal se mueve, sin cambiar bytes, a caja-no-aplicada-UUID-UUID.json. No se borra una operación ni se hace pasar la solicitud por confirmada.
- Un fallo antes/después del commit del archivo conserva evidencia y permite reintentar la decisión de forma idempotente. Una apertura con efecto confirmado jamás se ofrece como no aplicada: se reconcilia por el MISMO UUID.

La migración aditiva solo se ejecuta en perfiles nuevos/copias dentro de Alfa082 al abrirlos con la versión nueva. Los originales 0.8.1 no se migraron. No se añadieron funcionalidades de negocio distintas de la recuperación requerida.

## Resultados comprobados

Build: `Alfa082/Builds/20261116_233327_d31fb4e7e0244964ac1d35264434ea20`. Entrega0.8.2.0 en Alfa082/Entrega/0.8.2-laboratorio.

| Caso | Resultado / evidencia |
|---|---|
| Regresión heredada | 795 PASS, trece procesos exit 0 |
| Integridad outbox previa | 11 PASS, exit 0 |
| Recuperación nueva de caja | 15 PASS, exit 0; antes/después del commit de archivo, auditoría única, conservación, no reutilización de UUID, no archivar apertura aplicada, turno único y reinicio |
| Suite C# global | 821 comprobaciones principales,15 procesos exit 0/global 0: Evidencias/A082P_20261116_233335_526f17fefa6a43b397c816174a213a44 |
| Integración tres locales | 95 PASS/exit 0: Evidencias/Alfa082_Sync_20261116_234034_f19144a95c254185a7870e8df7245245 |
| Recorrido real UI limpio | 20 PASS/exit 0: F_db4850d6b20d441d8c88766853bab103/recorrido.txt |
| Recorrido real con journal copiado del incidente | 25 PASS/exit 0: R_c17497f73a954b65b567eff23ea78ac3/recorrido_recuperacion.txt |
| Recuperación sobre copia de los tres SQLite afectados (segundo caso) | 25 PASS/exit 0: C_e6af2407281348a0affe678953ee2870/recorrido_copia_incidente.txt |
| Sincronización posterior al recorrido UI de esa copia | 17 PASS/exit 0: C_e6af2407281348a0affe678953ee2870/resultados_sync_ui.json |
| Runner reproducible desde binarios entregados | U_4700dd1a94f94af6873880096620fb94; fixture 54, UI 20, sync 17, cada proceso exit 0 en *_resultado.json; no sumar hijos como casos independientes de la integración |

El recorrido UI verificó apertura fondo 0, un solo activo, venta ficticia pagada por interfaz9999, cierre sin diferencia, respuesta perdida después del commit, cierre/reapertura de interfaz, reintento mismo UUID sin segundo evento y cierre del turno recuperado. Capturas del resultado, pago/cierre y recuperación inspeccionables en esos laboratorios. Reinicio real del proceso/SQLite antes/después del commit está cubierto también por CashTests/driver heredados; pérdida física de energía no probada.

Después del recorrido: **19 ventas, total 129099, IVA estimado 14136 y93 eventos**, incluyendo historia previa de los tres locales y la venta nueva. Cortes conciliados por origen; inventarios separados. Se reenviaron los eventos completos sin duplicar venta, turno ni recibos. Un journal archivado como no aplicado no genera venta/corte/evento financiero.

## Conservación y copia manual preparada

La copia limpia `C_6da7eef48830487ca8a5469eeffd8e6a` conserva los tres SQLite y journals de la segunda incidencia, sin ensayos adicionales. Su manifest copia_solo_lectura.json registra hashes de origen antes/después. Destino creado mediante backup SQLite desde conexiones ro y leases existentes abiertos solo para lectura; no se copió central/credenciales/Logs y se rechazaron perfiles con usuarios. Solo la outbox de LA COPIA se reencoló para central nuevo, manteniendo UUID/payload de eventos. Nuevos hashes/manifiestos y estado Git final se guardan en A082Diag.

Los originales siguen con sus solicitudes pendientes; no se promete que abrir otra vez0.8.1 los libere. La validación humana propuesta debe realizarse en la copia mediante los pasos del README, nunca editando el original.

## Intentos intermedios y límites

Una primera ejecución de copia conservó destino y hashes pero falló al cerrar dos veces la conexión de origen en ExitStack (ProgrammingError). Se corrigió el cierre; no hubo escritura en origen ni pérdida de filas. El destino fallido se preservó, no se ofrece para uso. Un primer ensayo de integración0.8.2 pasó los controles de datos y falló en la identificación textual del HTML, que seguía anunciando0.8.1; se actualizó solo el rótulo y la suite completa pasó95. Se conservan salidas fallidas; no se declaran PASS retroactivamente.

Limitaciones heredadas: laboratorio en un PC, no aprobación comercial, no macOS/Safari/equipos físicos/energía/periféricos ni despliegue. Credenciales de sesión en memoria y transporte exclusivamente loopback. No conectar copias a un central comercial ni usar ambas instancias como locales reales. El control automatizado del formulario real y las capturas no sustituyen la aceptación de un operador; se entrega un procedimiento humano concreto y una copia revisable.
