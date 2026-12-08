# Reglas permanentes — DONDE MONIN

Estas instrucciones aplican a todo el arbol del proyecto. Leer CONTEXTO_COMPLETO_PROYECTO.md y los informes de continuidad antes de trabajar. Continuar sobre lo existente. Las instrucciones expresas del usuario prevalecen; no asumir que un cambio de computador cambia el alcance autorizado.

## Alcance y conservacion

- Todo codigo, informes, pruebas, perfiles locales y paquetes deben permanecer dentro de la raiz del proyecto. En el PC destino, la raiz sera la carpeta copiada, no una ruta fija del equipo original.
- No sobrescribir informes/evidencias anteriores: crear revisiones nuevas o anexos identificados. No regenerar el proyecto ni borrar historicos. Antes de cambios, comprobar archivos y hashes cuando corresponda.
- Sin instalaciones, extensiones, servicios externos, despliegues, cambios globales o elevacion de permisos sin instruccion expresa. No desactivar sandbox, UAC, antivirus o politicas persistentes. No iniciar procesos con runas ni uiAccess.
- No usar subagentes salvo solicitud expresa del usuario o instrucciones aplicables que lo requieran. Priorizar consultas pequenas y consumo bajo en el Lenovo.

## Propiedad intelectual y datos

- Eleventa es referencia funcional observable. Implementacion original: no copiar codigo, DLL, ejecutables, iconos, imagenes, recursos ni bases a nuestro producto.
- No modificar/iniciar/detener/desinstalar/actualizar Eleventa para inspeccion; no cambiar firewall, configuraciones, existencias o caja. No descompilar, desensamblar, inyectar, leer memoria comercial ni obtener claves/licencias.
- No acceder directamente a bases internas, credenciales ni datos personales/comerciales. No enviar archivos privados a servicios externos ni mensajes a terceros. Solo documentacion publica mediante consultas genericas.
- No ventas reales ni operaciones comerciales de prueba. Usar exclusivamente datos ficticios en nuestro prototipo. Sin conexion a Eleventa.
- Inspector de lectura solo sobre PID/ventana elegidos y ejecutable verificado. Sin Invoke/Value/Text patterns, clics, SetFocus, entrada de texto o navegacion automatica. No capturar titulos, valores de campos/tablas o nombres libres; conservar solo etiquetas genericas permitidas y estructura.
- No eludir escritorio aislado: nada de SetThreadDesktop, SwitchDesktop, impersonacion o duplicacion de tokens. La consulta interactiva debe ejecutarla manualmente el usuario desde su consola normal; no recomendar elevacion bajo las restricciones actuales.
- Auditar archivos antes de transferir. Distinguir datos tecnicos del equipo, fuentes portables, logs y secretos; no asumir que un escaneo por patrones prueba ausencia absoluta de informacion sensible.

## Requisitos y arquitectura

- Tres POS locales independientes, funcionamiento sin internet, futura sincronizacion diferida con conectividad ocasional y panel web accesible desde Mac.
- Cliente solicita facilidad de uso, operaciones esenciales, consulta de otros locales e IVA estimado diario. Demas funciones de 07_REQUERIMIENTOS.md siguen candidatas hasta validacion; no presentarlas como aprobadas.
- Mantener trazabilidad: observado localmente, documentado por version/familia, solicitado, propuesto y pendiente. No inventar pantallas, resultados PASS, aprobaciones ni compatibilidad exacta.
- Priorizar bajo consumo, arranque rapido, teclado y mantenibilidad. Base actual C# WinForms/x86 y Framework existente; VS Code es editor, no compilador/SDK.
- Futuro: SQLite local/API HTTPS/PostgreSQL central; outbox atomica, UUID, idempotencia, reintentos, conflictos explicitos, ultima sincronizacion, respaldos y restauracion independientes. No implementar servicios/conexiones reales sin autorizacion.
- IVA de demo es contenido estimado con tasa 19%, no impuesto a pagar ni documento tributario. Validar reglas reales antes de produccion. No confundir funcion propia con evidencia de Eleventa.

## Estructura

- Raiz: informes 00–11, README y documentos de continuidad.
- `Prototipo/src`: Core.cs dominio en memoria; Program.cs UI propia.
- `Prototipo/tests`: Tests.cs logica y GuiSmoke.cs interfaz propia.
- `Prototipo/bin`: ejecutables regenerables dependientes de Framework.
- `Scripts`: compilacion, pruebas, ejecucion y diagnostico.
- `.vscode`: tareas/configuracion locales; sin adaptador de depuracion supuesto.
- `Herramientas/InspectorUI`: inspector original y subcarpeta Continuidad para consultas nativas adicionales.
- `Evidencias`: resultados historicos y nuevas capturas con nombres unicos; revisar antes de compartir.
- `Migracion`: paquete seleccionado y manifiestos, no incluirlo dentro de si mismo.

## Comandos desde la raiz

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Compilar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\ProbarGUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Ejecutar.ps1
```

Probar.ps1 compila y ejecuta 19 pruebas comerciales; ProbarGUI valida formulario propio invisible, botones y UIA basica, no apariencia. Estos scripts existentes pueden renovar binarios y logs de prueba: para preservar evidencia previa, guardar antes copia con nombre nuevo dentro del proyecto o ejecutar desde la copia de migracion. No marcar una prueba PASS sin salida/exit code comprobados. Mantener independientes fallos de entorno, pruebas de dominio e inspeccion de Eleventa.

La opcion Bypass es solo para el proceso de PowerShell y no modifica politicas persistentes. No usarla para evitar otro control. Sin herramientas compatibles, documentar el bloqueo y continuar con tareas independientes, sin instalar por iniciativa propia.

Consulta adicional (PID vigente, consola normal manual para Default):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorUI\Continuidad\EjecutarConsulta.ps1 -TargetProcessId NUMERO_PID
```

Para seleccionar handle verificado y condiciones de seguridad, leer RESULTADOS_INSPECCION_UI.md. La ejecucion de diagnostico no certifica que se haya obtenido un arbol UIA. El POS es demostracion en memoria; no apto para cobrar.
