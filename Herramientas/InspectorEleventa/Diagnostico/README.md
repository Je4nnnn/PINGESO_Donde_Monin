# Inspector independiente: Win32, UIA y MSAA

Revisión funcional del 11/11/2026. Complementa los inspectores anteriores, sin reemplazarlos. No automatiza entradas, no eleva permisos y no cambia el escritorio. Solo consulta el PID cuyo ejecutable se verifica con QueryFullProcessImageName y la ruta exacta permitida de Abarrotes.exe.

## Uso en Windows normal

Abrir **Windows PowerShell normal**, desde Inicio; no «Ejecutar como administrador». El programa Eleventa debe estar abierto por su operador. Restaurarlo manualmente y dejar una pantalla sin operación comercial en curso. No iniciar sesión ni abrir/cerrar turno para esta inspección. Si aparece una solicitud de acceso, fondo de caja o una venta pendiente, detener el recorrido y conservar ese estado.

Desde la raíz del proyecto:

```powershell
Get-Process Abarrotes | Select-Object Id,MainWindowHandle
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID
```

Sustituir NUMERO_PID por el número actual. Si hay varios procesos, elegir el autorizado; no seleccionar automáticamente por el primero. Este comando solo descubre ventanas y termina. Imprime `EVIDENCIA=...`; abrir `windows.json` de esa carpeta para examinar `topWindows`. Los títulos están omitidos por privacidad. **No elegir MainWindowHandle sin revisar la clase:** en la consulta de esta revisión era TApplication minimizada, no el formulario con controles.

Para listar las candidatas sin abrir un editor:

```powershell
$carpeta = Read-Host 'Pega la ruta indicada despues de EVIDENCIA='
$consulta = Get-Content -LiteralPath (Join-Path $carpeta 'windows.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$consulta.topWindows | Select-Object handle,class,visible,minimized,enabled
```

Elegir el handle actual del formulario que se desea inspeccionar, verificado en esa lista y con ayuda del contexto del operador. `TfrmPrin` fue el candidato principal de esta ejecución, sin garantía sobre futuras versiones. La pertenencia y ruta se vuelven a validar al consultar:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID -WindowHandle NUMERO_HANDLE -Screen F1_VENTAS
```

`-Screen` es una **declaración manual**, no prueba que la pantalla esté activa. No poner F1_VENTAS mientras esté minimizada o sin comprobarla. Para F3, el operador puede abrir únicamente Productos sin guardar ni editar; repetir con `-Screen F3_PRODUCTOS`. Ante dudas de escritura o diálogo, parar y registrar el límite. El inspector nunca presiona F1/F3.

`-Mode` permite una consulta selectiva: windows, native, raw, control, content, msaa o anchors. Predeterminado `all` con handle: seis trabajadores secuenciales; sin handle solo windows. Cada uno tiene supervisor externo de 12 segundos y límites cooperativos. No usar el EXE directamente contra Eleventa: se perdería ese supervisor. El supervisor termina únicamente su herramienta propia si se bloquea un proveedor.

## Salidas y protección de datos

Cada llamada compila un ejecutable nuevo y crea una carpeta única `Evidencias/Automatizacion_FECHA_HORA_ID`. No sobrescribe binarios ni registros anteriores. `resumen.json` guarda salida/timeout por modo; éxito del proceso no garantiza cobertura funcional. `native.json` registra clase técnica, relaciones padre/owner, geometría y estados de hasta 600 descendientes; `topWindows` se limita a 100. GetParent puede representar owner para ventanas superiores; no confundirlo con descendencia Win32.

UIA registra máximo 180 nodos/profundidad 6 por vista; se incluye siempre la raíz del ámbito, incluso si no cumple el filtro. `anchors` consulta directamente hasta 120 HWND hijos para comprobar si existen proveedores útiles aunque falle la navegación del árbol. MSAA registra solo roles/estados/cantidad de hijos, máximo 120 nodos/profundidad 4. Errores COM convierten la cobertura en parcial.

No se consultan Value/Text patterns, valores de campos/tablas, contenidos de clientes, credenciales, HelpText o AutomationId. Solo se conservan nombres UIA de botones/menús/pestañas que coincidan exactamente con una lista genérica permitida. Los títulos quedan explícitamente omitidos porque pueden incorporar nombre de negocio, cliente u operación. La solicitud de registrar títulos se atiende mediante identificación estructural y omisión señalada; no hay volcado libre que pueda incluir datos personales.

Los temporizadores son presupuestos, no garantía rígida de RAM o de coste del proveedor. Mediciones observadas en esta revisión: aproximadamente 16–25 MiB de WorkingSet por trabajador, ejecución breve; no es benchmark de todas las pantallas. No hay vigilancia continua, ni bucle de captura de pantalla, ni suscripción a eventos. El modo all podría llegar a seis timeouts; el operador puede ejecutar modos individuales para acotar espera.

## Comparar dos instantáneas

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\CompararCapturas.ps1 -Before RUTA_NATIVE_ANTES -After RUTA_NATIVE_DESPUES
```

Usar rutas de dos native.json dentro de Evidencias, del mismo PID/handle y sesión continua. Genera un archivo nuevo con altas/bajas/cambios de clase, relación, geometría, visibilidad y habilitación. Compara también estado de ventana seleccionada. Handles pueden reutilizarse; no prueba identidad permanente. **No detecta cambios de píxeles o texto dentro de controles sin cambio estructural.** No llamar a su resultado «captura visual» ni asumir que certifica navegación.

No se implementó captura cruda ni OCR del catálogo real. El equipo tiene WinRT OCR con es-ES y es-MX disponibles; todavía no se probó reconocimiento sobre una imagen segura. Para una futura vía visual: restaurar, delimitar ventana, cubrir áreas sensibles antes de persistir/transmitir, procesar localmente, revisar falsos reconocimientos y registrar escala/foco/estado. No enviar imágenes a servicios externos. Coordenadas y OCR no autorizan acciones a ciegas ni resuelven UIPI.

## Dependencias y errores de esta revisión

csc Framework x86 y bibliotecas del sistema; no se instalaron paquetes. Se compila junto al contexto nativo original de Continuidad sin editarlo. Accessibility ya estaba referenciada por la configuración del compilador; la primera compilación falló por duplicar su referencia explícita. Se retiró esa duplicación en este script nuevo; el log fallido se conserva. Compilaciones siguientes y consultas terminaron con salida 0.

Pruebas de rechazo ejecutadas: salida existente conserva su hash, handle ajeno rechazado y PID ajeno rechazado, salida 1 esperada. Ver `Evidencias/Automatizacion_20261111_021233/pruebas_seguridad.json`. El comparador con la misma captura produjo cero cambios, lo cual no verifica una transición funcional real.

## Identificadores Screen admitidos (ampliacion)

En `Diagnostico/EjecutarDiagnostico.ps1`, `-Screen` admite:

- `SIN_CONTEXTO` (predeterminado)
- `F1_VENTAS`
- `F3_PRODUCTOS`
- `F2_CREDITOS`
- `CLIENTES`
- `F4_INVENTARIO`
- `COMPRAS`
- `CONFIGURACION`
- `FACTURAS`
- `CORTE`
- `REPORTES`

Es una declaracion manual de la pantalla que el operador ya abrio; se guarda como `screenDeclaredByOperator` en `resumen.json`. No activa botones, pulsa teclas ni navega. Admitir un identificador no certifica cobertura o accesibilidad del modulo ni autoriza operaciones comerciales. Se conservan las restricciones de solo lectura y las verificaciones de PID, ruta del ejecutable y WindowHandle.

Para Inventario, desde la raiz en PowerShell normal, con PID vigente y handle previamente verificado mediante el modo de descubrimiento descrito en el README de Diagnostico:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID -WindowHandle NUMERO_HANDLE -Screen F4_INVENTARIO
```

Sustituir ambos marcadores por numeros actuales. El operador debe comprobar manualmente la pantalla; no elevar permisos ni modificar datos para inspeccionarla. Sin WindowHandle se ejecuta solamente descubrimiento de ventanas.

Prueba reproducible del enlace de parametros (extrae el bloque param mediante AST; no ejecuta el cuerpo del inspector):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\ProbarParametros.ps1
```