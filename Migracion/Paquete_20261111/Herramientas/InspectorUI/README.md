# Inspector original de lectura

Desde la raiz del proyecto, con Eleventa ya abierto por su operador:

```powershell
Get-Process Abarrotes | Select-Object Id,MainWindowHandle
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorUI\Inspeccionar.ps1 -TargetProcessId NUMERO -Depth 4 -MaxNodes 150
```

Sustituir NUMERO por el PID elegido. Se comprueba la ruta exacta del ejecutable y su ventana. No inicia Eleventa. No usa InvokePattern, ValuePattern, TextPattern, SetFocus ni clics. No lee valores, filas comerciales, titulos ni texto de entradas. Solo conserva nombres de botones, menus y pestañas coincidentes con una lista literal de etiquetas genericas; el resto queda omitido. Esto reduce deliberadamente la informacion disponible. No exporta AutomationId, HelpText, rutas internas ni capturas.

Resultado anonimizado: `Evidencias/uia.json`. Maximo 6 niveles y 300 nodos; valores predeterminados 4/150. Presupuesto cooperativo 8s; supervisor externo termina exclusivamente el proceso inspector a los 15s si un proveedor se bloquea. Una captura truncada no prueba ausencia de modulos. No se inspeccionan ventanas emergentes independientes. Hay que seleccionarlas mediante una futura ampliacion revisada, sin automatizar navegacion.

Para validar exclusivamente nuestra app, agregar `-Prototipo` y usar su PID. La politica Bypass se limita al proceso de PowerShell; no modifica la politica persistente. Revisar el script antes de ejecutarlo. No requiere instalaciones ni permisos elevados.
