# Consulta nativa adicional e inspeccion seleccionada

Complementa al inspector anterior sin modificarlo. Fuente: ConsultaWindows.cs. Compila con csc y bibliotecas del Framework instalado, sin paquetes externos. Ejecutar desde raiz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorUI\Continuidad\EjecutarConsulta.ps1 -TargetProcessId NUMERO_PID
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorUI\Continuidad\ProbarConsulta.ps1
```

La primera consulta devuelve ruta nativa con permisos limitados, sesion, integridad/elevacion/token restringido, nombre tecnico de estacion/escritorios y handles de ventanas solo del PID. No exporta cuentas, SID de usuario, titulos ni contenidos comerciales. La consulta UIA del escritorio filtra por PID verificado y cuenta ventanas; no navega otros programas.

Para arbol UIA agregar `-WindowHandle NUMERO_HANDLE`, obtenido de targetWindows de esa misma sesion. Ruta exacta permitida AbarrotesPDV/Abarrotes.exe, no procesos arbitrarios. Se valida PID/handle y ruta antes de leer estructura. Profundidad 4, 150 nodos, 8s cooperativos y supervisor 20s. No hay acciones de controles, cambios de escritorio, elevacion o uiAccess. Para prueba interactiva, ejecutar manualmente desde consola normal de Windows; ver RESULTADOS_INSPECCION_UI.md.

Salidas con fecha y sufijo aleatorio en Evidencias/Continuidad_20261111; el nombre de carpeta identifica la revision de la herramienta, no obliga a fecha de captura. No se permite sobrescribir salida. Una salida incompleta/error conserva solo diagnostico seguro; no es PASS del arbol. Los nombres de controles quedan omitidos salvo etiquetas fijas genericas de botones/menus/pestañas. Los ultimos registros de traversalStatus indican limites; cobertura siempre parcial por diseno.

ProbarConsulta valida rechazo de sobrescritura, destino fuera de Evidencias y ventana de proceso ajeno; no interactua con Eleventa. Los resultados historicos del prototipo propio no validan automaticamente este recorrido externo. Usar el script supervisor; invocar directamente el EXE no impone el limite duro externo si un proveedor UIA se bloquea.
