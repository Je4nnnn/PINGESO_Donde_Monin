# Pruebas y ejecucion real

Fecha: 2026-11-11. No se empleo Eleventa como entorno de prueba. Todos los productos y ventas fueron ficticios; sin red ni base de datos. Evidencia conservada dentro de `Evidencias/`.

| Verificacion | Resultado | Evidencia/alcance |
|---|---|---|
| Estructura de fuentes, scripts y documentos | PASS | Archivos presentes y manifiesto final |
| Compilar WinForms x86 | PASS | csc existente genero Prototipo/bin/DondeMonin.exe (13.312 bytes en esta compilacion) |
| Compilar y ejecutar logica | PASS | pruebas.txt: 19 aserciones, proceso exit 0 |
| Carrito vacio, cero, negativa, >999 | PASS | Rechazo probado |
| Producto nulo, nombre vacio, precio negativo/fraccionario | PASS | Rechazo probado |
| Cantidad maxima y operaciones de carrito | PASS | 999 unidades, quitar, vaciar y limpieza tras confirmar |
| Calculos CLP/IVA | PASS | 2 x 1190 = 2380, IVA 380; +1000 exento =3380/IVA380; 2500 afecto => IVA399 |
| Resumen por fecha e identificadores | PASS | Fechas distintas no se mezclan; UUID distintos en dos ventas |
| Arranque de ejecutable real | PASS | proceso_prototipo.json: proceso vivo, 20.701.184 bytes WorkingSet (~19,7 MiB), CPU acumulada 1,546875s |
| Rendimiento objetivo de arranque | NO VERIFICADO | La muestra tras espera no mide tiempo de readiness ni uso bajo carga |
| Interfaz: Agregar/Quitar/Vaciar | PASS | GuiSmoke.exe construye formulario real y ejecuta botones: gui.txt |
| UIA de interfaz propia | PASS parcial | Raiz Window y 2 hijos directos por handle explicito; no recorrido completo |
| Inspector externo rechaza otro ejecutable | PASS | inspector_rechazo.txt, salida no cero esperada |
| Inspector externo contra Eleventa | NO VERIFICADO | inspector_eleventa.txt: ruta del proceso no verificable; ademas MainWindowHandle=0. No se navego |
| Sintaxis PowerShell y JSON VS Code | PASS | validacion_archivos.txt |
| Extension C# y depuracion integrada | NO VERIFICADO | Sin adaptador instalado/configurado |
| Apariencia, teclado, escalado, legibilidad | NO VERIFICADO | Requiere escritorio y operador |
| Dialogo de confirmacion y resumen tras boton Simular venta | NO VERIFICADO graficamente | Logica Sell probada; no automatizado el dialogo modal |
| SQLite, corte electrico, respaldo, sincronizacion | NO VERIFICADO | No implementados |

## Errores encontrados y corregidos

1. Politica local bloqueo ejecucion inicial de ps1. Se uso `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ...` solo para el proceso; no se cambia politica del sistema. Pruebas posteriores ejecutadas.
2. Primera prueba GUI produjo aserciones correctas pero supervisor interpreto ExitCode no disponible como fallo. Se retuvo el handle del proceso antes de esperar; repeticion final con `gui-exit.txt=0`. No se marco PASS a partir del intento fallido.
3. Ejecucion oculta no expuso MainWindowHandle al inspector externo. Se documento limitacion y se verifico GUI propia con handle directo en prueba separada. No se afirma que el inspector haya recorrido Eleventa.

El proceso inicial propio se termino al no poder cerrarlo por ventana; solo contenia datos ficticios. GuiSmoke cierra su formulario al completar; no se dejo una demo en segundo plano.

## Reproduccion

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\ProbarGUI.ps1
```

Prueba GUI con supervisor de 20s, formulario invisible y salida en archivos. No evalua diseno visual ni experiencia de cajero. No garantiza funcionamiento en otro hardware ni una sesion con diferente integridad. La herramienta UIA se valido en sintaxis y rechazo seguro; su exportacion completa y timeout requieren una ventana accesible futura.

Prueba manual pendiente: abrir demo, agregar distintos productos, modificar cantidad, quitar linea seleccionada, vaciar y simular venta; comprobar error por venta vacia/seleccion ausente; entrar a Resumen del dia; verificar sumas con calculadora; cerrar/reabrir y comprobar que se advierte perdida de sesion; revisar con teclado y 800x600/escala real. Registrar PASS/FAIL con fecha y operador; no ejecutarlo sobre datos reales.
