# Resultados adicionales de inspeccion UI — 2026-11-11

Este informe complementa los documentos 00–11; no los reemplaza. Mediciones hechas dentro de la sesion restringida de Codex mediante herramientas propias de consulta. Sin clics, navegacion, entrada de texto, lectura de valores comerciales ni cambios en Eleventa.

## Diagnostico comprobado

| Propiedad | Inspector propio | Eleventa |
|---|---|---|
| Proceso | ConsultaWindows.exe | Abarrotes.exe |
| PID de la muestra final | 8408 (efimero) | 7756 (efimero) |
| SessionId | 4 | 4 |
| Consulta limitada de proceso | Permitida | Permitida |
| Ruta | Herramienta dentro del proyecto | C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe |
| TokenElevation | 0 | 1 |
| TokenElevationType | 1 (Default) | 2 (Full) |
| Integridad | Medium, RID 8192 | High, RID 12288 |
| Token restringido | Si | No |
| AppContainer | No | No |
| MainWindowHandle | 0 (herramienta de consola oculta) | 0 desde este escritorio |

La ruta se obtuvo con OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION) y QueryFullProcessImageName. Se confirma la asociacion que los informes anteriores solo inferian. Que Get-Process.Path devolviera null no demostraba ausencia del ejecutable ni imposibilidad de toda consulta: una API con permisos minimos si funciona. No se solicito acceso a memoria del proceso, SeDebugPrivilege ni permisos de escritura.

La estacion del inspector es WinSta0 y su escritorio de hilo se llama CodexSandboxDesktop-…; OpenInputDesktop con permiso de lectura informa Default. EnumWindows en el escritorio propio devuelve 2 ventanas superiores y ninguna del PID 7756. La consulta UIA RootElement/Children filtrada por ese PID devuelve **0 ventanas**. No se leyeron los nombres de esas ventanas ni de otras aplicaciones.

Evidencias originales nuevas:

- `Evidencias/Continuidad_20261111/consulta-20261111-004142-9f4115a7.json`: contexto nativo, ruta y tokens.
- `Evidencias/Continuidad_20261111/consulta-20261111-004242-b05938cf.json`: repeticion con consulta UIA, cero coincidencias.
- `Evidencias/Continuidad_20261111/base_previa.json`: hashes de archivos preexistentes para comprobar conservacion.
- `Evidencias/Continuidad_20261111/pruebas_dominio.txt`: repeticion de 19 pruebas existentes, PASS.

## Causa y alcance de la conclusion

**Observado:** mismo numero de sesion, escritorios distintos para el inspector y la entrada interactiva, token restringido Medium frente a Eleventa High, y ninguna ventana objetivo visible para EnumWindows/UIA desde el escritorio actual.

**Conclusion sustentada:** el contexto de escritorio aislado de Codex limita esta inspeccion. MainWindowHandle=0 no demuestra que Eleventa este cerrado. No se determina el escritorio propietario de los hilos de Eleventa: verlo en Default requiere confirmacion del operador y una consulta interactiva. La diferencia High/Medium es una barrera adicional potencial de seguridad de UIA/UIPI; no se ha probado que impida absolutamente toda propiedad de lectura. No se atribuye todo el problema a AppContainer (ambos procesos informan que no lo son).

Referencias: [EnumWindows](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumwindows), [derechos de consulta de procesos](https://learn.microsoft.com/en-us/windows/win32/procthread/process-security-and-access-rights), [seguridad UI Automation](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-security-overview). Son explicaciones de plataforma; las mediciones locales anteriores son la evidencia de este equipo.

No se uso SetThreadDesktop, SwitchDesktop, inyeccion, duplicacion de tokens, uiAccess, desactivacion de UAC ni ejecucion elevada. No se cambio el sandbox ni se intento alcanzar el escritorio interactivo desde el proceso restringido.

## Inspeccion independiente reproducible

Abrir **Windows PowerShell normal desde el menu Inicio**, fuera de la terminal de Codex. No elegir Ejecutar como administrador. Mantener Eleventa abierto por su operador. La primera pantalla solicitada es **F1 Ventas sin venta en curso**. Si hay una operacion en curso, dejarla intacta y posponer la captura. No iniciar sesion, registrar fondo de caja, cobrar, cerrar turno ni abrir formularios de modificacion para esta prueba.

Desde la carpeta del proyecto:

```powershell
Get-Process Abarrotes | Select-Object Id,SessionId,MainWindowHandle
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorUI\Continuidad\EjecutarConsulta.ps1 -TargetProcessId NUMERO_PID
```

Reemplazar NUMERO_PID por el PID actual; los numeros de las muestras no son permanentes. El comando compila la herramienta original con Framework existente, la ejecuta en el contexto de esa consola y crea un JSON nuevo, sin sobrescribir resultados. Bypass afecta solo la politica de scripts del proceso nuevo, no el sandbox ni una politica persistente.

En el JSON comprobar: threadDesktop, integridad de ambos procesos, ruta exacta y `targetWindows`. Si aparecen ventanas del PID verificado, elegir manualmente el handle de la ventana visible de Eleventa; sin titulos capturados no se identifica automaticamente el modulo. Para obtener su estructura:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorUI\Continuidad\EjecutarConsulta.ps1 -TargetProcessId NUMERO_PID -WindowHandle NUMERO_HANDLE
```

Se valida ruta y pertenencia PID/handle mediante enumeracion nativa. El recorrido ControlView tiene profundidad 4, maximo 150 nodos, presupuesto cooperativo 8s y supervisor externo 20s. El supervisor solo puede terminar su herramienta propia. Una salida 0 confirma que se genero la consulta; no certifica cobertura completa ni accesibilidad de todos los controles.

Nombres de ventanas, campos, listas, tablas y texto se omiten. Solo se conservan nombres de botones/menus/pestañas que coincidan con una lista fija de etiquetas genericas. No se exportan ValuePattern, TextPattern, HelpText, AutomationId ni valores. Las etiquetas omitidas no se pueden reconstruir ni atribuir a funciones reales.

Si la consola normal sigue sin poder consultar los controles elevados, **detener esta via y registrar el resultado**. Las restricciones actuales no autorizan elevar el inspector ni reiniciar/cambiar Eleventa para alterar su integridad. Abrir una pantalla distinta no elimina una barrera de escritorio o privilegios. Una alternativa es completar el inventario con documentacion y verificacion manual de etiquetas sin datos; no capturar clientes, importes reales o credenciales.

## Verificaciones pendientes

| Comprobacion | Estado |
|---|---|
| Identificacion nativa del proceso/ruta/sesion/token | PASS |
| Diagnostico del escritorio aislado | PASS |
| Consulta UIA del PID desde escritorio de Codex | Ejecutada: 0 ventanas, sin arbol comercial |
| Compilacion de ConsultaWindows.cs | PASS, ejecutado |
| Ruta/handle ajeno y sobrescritura de evidencias | Ver pruebas de continuidad |
| Inspector normal en Default | NO VERIFICADO: requiere ejecucion manual |
| Controles, menus y tablas reales de la instalacion | NO VERIFICADO |
| Cobertura funcional completa de 5.00.29.1881 | Pendiente; inventario documental separado |

Los informes historicos siguen siendo evidencia de su momento. Este resultado resuelve la causa tecnica principal del bloqueo, pero no equivale a haber completado el mapa de Eleventa.
