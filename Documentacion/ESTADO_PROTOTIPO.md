# Estado del prototipo WinForms

## Plataforma y arquitectura

C# con sintaxis compatible con csc legado, Windows Forms y plataforma x86. Referencias System, Windows.Forms, Drawing; pruebas GUI agregan UIAutomationClient/Types y WindowsBase del Framework instalado. Sin NuGet, SDK moderno requerido ni almacenamiento externo. Runtime actual 4.8.09037, Release 533325. VS Code edita; csc compila.

Core.cs tiene Product, Line, Receipt y Register. Program.cs crea MainForm y contiene UI y semilla ficticia. Separación básica de dominio/interfaz, sin capa de aplicación o repositorios. Register calcula total, IVA de productos afectos, resumen por fecha y UUID de recibo; Sell vacía carrito tras registrar solo agregados en memoria.

## Funciones y pruebas

Catálogo fijo de cuatro productos ficticios, cantidad 1–999, agregar/quitar/vaciar, simulación de venta, resumen diario. Tests.cs verifica entradas inválidas, límites, mezcla afecta/exenta, redondeo, fechas e IDs. Son 19 aserciones en un ejecutable, no 19 escenarios de aceptación del negocio.

Compilación real por Scripts/Probar.ps1: salida 0 y PASS TOTAL 19. ProbarGUI.ps1: salida 0, Agregar/Quitar/Vaciar, raíz Window y dos hijos UIA. Evidencias `Evidencias/Consolidacion_20261111_020045/dominio.txt`, pruebas_exit.json y Verificacion/Evidencias/gui.txt. La prueba ejecuta formulario invisible; no evalúa apariencia ni diálogo Simular venta. No se modificaron fuentes ni se abrió un POS para cobrar.

## Compatibilidad y calidad

Comprobada compilación y ejecución parcial en Windows 10 Pro 22H2 build 19045.6466, i5-10400. No equivale a certificar Windows antiguo, Windows 11, una instalación limpia de Framework 4.8 o periféricos. No es autocontenido ni corre WinForms nativamente en Mac.

Fortalezas: pocas dependencias, dominio aislable, decimal monetario, cantidades/precios validados, fuentes pequeñas y pruebas reproducibles. Debilidades: formato de código muy comprimido; UI construida en constructor largo, acoplamiento a DateTime.Now, sin repositorios ni snapshot de líneas; Receipt público admite combinaciones no validadas; nombres de producto no son identificadores; cantidad limitada por línea, no por producto agregado; sin política de desbordamiento monetario extremo. No se corrigieron por no ser fallos de compilación.

Cerrar pierde datos. No hay SKU, packs, stock, pagos, turnos, caja, usuarios, auditoría durable, respaldo, exportación, impresión ni sincronización. El resumen no se refresca automáticamente al cambiar el día. La lista de carrito no implementa la tabla objetivo. IVA 19/119 es regla de demo, no obligación fiscal. Priorización: conservar demo; especificar snapshots/transacción y pruebas de recuperación antes de añadir pantallas operativas.

El desarrollo Go solo está documentado como antecedente en A2: requiere su propia revisión de código y dependencias autorizadas antes de una decisión de aprovechamiento. No ejecutar los comandos de instalación ni iniciar sus procesos por leer su README.
