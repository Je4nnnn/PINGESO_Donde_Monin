# Mapa de interfaz

NO VERIFICADO para Eleventa. El proceso Abarrotes tiene Path no disponible y MainWindowHandle=0 en esta sesion. El inspector rechazo la operacion al no poder corroborar su ejecutable; tampoco existe ventana principal seleccionable por ese mecanismo. No se obtuvo arbol de controles y no se invento una jerarquia de pantallas.

Herramienta preparada: `Herramientas/InspectorUI/Inspeccionar.ps1`. Requiere PID de Abarrotes.exe y ventana ya abierta por operador. Solo inspecciona su ControlView mediante UI Automation; exporta relaciones padre/hijo, tipo, profundidad, estado y nombres genericos permitidos. Limites y anonimizacion en su README.

Para continuar: ejecutar desde el mismo escritorio interactivo donde el operador tenga una pantalla sin datos sensibles; revisar `Evidencias/uia.json`. Cambiar pantallas manualmente solo bajo control del operador y repetir; la herramienta no navega. El resultado representa una instantanea parcial, no el sistema completo.

El prototipo propio tiene, por codigo, pestañas Ventas y Resumen del dia. Una prueba propia posterior creo el formulario invisible con un handle explicito y verifico con UIA una raiz ControlType.Window y 2 hijos directos (`Evidencias/gui.txt`). Esto valida acceso basico a nuestra interfaz, no un mapa completo ni el inspector externo con Eleventa.
