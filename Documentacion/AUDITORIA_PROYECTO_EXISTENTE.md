# Auditoría del proyecto existente

Inventario recursivo antes de pruebas: `Evidencias/Consolidacion_20261111_020045/inventario_previo.json`, con tamaño y SHA-256 de cada archivo. Incluye ocultos y Migracion. No se extrajo ningún ZIP. Documentos raíz, fuentes, pruebas, scripts, .vscode e inspectores fueron revisados directamente; copias del paquete se inventariaron sin considerarlas otro desarrollo. Revisión estructural de JSON y conteos de logs en revision_evidencias.json. El inventario de archivos no prueba ausencia absoluta de secretos.

| Grupo | Hallazgo |
|---|---|
| Raíz | Informes 00–11 y continuidad; observaciones históricas, no diagnóstico actual. |
| Prototipo/src | Core.cs dominio; Program.cs formulario; código original pequeño. |
| Prototipo/tests | Tests.cs 19 aserciones; GuiSmoke.cs formulario invisible/UIA. |
| Prototipo/bin | Tres ejecutables propios regenerables; preservados. |
| Scripts | Compilación, dominio, GUI, diagnóstico, ejecución y empaquetado. Diagnosticar/GUI pueden sobrescribir logs fijos. |
| .vscode | Tareas PowerShell y ajustes ligeros; sin configuración de depurador. |
| Herramientas/InspectorUI | Inspector previo y consulta nativa con verificación de ruta/handle. |
| Migracion | ZIP ya extraído y manifiestos; no regenerados. |
| Evidencias | Históricos de entorno, pruebas, consultas, hashes y paquete; contienen metadatos del equipo. |

Lecturas suplementarias limitadas al producto de PINGESO: brief, README/arquitectura y análisis de Eleventa/control de calidad. No recorrido de MODULO, .runtime ni bases. El código Go no recibió auditoría equivalente al C# y sus pruebas no se consideran repetidas.

Las pruebas actuales se ejecutaron en `Evidencias/Consolidacion_20261111_020045/Verificacion`, copiando Scripts y Prototipo dentro de la raíz. Así se conservaron ejecutables y logs anteriores. No se reparó ni cambió código del POS. Las herramientas se copiaron a Herramientas/InspectorEleventa/Continuidad y recompilaron allí; los originales siguen intactos. Los hashes finales permiten verificar conservación. No se instaló software ni se transfirió contenido privado.

Riesgos: demo no durable, código muy comprimido, cálculo fiscal sin política validada, prototipos divergentes y alcance académico sin ratificar. El informe de estado de raíz es histórico; leer su revisión nueva en Documentacion/ESTADO_DESARROLLO.md.
