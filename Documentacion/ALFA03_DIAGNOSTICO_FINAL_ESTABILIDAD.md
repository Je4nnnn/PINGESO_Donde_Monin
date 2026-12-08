# ALFA 0.3 — diagnóstico final de estabilidad UI

14/11/2026. Alcance: estabilidad de Ventas/Productos, ejecutor de pruebas y persistencia bajo escenarios locales acotados. **No se implementó funcionalidad ni se inició ALFA 0.4.** El producto, sus ejecutables y sus fuentes no se modificaron. Se añadieron herramientas diagnósticas independientes con procesos y datos ficticios.

## 1. Conclusión y decisión

**Conservar C# y Windows Forms. Recomiendo permitir continuar ALFA 0.4 exclusivamente en laboratorio, con las puertas de regresión y límites indicados al final; no se inicia en este trabajo.** No hay evidencia que justifique migrar de framework.

Se reprodujo `DataGridViewTextBoxCell.PaintPrivate` en el harness antiguo. En **ese mismo proceso y episodio**, la traza muestra modificación de filas desde un trabajador mientras el hilo propietario procesa pintura. La condición insegura dejó de ser una conjetura basada en registros de ejecuciones distintas. El ejecutor antiguo carece de un bucle principal UI estable; su continuación asíncrona termina escribiendo controles desde ThreadPool.

El ejecutable principal conserva `Application.Run(form)`. Se operó el **exe de entrega real desde otro proceso**, sin sustituir sus servicios ni llamar directamente a sus métodos: búsquedas, cantidades, precios, navegación, escritura fallida y cierres. También se ejecutó su mismo EntryPoint bajo observación. No se reprodujo en esos recorridos la violación de afinidad de hilo ni la excepción de pintura.

Esto no prueba que cualquier ejecución futura sea infalible. No se identificó la referencia privada concreta que quedó nula dentro de Windows Forms ni se obtuvo el evento histórico específico `0xE0434352`. Ese código sigue **NO VERIFICADO causalmente**, no se reclasifica como «resuelto» por sumar PASS. Los resultados sustentan continuar desarrollo controlado, **no uso comercial**.

## 2. Evidencia exacta y protección

**E** = `Evidencias/Alfa03_EstabilidadFinal_20261114_031358_103aec0e291c4e1888a66cd99806fd14/`.

- Producto ensayado: `Alfa03/Entrega/0.3.0-laboratorio/DondeMonin.Alfa03.exe`, versión 0.3.0.0, SHA256 `CC357F133652FA9095F6C260461A280B156FB053E09D7005CCE8CD220FE58DDE`.
- Harness actual: `Alfa03/Builds/20261114_022628_0026b3f815164e67ba2ee1f1facdb130/SalesUiTests.exe`.
- Harness antiguo: `Alfa02/Builds/20261114_011004_9a65651521554aeabf7a3627f35d7b57/SalesUiTests.exe`.
- También se examinó el binario histórico que falló: `Alfa03/Builds/20261114_021219_8dbcf861e9b94b1aa03ba0507bdba3e0/SalesUiTests.exe`.
- Herramientas nuevas: `Herramientas/DiagnosticoAlfa03Estabilidad/ManagedObservation.cs`, `PrincipalDriver.cs`, `LabDataTools.cs` y `EjecutarDiagnostico.ps1`. Sus compilaciones/versiones intermedias y errores se conservan en E.

E/protegidos_antes.json y conservacion_final.json controlan fuentes, binarios, documentación anterior, perfiles existentes, registros previos y Excel original. Se preservó además FuentesProductoPrevias. Los perfiles creados tienen nombres `DiagUi_UUID` nuevos; la herramienta de datos rechaza otros nombres al sembrar/bloquear/comprobar. No se ejecutó SQL sobre las bases manuales anteriores ni sobre CatalogoMarco. No se tocó Eleventa ni el Excel.

Las trazas registran PID, hilo, propietario UI, MessageLoop, SynchronizationContext, control, estado de disposición y, en la revisión final, identidad de instancia. FirstChanceException captura tipo/mensaje/pila antes de que el código decida manejar la excepción; **no equivale por sí sola a una excepción no controlada**. UnhandledException se observa sin suprimirla. No se añadió un manejador ThreadException al producto, no se cambió el modo de excepción de su EntryPoint ni se parcheó Paint. En modo maincheck se activa solamente la comprobación de accesos cruzados para diagnóstico.

## 3. Investigación del código

| Punto revisado | Hallazgo |
|---|---|
| Creación del ticket | MainForm crea un DataGridView propio en el hilo de construcción; seis columnas, ReadOnly y filas agregadas directamente. No hay DataSource |
| Actualización de filas | Render limpia/agrega filas; rendering evita reaccionar a SelectionChanged durante reconstrucción. La protección exige que todo ocurra en el hilo UI; no convierte la colección en thread-safe |
| Productos | RenderList limpia/agrega y asigna Tag antes de cargar selección, con su propio rendering. Columnas no ordenables; no hay binding compartido con un trabajador |
| Paint/CellFormatting/DataBindingComplete | No existen manejadores propios en el producto. N0 es formato de columna; la pintura que falló pertenece a Windows Forms |
| Trabajadores | Delegados de Task.Factory.StartNew llaman a catálogo/Checkout/backup/historial. Las operaciones visuales están después de await y dependen de que exista el contexto UI correcto |
| InvokeRequired/Invoke/BeginInvoke | El producto no agrega un marshalling explícito en esos bloques: usa el retorno de await. El BeginInvoke de SalesUiTests sirve para comprobar procesamiento de mensajes; no arregla por sí solo el resto de las continuaciones |
| Inicio real | Program.Main llama a Application.Run(form). Shown inicia las lecturas; los controles quedan deshabilitados mientras corresponde. Los diálogos tienen un bucle principal exterior vivo |
| Inicio antiguo del test | Form.Show + DoEvents sin un Application.Run exterior permanente; un bucle modal temporal no garantiza que el llamador posterior conserve WindowsFormsSynchronizationContext |
| Inicio corregido del test | LegacyUiEntry ejecuta la suite desde Idle dentro de Application.Run, configura render antes de crear ventanas y mantiene CheckForIllegalCrossThreadCalls=true |
| Cierre/Dispose | FormClosing cancela el cierre mientras busy. Diálogos se disponen después de retornar ShowDialog. No hay cancelación general de tareas ni un IsDisposed explícito después de cada await: forzar Dispose desde pruebas puede saltarse el protocolo normal |
| Errores | Las operaciones asíncronas manejan los fallos previstos y conservan la incertidumbre/pendiente. Una excepción en el bloque visual/finally fuera del hilo correcto puede escapar; de ahí la importancia de un runner válido |

Los controles Windows Forms deben accederse desde el hilo propietario; acceso concurrente puede dejar estado inconsistente ([contrato documentado por Microsoft](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/how-to-make-thread-safe-calls)). AutoInstall se relaciona con creación de controles/bucles ([documentación](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.windowsformssynchronizationcontext.autoinstall)). Estas referencias explican la regla; las conclusiones del equipo concreto se basan en las trazas, no en extrapolar ejemplos de .NET moderno al Framework instalado.

## 4. Reproducción y causas

### 4.1 Harness antiguo: defecto reproducible

E/Original_observado/managed_trace.txt, PID **19828**, propietario UI **hilo 1**:

1. Después del recorrido de búsqueda modal, se observan estados del llamador con `loop=False` y contexto base, en lugar de un contexto WinForms mantenido por un bucle exterior.
2. A **06:15:47.035 UTC**, `ROWS_REMOVED control=Ticket` ocurre en **hilo 4**, `invokeRequired=True`, `disposed=False`, `disposing=False`.
3. A **06:15:47.519 UTC**, el hilo 4 vuelve a quitar/agregar filas, con los mismos indicadores de acceso incorrecto.
4. En ese intervalo, el **hilo 1** captura NullReferenceException con pila en `DataGridViewTextBoxCell.PaintPrivate`, `PaintWork`, `PaintRows`, `WndProc`. Tipo, mensaje y pila están en el mismo archivo.

Hay 14 eventos de UI con InvokeRequired=True y dos notificaciones FirstChance de NullReferenceException; no se interpretan automáticamente como dos fallos independientes. El control no estaba dispuesto en los eventos de mutación asociados. La hipótesis «el grid ya estaba Dispose» no explica esta reproducción concreta.

La ejecución quedó bloqueada con el tratamiento automático del error y se detuvo a los 25 segundos **solo ese proceso propio**, conservando la traza. No se siguió operando el escenario afectado. `resultado.json` registra timeout y exit -1 por terminación del supervisor: no se presenta como el código CLR del fallo.

E/Original_check, PID **8804**, añade comprobación de acceso cruzado: registra InvalidOperationException al actualizar SearchProduct, desde `ConfirmSale.MoveNext`/ThreadPool, y notificación UnhandledException con terminating=True. El escenario termina con error, sin convertirlo en PASS.

**Causa demostrada:** el harness permite que continuaciones asíncronas actualicen controles desde otro hilo y que la tabla se modifique fuera de su propietario durante su uso. Se reprodujo la misma firma de pintura en ese episodio. Esto proporciona un mecanismo concreto suficiente para invalidar la prueba antigua. **No identifica el miembro interno exacto que PaintPrivate desreferenció ni demuestra que toda NullReferenceException imaginable de ese método tenga esa causa.**

### 4.2 Contraste con runner correcto

- E/Runner_corregido_r2: suite actual, **43 PASS, exit 0**, sin mutaciones UI de otro hilo, sin NullReference ni UnhandledException en el registro padre. El binario usa la ventana histórica como fixture.
- E/AB02: baseline con **fuentes UI y servicios originales 0.2**, pero el bootstrap corregido, **43 PASS, exit 0**. El registro muestra cero accesos cruzados, cero NullReference y retorno 0. La inicialización de render se mueve al runner; no se cambia la lógica de pintura ni se eliminan aserciones.
- `Evidencias/UI3_7be03f86a15d4fcd9ae2e9790a84a059/resultado.json`: reproducción mediante el script entregado, HarnessCorregido, **43 PASS, exit 0**.

La comparación no descansa solamente en tres corridas favorables: contrasta un incumplimiento de afinidad observado durante el fallo con un ciclo UI que conserva esa afinidad y con el ejecutable principal operado externamente.

### 4.3 Binario histórico y código de salida

E/Binario_fallo_historico vuelve a ejecutar el binario 021219 implicado en el registro anterior. Reproduce seis accesos cruzados y un timeout del test, **exit 1**, pero no vuelve a producir PaintPrivate en esa ejecución. Se conserva como fallo del ejecutor, no como reproducción idéntica de todos los síntomas.

El registro anterior `SalesUiTests_v2_2_resultado.json` tenía **0xC000041D** al convertir -1073740771. Esta investigación no lo cambia por 0xE0434352. La variación de síntoma/salida según tratamiento de excepciones y temporización refuerza que no debe diagnosticarse solo por el número de salida.

## 5. Aplicación principal: pruebas sin depender de SalesUiTests

PrincipalDriver lanza exactamente el exe de entrega, verifica la imagen del hijo y restringe cada acción al PID/handle propio. Usa controles Windows desde fuera del proceso. **No invoca directamente MainForm.ConfirmSale ni sustituye Checkout/repositorios.** Todos los datos son tres productos ficticios sembrados en un perfil nuevo; no se importa el catálogo comercial.

Cada recorrido completo ejecuta tres ciclos:

- Nueve aperturas de búsqueda y adiciones mediante su diálogo, actualización de filas y cantidad de la última línea a 2.
- Tres aperturas de Productos, búsqueda de TEST-B, precios 2500/2600/2700, guardado y retorno a Ventas.
- Se incorpora el precio vigente al ticket y se confirman ventas de **7260, 7360 y 7460 CLP ficticios**.
- Un escritor SQLite propio retiene BEGIN IMMEDIATE: se intenta cerrar Productos mientras guarda y Ventas mientras confirma. Ambos cierres se cancelan. El timeout SQLite se informa, no se anuncia éxito y se reintenta después de liberar el escritor.
- Se cierra el exe, se inicia **otro proceso**, se comprueban tres elementos del historial y se concilia la base otra vez.

| Evidencia en E | Resultado |
|---|---|
| principal_normal_2.txt y resultado | **30 PASS, exit 0**. Exe principal independiente, primer recorrido válido |
| Principal_normal_3.txt y resultado | **31 PASS, exit 0**. Añade comprobación explícita de UUID de pendiente y tres filas recuperadas en historial |
| Principal_observado_final.txt y resultado | **31 PASS, exit 0**. Mismo EntryPoint de la entrega bajo observación y verificación de hilo, no un reemplazo de la ventana |
| conciliacion_normal2/normal3/observado_final.txt y resultados | En cada perfil: **3 ventas, 12 líneas, total 22080, TEST-B vigente 2700, pending=False**; UUID únicos y comprobación de integridad |
| persistencia_regresion.txt y resultado | **24 PASS, exit 0**: suite existente con 1000 ventas/2000 líneas, restauración real, UUID e interrupciones, en otra base ficticia |

El recorrido normal3 muestra la pendiente `7a0953bd-453a-4191-ae0c-b83fd9f707a5`; el recibo y la base conservan esa misma identidad después del error de escritura/reintento. Los importes históricos permanecen distintos aun cuando el precio vigente termina en 2700.

### Observación completa del principal

E/estadisticas_principal_observado_final.json refiere dos trazas del EntryPoint real: proceso principal **19824** y reapertura **6084**. Se registraron **878 + 77 = 955 eventos de controles**, 12 salidas de bucles modales en el primero, y retorno 0 en ambos. Resultado:

- Cero eventos UI desde otro hilo propietario.
- Cero operaciones registradas después del evento Disposed de la misma instancia.
- Cero NullReferenceException, ObjectDisposedException o UnhandledException.
- Dos fallos SQLite BUSY provocados: cinco notificaciones FirstChance por propagación/rethrow, con tipo, mensaje y pila; **no cinco errores independientes**. La operación de base ocurre en trabajador y el manejo visual retorna al hilo 1 con WindowsFormsSynchronizationContext.
- No se alcanzó el límite de eventos del observador final. Las trazas completas tienen 1089 y 81 líneas.

Un ensayo observado anterior también completó 31 pasos, pero alcanzó el límite inicial de 7000 líneas antes de terminar. No se utilizó esa traza truncada para afirmar cobertura completa; se corrigió el muestreo de Idle, se preservaron excepciones/retornos prioritarios y se repitió el recorrido completo.

## 6. Incidencias propias de las herramientas y rutas

Se conservan resultados fallidos; no se atribuyen al principal:

| Incidencia | Clasificación y corrección |
|---|---|
| Wrapper inicial rompe hijos del harness | El test usa su imagen actual para iniciar hijos; bajo observador era otro exe. Se añadió reenvío de argumentos/assembly mediante variables **solo del proceso**, sin tocar el producto. La revisión r2 completa los hijos y sus aserciones |
| principal_normal_1 | El proxy UIA RangeValue anuncia un máximo incompatible con el NumericUpDown y rechaza 2. Fallo del controlador externo. Se usa el Edit nativo del control propio, con PID verificado y mensaje acotado; no se cambió el máximo 999 del producto |
| Principal_observado_completo | Fallo del driver en ProcessModule.FileName durante arranque y fallo secundario de limpieza sobre handle cero. Se detuvo el escenario y sus hijos propios; corrección mínima: consulta de identidad con reintento acotado y limpieza que comprueba handle. La revisión final completa 31 pasos |
| Comparacion_fuentes02_loop_real | PathTooLongException en IntentJournal.Archive; después el harness esperaba un estado que no llegó y expiró. Ruta de archivo prevista **268 caracteres**. No es Paint ni acceso cruzado; con datos en ruta corta de **225** caracteres, el mismo baseline completa 43 PASS en AB02 |

**Riesgo compartido de rutas:** la limitación de archivos largos puede afectar al archivado si el proyecto/perfil se ubica demasiado profundo. El caso es un fallo de almacenamiento manejado, potencialmente después del commit, no una prueba de corrupción ni una excepción de pintura. El programa conserva la solicitud y comunica incertidumbre; no garantiza que reintentar en la misma ruta imposible permita avanzar. No se añadió soporte de rutas largas ni se cambiaron políticas/registro de Windows. El perfil principal ensayado tiene una ruta de archivo estimada de 178 caracteres. El script diagnóstico usa ahora raíces breves y preflight; para otros destinos, validar el presupuesto de rutas antes de adoptarlos.

No se eliminaron pruebas ni se alteraron sus expectativas para conseguir PASS. No se modificó código de producción «por si acaso»: no se encontró un defecto de UI reproducible en el ejecutable actual con su ciclo normal. La corrección del runner ya existía y se verificó; las correcciones nuevas corresponden a herramientas de diagnóstico.

## 7. Visor de eventos y 0xE0434352

Se consultó Application/Error 1000 por nombres de los ejecutables propios y .NET Runtime 1026 por PID, sin ampliar a aplicaciones comerciales. Consultas/resultados: E/eventos_ApplicationError_consulta.json, eventos_DotNetRuntime_consulta.json y eventos_DotNetRuntime_final_consulta.json. **No devolvieron eventos coincidentes.** No se elevaron permisos, activó WER, instaló debugger ni cambió Windows.

Por tanto, la correlación del evento histórico **0xE0434352 sigue NO VERIFICADA**. No se afirma que nunca existió: puede no estar conservado o corresponder a otra identificación/contexto. Se dispone ahora de tipos/pilas administrados de reproducciones propias, pero no de una asociación exacta con ese registro histórico. El código es un envoltorio CLR genérico; se requiere tipo, mensaje y pila para diagnosticarlo ([Microsoft](https://learn.microsoft.com/en-us/shows/inside/e0434352)). No implica por sí mismo reinstalar Framework o cambiar de interfaz.

## 8. Evaluación A–E

| Apartado | Estado | Interpretación |
|---|---|---|
| **A. Ejecutable principal** | **PASS** en los recorridos acotados | Exe real operado externamente y repetido, más EntryPoint observado. No es certificación de jornada completa/hardware/DPI |
| **B. SalesUiTests** | **FAIL antiguo / PASS actual** | Antiguo viola afinidad y falla; runner actual y baseline corregido completan 43 y mantienen UI en propietario |
| **C. SQLite/integridad/persistencia** | **PASS** en bases ficticias ensayadas | Conciliación antes/después de reapertura, UUID de pendiente, históricos, integridad y suite 24 con restore/interrupciones. Rutas excesivas conservan un límite operativo documentado |
| **D. DataGridView** | **PASS en uso correcto / FAIL en harness antiguo** | Pintura y filas estables en 955 eventos actuales; la misma firma PaintPrivate se reproduce cuando hay mutación desde ThreadPool. No se demostró un defecto intrínseco del framework |
| **E. Reproducción de originales** | **PASS para PaintPrivate/acceso cruzado; NO VERIFICADO para el evento 0xE0434352 exacto** | Se captura la firma y condición insegura en el mismo episodio. No todos los intentos repiten el mismo síntoma ni el mismo exit code; referencia interna nula exacta no identificada |

## 9. Reproducción manual y automatizada

**Manual sobre el principal, sin ejecutar SalesUiTests:** usar un nombre de perfil nuevo, por ejemplo ManualUi_20261114_01; si ya existe, elegir otro. No usar Ficticio existente, CatalogoMarco ni perfiles manuales previos.

```powershell
& .\Alfa03\Entrega\0.3.0-laboratorio\DondeMonin.Alfa03.exe ManualUi_20261114_01
```

1. Productos/F6: crear solo TEST-A, descripción ficticia, precio 1190, tipo UNIDAD y activo; crear TEST-B a 2380. Guardar y volver a Ventas. No importar Excel.
2. Abrir F3, buscar TEST-A y agregar; repetir tres veces. Cambiar la última cantidad a 2 con F4/Enter: total 4760.
3. F6: cambiar TEST-B a 2500, guardar y volver. Agregar TEST-B: total 7260. Confirmar F12 y anotar UUID.
4. Repetir con B a 2600 y 2700: ventas 7360 y 7460. Cerrar y reabrir **el mismo perfil**; deben aparecer tres UUID y total agregado 22080. La primera venta no se recalcula a 2700.
5. Registrar tipo/mensaje/pila o cuadro de error si aparece; detener ese escenario. No borrar journals/pendientes ni asumir que ausencia de recibo significa ausencia de commit.

Este procedimiento manual es reproducible, pero **no se inventa una ejecución humana nueva**: esa observación queda NO VERIFICADA. Los recorridos externos sí usaron el principal real, no únicamente instancias creadas dentro del harness.

Reproducción automática acotada, desde raíz, sin instalaciones:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\DiagnosticoAlfa03Estabilidad\EjecutarDiagnostico.ps1 -Caso Principal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\DiagnosticoAlfa03Estabilidad\EjecutarDiagnostico.ps1 -Caso PrincipalObservado
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\DiagnosticoAlfa03Estabilidad\EjecutarDiagnostico.ps1 -Caso HarnessCorregido
```

El caso HarnessAntiguo está disponible solo para repetir el fallo en un proceso ficticio propio; puede detenerse por error/timeout y nunca se marca PASS artificialmente. El script genera una carpeta nueva, compila únicamente diagnóstico con herramientas existentes y conserva stdout/stderr/resultados. El comando HarnessCorregido del script entregado fue ejecutado y pasó; los recorridos principales equivalentes se verificaron con los drivers compilados indicados arriba.

## 10. Riesgos residuales y puerta para ALFA 0.4

- Mantener un Application.Run real en pruebas asíncronas y en el producto; ningún worker debe manipular controles. Cambios futuros que pierdan el contexto pueden reproducir el riesgo también en una aplicación real: el programa no es inmune por usar WinForms.
- No forzar Dispose durante una tarea y luego interpretar sus excepciones como fallo normal de usuario. Los cierres normales pendientes se cancelaron; SessionEnd, terminación externa, energía, jornadas prolongadas y todas las combinaciones de hardware/DPI **NO VERIFICADAS** aquí.
- Mantener el caso modal → filas → fallo de escritura → reintento y el caso de commit sin respuesta en regresión. Verificar nuevamente principal y persistencia al cambiar UI en otra alfa.
- Controlar longitud de raíces/perfiles. La limitación observada no se resolvió con políticas globales ni se ocultó. Mejorar preflight del producto antes de ampliar destinos de uso es una tarea de endurecimiento futura.
- Conservar abierto el expediente del registro histórico 0xE0434352; si se aporta un evento/dump propio correlacionable, analizarlo, sin adjudicarle una causa solo por su código.

**Decisión tecnológica:** conservar C#/WinForms, mantener el runner corregido y las herramientas separadas. No hay base para cambiar framework ni para una refactorización general. Si una futura reproducción válida descubre un componente del principal defectuoso, corregir ese componente y su regresión primero.

**Recomendación de avance:** continuar únicamente desarrollo de laboratorio de ALFA 0.4 bajo estas puertas, preservando esta entrega como referencia recuperable. Esta recomendación se sustenta en la reproducción del mecanismo inseguro del harness, el contraste de contexto y el recorrido independiente del principal, no en tres ausencias de fallo. **ALFA 0.4 no se inició y ALFA 0.3 no se declara apta para producción.**
