# Limitaciones

- CIM/WMI denegado: no hay modelo fisico de disco, RAM instalada por modulo ni nucleos fisicos verificados.
- La sesion no expuso la ruta del proceso Abarrotes ni su ventana principal. El inspector rechazo la inspeccion porque no pudo verificar el ejecutable; no se relajaron las restricciones. No se inicio Eleventa por el posible efecto de escritura normal del programa.
- El prototipo arranco oculto; MainWindowHandle fue cero y el inspector externo rechazo esa captura. Una prueba propia con handle directo pudo verificar raiz UIA y 2 hijos; no valida el recorrido externo completo ni la apariencia visual.
- UI Automation puede omitir controles dibujados por el proveedor. Sin una captura real no se puede afirmar que Eleventa tenga ese problema. MSAA es una alternativa futura, no implementada ni comprobada aqui.
- No se leen Value/Text patterns ni nombres de campos/listas/tablas. Nombres genericos de botones se conservan solo mediante lista permitida. Se sacrifican detalles para evitar datos comerciales.
- Profundidad, nodos y tiempo limitados producen mapas parciales. Una llamada nativa puede bloquearse: supervisor externo de 15s termina solo inspector. No evita todo costo de CPU del proveedor objetivo.
- No se inspeccionan ventanas adicionales ni se ejecutan acciones de controles. Accesibilidad en otro nivel de integridad o escritorio puede resultar inaccesible; no se eleva.
- CLI VS Code intento crear logs fuera del proyecto y fue bloqueado; no se insistio ni se instalaron extensiones.

Las observaciones no permiten evaluar completamente la UX de Eleventa. Requiere una sesion interactiva controlada; las propuestas funcionales no reemplazan esa evidencia.
