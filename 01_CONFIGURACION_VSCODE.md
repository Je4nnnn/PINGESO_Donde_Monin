# Configuracion local

VS Code 1.145.3 instalado. No se abrio su GUI porque el CLI intento escribir logs en AppData fuera del alcance autorizado. Abrir correctamente la carpeta en la GUI queda NO VERIFICADO. No se modifico PATH ni preferencias globales.

Se crearon `.vscode/tasks.json` (Compilar, Probar, Ejecutar) y `.vscode/settings.json` (UTF-8, sin minimapa, excluye bin/evidencias de busqueda). No se agregaron dependencias ni extensiones. Las tareas emplean PowerShell y csc; no requieren extension C#.

Estructura: documentos numerados en raiz; `Prototipo/src` para dominio e interfaz, `Prototipo/tests` pruebas, `Prototipo/bin` ejecutables; `Scripts` comandos; `Herramientas/InspectorUI` inspector; `Evidencias` resultados. No hay datos comerciales.

No hay necesidad de extension para esta compilacion. Una futura extension C# con depurador requiere evaluar compatibilidad real con Framework, consumo y condiciones de instalacion antes de solicitarla. Tampoco se configuro launch.json con un adaptador inexistente.

La politica de scripts predeterminada bloqueo inicialmente Probar.ps1. Los comandos documentados usan ExecutionPolicy Bypass solo en el proceso nuevo, sin modificar configuracion persistente. Las tareas incluyen esa opcion. Ver comandos en 11_GUIA_EJECUCION_VSCODE.md.
