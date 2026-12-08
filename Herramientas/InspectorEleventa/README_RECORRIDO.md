# Recorrido guiado de modulos

El operador navega manualmente. El script orquesta EjecutarDiagnostico.ps1 en modos windows y native, y CompararCapturas.ps1; no reemplaza el inspector ni cambia su lectura Win32/UIA/MSAA. Los scripts/fuentes originales conservan sus validaciones de ejecutable, PID y HWND. No hay clics, teclas, enfoque, escritura, login o navegacion automatica.

Desde la raiz del proyecto en Windows PowerShell normal, abierto manualmente desde Inicio, sin administrador:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\RecorrerModulos.ps1
```

Solicita el PID actual, elegido por el operador. Si necesita identificarlo, ejecute manualmente `Get-Process Abarrotes | Select-Object Id,MainWindowHandle`; no copie numeros historicos. Puede pasar el PID que haya comprobado:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\RecorrerModulos.ps1 -TargetProcessId NUMERO_PID
```

Reemplace NUMERO_PID por un numero vigente. WindowHandle opcional solo muestra una sugerencia: siempre se exige escribir un handle numerico de la lista fresca de ventanas del PID verificado, y el inspector lo vuelve a validar. No se selecciona automaticamente MainWindowHandle ni la primera ventana.

Orden: REPORTES, CORTE, F2_CREDITOS, CLIENTES, COMPRAS, FACTURAS, CONFIGURACION. En cada paso:

1. Lea el modulo esperado y abra manualmente solo una vista segura, sin operacion comercial en curso.
2. Escriba exactamente `CONFIRMAR REPORTES` (o el identificador mostrado) para autorizar esa captura de lectura. `SI` o Enter no bastan. Esa confirmacion no prueba la identidad funcional de la pantalla.
3. Si el acceso exige iniciar sesion, crear registros, cerrar caja, cobrar, emitir, cambiar opciones o expone datos privados, escriba `BLOQUEADO`. `OMITIR` salta el modulo; `SALIR` deja pendientes los restantes.
4. Tras confirmar, el script descubre ventanas con el inspector existente y muestra solo handle/clase/estados. Elija manualmente el formulario visible/no minimizado y escriba su handle. `CANCELAR` cancela esa captura y registra el paso como ERROR de seleccion, conservando el descubrimiento. Se continua con el siguiente modulo.
5. Se ejecuta native, se valida el resultado y se registra el estado. Cada fallo queda en su carpeta; los demas pasos siguen. No se reintenta automaticamente ni se suben privilegios. Si se reinicio Eleventa, finalice el recorrido e inicie otro con PID actualizado.

Estados: TECNICO_OK acredita resultado/JSON y estructura coherentes con PID/ruta/handle; ESTRUCTURA_PARCIAL indica limited=true. BLOQUEADO, OMITIDO, ERROR y NO_VERIFICADO conservan los limites. Nunca se marca una funcion como verificada por la confirmacion o clase del control.

Al terminar, un error tecnico en captura/comparacion devuelve exit code 1 despues de guardar los demas resultados; salida 0 no significa que todos los modulos se hayan inspeccionado. Revisar siempre BLOQUEADO/OMITIDO/NO_VERIFICADO/NO_COMPARABLE en los informes. Un fallo previo de contexto o parametros tambien termina con error y no llama al inspector.

## Archivos por ejecucion

- `Evidencias/Recorrido_FECHA_HORA_UUID/`: subcarpetas numeradas por modulo, registro.json, descubrimiento/captura con salida.txt, proceso.json y carpetas_nuevas.json; error.txt si corresponde. pasos.json se persiste antes de comparar. manifiesto.json incluye rutas exactas, estados, hashes y comparaciones.
- Las capturas originales permanecen en las carpetas independientes `Evidencias/Automatizacion_*` creadas por el inspector; el manifiesto las referencia sin moverlas ni renombrarlas. Si falla compilacion antes de imprimir EVIDENCIA, carpetas_nuevas.json conserva las candidatas creadas; no se atribuyen automaticamente si hubo actividad concurrente.
- Comparaciones nuevas en `Evidencias/Automatizacion_cambio_*`; registros y logs en comparacion_XX dentro del recorrido. Se comparan capturas tecnicamente validas consecutivas, saltando pasos omitidos/fallidos. Si cambia PID, ruta, sesion Windows, escritorio o formulario, se registra NO_COMPARABLE. No se fuerza la comparacion ni se editan JSON.
- Cuatro informes por ejecucion en `Documentacion/Recorridos/Recorrido_FECHA_HORA_UUID/`: MAPA_ESTRUCTURAL_COMPLETO.md, INVENTARIO_CONTROLES.md, RESULTADOS_RECORRIDO.md y PENDIENTES_FUNCIONALES.md. No sobrescriben los informes iniciales de Documentacion ni revisiones anteriores.

Las filas del inventario son observaciones por captura, no controles unicos globales. Formularios por clase, jerarquia y visibilidad son evidencia estructural; nombres de acciones, filtros/columnas, reglas, permisos y persistencia siguen pendientes. Una lista tecnica no prueba un reporte; un boton no prueba su comportamiento. El mapa incluye ramas ocultas y el formulario principal; no las atribuye automaticamente al modulo declarado.

## Solo archivos y pruebas

Para regenerar informes desde las tres capturas historicas F1/F3/F4, sin ejecutar el inspector ni consultar Eleventa:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\RecorrerModulos.ps1 -SoloInformes
```

Este modo ejecuta solamente el comparador sobre los JSON existentes. Los siete modulos restantes figuran NO_EJECUTADO. Requiere las carpetas historicas del proyecto; no busca capturas por PID actual ni mezcla fixtures de pruebas. La primera generacion crea los cuatro nombres solicitados en Documentacion si no existen; las siguientes crean una revision dentro de Documentacion/Recorridos. Los informes iniciales no son resultados de un recorrido vivo.

Pruebas locales reproducibles, con datos ficticios y comparador real sobre esos archivos; no llaman al inspector:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\ProbarRecorrido.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\ProbarParametros.ps1
```

## Limites y seguridad

El recorrido vivo rechaza escritorio distinto de Default y PowerShell elevado antes de llamar al inspector; no tiene parametro de bypass del control. El pequeno auxiliar nativo consulta exclusivamente el escritorio del propio hilo, no ventanas/datos de Eleventa, y no cambia escritorios o tokens. Su compilacion temporal se mantiene dentro de Evidencias y restaura TEMP/TMP del proceso. No es otro inspector. La ejecucion interactiva real desde la consola del operador queda pendiente: se verificaron archivos, simulaciones y modo SoloInformes.

Los presupuestos de 12 segundos por trabajador pertenecen al inspector existente; la compilacion y las respuestas del operador no tienen un timeout global del recorrido. Una interrupcion abrupta puede dejar incompleto el manifiesto final, pero permanecen registros terminados y logs/capturas. Para repetir use otra ejecucion, sin sobrescribir. No hay reanudacion automatica.

Igual PID/handle/sesion no certifica continuidad absoluta sin identificador de instancia/hora de inicio. sessionId no es una sesion comercial. limited=false no garantiza controles sin HWND; visibilidad no prueba foco ni ausencia de oclusion. La enumeracion no es atomica. No se consultan valores, titulos, filas ni contenidos; no exporte logs privados fuera del proyecto sin revision. No ejecutar cobros, cambios de inventario, turnos, facturas, configuracion, respaldo/restauracion ni conexiones. Si no existe acceso de solo lectura seguro, BLOQUEADO.

Bypass en los comandos es solo la politica del proceso PowerShell, sin cambio persistente. No instalar dependencias, elevar, desactivar protecciones o eludir el aislamiento para completar el recorrido.
