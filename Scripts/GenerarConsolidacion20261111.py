"""Genera documentos nuevos de auditoría; nunca sustituye un archivo existente."""
from pathlib import Path
import json, hashlib

ROOT = Path(__file__).resolve().parents[1]
EV = Path((ROOT / 'Evidencias/revision_actual_consolidacion.txt').read_text(encoding='utf-8-sig').strip())
REL = EV.relative_to(ROOT).as_posix()
docs = {}
def add(path, text):
    docs[path] = text.strip() + '\n'

header = '> Revisión de consolidación: 11/11/2026. Especificación propuesta, salvo evidencia o solicitud identificada. No acredita aceptación del cliente ni operación comercial.\n\n'
sources = '''
| Clave | Fuente y alcance |
|---|---|
| A | `CONTEXTO_DONDE_MONIN_PARA_IA.md`, escritorio real de Windows; leído completo, SHA-256 en registro de fuentes. Síntesis secundaria de entrevistas, curso y desarrollo histórico. |
| A1 | Brief del 05/11 en PINGESO/Analisis_Don_Marco/RESULTADOS/06_Prototipo_Figma; leído. Actualización del equipo, no acta de aceptación. |
| A2 | README y docs/arquitectura del producto SOFT DONDE MONIN; leídos. Describen demo Go histórica; código y pruebas no reejecutados. |
| A3 | 02_analisis/02_Como_funciona_el_sistema_actual.md y CONTROL_DE_CALIDAD.md; análisis secundario leído. Videos y fotografías no reexaminados. |
| B | Documentos raíz 00–11, AGENTS, README, contexto, estado, siguientes pasos, inventario, inspección y migración del Lenovo. |
| C | Core.cs, Program.cs, Tests.cs, GuiSmoke.cs, scripts y configuración .vscode; revisión directa. |
| D | Evidencias nuevas de esta revisión: entorno_actual.json, metadatos_eleventa.json, dominio.txt, pruebas_exit.json y Verificacion/Evidencias/gui*. |
| E | Consultas nativas 020100-88fa0c2e y 020109-5cb2f588, en Evidencias/Continuidad_20261111. |
| U | Encargo actual del usuario: tres POS independientes, offline, sincronización ocasional y consulta Mac. Es instrucción de proyecto; no acta de Don Marco. |
| W | Fuentes públicas oficiales enlazadas; familia de producto, sin garantía del build exacto. |

Los IDs E01–E28 y V01/V02 citados por A no representan una nueva revisión directa de las grabaciones. Las transcripciones son automáticas. No recorrer `Analisis_Don_Marco/MODULO`, ni leer .runtime, secretos o bases. No contar copias de migración como fuentes independientes.
'''
add('Documentacion/FUENTES_Y_EVIDENCIAS.md', '# Fuentes y límites\n\n'+sources+f'\nEvidencias actuales: `{REL}`. El inventario previo cubre archivos y hashes, incluso Migracion, sin extraer ZIP. Los JSON/TXT históricos tienen revisión estructural/conteos en revision_evidencias.json; no todos fueron reinterpretados manualmente.\n')
add('Documentacion/CONTEXTO_MAESTRO_DONDE_MONIN.md', '''# Contexto maestro DONDE MONIN

Don Marco ya utiliza Eleventa para vender en ferias y eventos. A describe un carrito y dos foodtrucks, sin demostrar operación simultánea permanente. El problema prioritario es anticipar cuánto dinero reservar para IVA y compartir reportes sin rehacerlos en Excel. Inventario y packs agregan trabajo manual. No se parte de ausencia de POS.

## Contexto académico y cronología

B y el encargo dicen PINGESO 1-2026; A describe PINGESO 2-2026. Confirmar denominación antes de una entrega institucional. A sitúa demo y planificación el 22/10, actualización visual el 05/11 y presentación prevista el 06/11. No hay prueba de presentación realizada o aceptación. Los hitos del 13/11 y 16/11 son calendario documentado, no cumplimiento. La LPS exige distinguir capacidades comunes y variaciones; no obliga a compartir datos entre clientes.

## Dos desarrollos que deben conservarse

1. Lenovo: C# WinForms x86, Framework existente, dominio en memoria y dos pestañas. Compila y sus pruebas pasan ahora en el PC destino. No tiene SQLite, inventario, caja, usuarios ni sincronización.
2. Histórico A2: Go, HTML/CSS/JavaScript ES modules y SQLite, varios procesos con gateway; documenta catálogo/packs, ventas con estados, anulación, reportes/CSV y permisos de demo. Se revisaron sus documentos, no su implementación completa. No se ejecutó ni se mezcló con el WinForms. Depende de otro componente excluido del análisis; no dar por resuelta su reutilización.

Ambos contienen ideas aprovechables, pero no constituyen una única implementación ni certifican producción. A2 redondea IVA por línea; C por venta. Resolver esa diferencia con casos acordados, sin alterar el historial.

## Dirección y alcance

Conservar navegación horizontal compacta, ticket central, teclado y formularios sencillos; implementación y recursos originales. A1 indica retirar Clientes de la propuesta y dejar fuera Compras/Facturas operativas. Créditos/promociones/mayoreo/vales permanecen pendientes. El encargo solicita estudiarlos en Eleventa: estudiarlos no implica incorporarlos al producto.

U fija tres POS locales independientes con operación sin internet, sincronización diferida por conexión celular y panel web consultable desde Mac. Es una condición del proyecto actual; A no acredita todavía que Marco haya validado todos sus detalles. SQLite/API HTTPS/PostgreSQL es arquitectura propuesta, sin conexiones reales.

## IVA y valor

Separar IVA contenido en ventas, estimación administrativa mensual y referencia para reservar. Ninguno equivale por sí solo al impuesto final a pagar. La demo usa 19/119 sobre bruto afecto, redondeo por venta y ejemplos ficticios. No trasladar esa regla a producción sin validar fuente, fechas, ajustes, exenciones y responsable. Reportes deben contrastarse con una muestra anonimizada y destinatario.

## Estado actual y continuidad

Eleventa destino: registro 5.50.05.2517, archivo 5.50.5.25. Lenovo: registro histórico 5.00.29.1881, archivo histórico 5.0.29.18. No se volvió al Lenovo a medirlo. En destino UIA solo entrega Window y TitleBar; ningún módulo comercial verificado en vivo. No se consultaron bases comerciales.

Pruebas actuales: compilación y 19 aserciones de dominio PASS; tres botones propios y raíz UIA con dos hijos PASS, procesos con salida 0. Ver ESTADO_PROTOTIPO y diagnóstico. Requisitos y pantallas son borradores verificables; faltan cliente, reglas y pruebas de campo. Leer FUENTES_Y_EVIDENCIAS, MATRIZ_DECISIONES y CONTINUIDAD_CODEX para continuar.
''')
add('Documentacion/MATRIZ_DECISIONES.md', '''# Matriz de decisiones y discrepancias

| ID | Tema | A / IntelliJ | B / Lenovo | Resolución de esta revisión |
|---|---|---|---|---|
| DEC01 | Curso | 2-2026 | 1-2026 | Discrepancia abierta; conservar ambos. |
| DEC02 | Base | Go/web/SQLite histórico | C#/WinForms/memoria | Dos artefactos distintos; conservar y comparar antes de elegir reutilización. |
| DEC03 | Interfaz | Horizontal familiar desde 05/11 | Ventas/Resumen de demo | Dirección A1 guía especificación; C no demuestra fidelidad. |
| DEC04 | Clientes | Retirar según equipo | Capacidad documental Eleventa | Eliminar de propuesta UI; ratificar alcance con Marco. |
| DEC05 | Compras/Facturas | No usadas, fuera de maqueta | Candidatas en inventario | Estudiar referencia; no aprobar módulos propios. |
| DEC06 | IVA | Reserva y datos administrativos | IVA contenido diario | Necesidad coincidente; significado y cálculo final pendientes. |
| DEC07 | Redondeo | Por línea en A2 | Por venta en C | No equivalentes; política pendiente y pruebas comparativas futuras. |
| DEC08 | Offline | No implementado en demo Go | Diseño offline futuro | U exige independencia de cada local; no atribuirla a demos. |
| DEC09 | Hardware | PC actual potente por usuario | E-450/4GB histórico | Medición actual i5-10400, Windows 10 Pro; no trasladar mediciones Lenovo. |
| DEC10 | Eleventa | Versión no auditada en entrevista | 5.00.29.1881 | D verifica 5.50.05.2517 destino; no equivalencia de builds. |
| DEC11 | UIA | Observación pendiente | Escritorio aislado, cero ventanas | Hoy Default y ventana accesible, solo 2 nodos; bloqueo distinto. |
| DEC12 | Aceptación | Hitos y brief | Pruebas técnicas PASS | Ninguno acredita aceptación del cliente. |
| DEC13 | Arquitectura central | Varios procesos locales históricos | API/PostgreSQL futuro | Propuesta monolito local modular + API central; contrato por validar. |
| DEC14 | Automatización | Encargo permite navegación segura | Inspector solo lectura | No hubo navegación: árbol insuficiente y datos reales; conservar herramienta de consulta. |
| DEC15 | Historial | Conservar avances | No sobrescribir | Documentos nuevos; ESTADO actualizado como anexo en Documentacion, raíz intacta. |

Ninguna contradicción se resuelve por ubicación o fecha del archivo solamente. Cambios futuros necesitan evidencia, responsable y criterio de aceptación.
''')
add('Documentacion/AUDITORIA_PROYECTO_EXISTENTE.md', f'''# Auditoría del proyecto existente

Inventario recursivo antes de pruebas: `{REL}/inventario_previo.json`, con tamaño y SHA-256 de cada archivo. Incluye ocultos y Migracion. No se extrajo ningún ZIP. Documentos raíz, fuentes, pruebas, scripts, .vscode e inspectores fueron revisados directamente; copias del paquete se inventariaron sin considerarlas otro desarrollo. Revisión estructural de JSON y conteos de logs en revision_evidencias.json. El inventario de archivos no prueba ausencia absoluta de secretos.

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

Las pruebas actuales se ejecutaron en `{REL}/Verificacion`, copiando Scripts y Prototipo dentro de la raíz. Así se conservaron ejecutables y logs anteriores. No se reparó ni cambió código del POS. Las herramientas se copiaron a Herramientas/InspectorEleventa/Continuidad y recompilaron allí; los originales siguen intactos. Los hashes finales permiten verificar conservación. No se instaló software ni se transfirió contenido privado.

Riesgos: demo no durable, código muy comprimido, cálculo fiscal sin política validada, prototipos divergentes y alcance académico sin ratificar. El informe de estado de raíz es histórico; leer su revisión nueva en Documentacion/ESTADO_DESARROLLO.md.
''')
add('Documentacion/ESTADO_PROTOTIPO.md', f'''# Estado del prototipo WinForms

## Plataforma y arquitectura

C# con sintaxis compatible con csc legado, Windows Forms y plataforma x86. Referencias System, Windows.Forms, Drawing; pruebas GUI agregan UIAutomationClient/Types y WindowsBase del Framework instalado. Sin NuGet, SDK moderno requerido ni almacenamiento externo. Runtime actual 4.8.09037, Release 533325. VS Code edita; csc compila.

Core.cs tiene Product, Line, Receipt y Register. Program.cs crea MainForm y contiene UI y semilla ficticia. Separación básica de dominio/interfaz, sin capa de aplicación o repositorios. Register calcula total, IVA de productos afectos, resumen por fecha y UUID de recibo; Sell vacía carrito tras registrar solo agregados en memoria.

## Funciones y pruebas

Catálogo fijo de cuatro productos ficticios, cantidad 1–999, agregar/quitar/vaciar, simulación de venta, resumen diario. Tests.cs verifica entradas inválidas, límites, mezcla afecta/exenta, redondeo, fechas e IDs. Son 19 aserciones en un ejecutable, no 19 escenarios de aceptación del negocio.

Compilación real por Scripts/Probar.ps1: salida 0 y PASS TOTAL 19. ProbarGUI.ps1: salida 0, Agregar/Quitar/Vaciar, raíz Window y dos hijos UIA. Evidencias `{REL}/dominio.txt`, pruebas_exit.json y Verificacion/Evidencias/gui.txt. La prueba ejecuta formulario invisible; no evalúa apariencia ni diálogo Simular venta. No se modificaron fuentes ni se abrió un POS para cobrar.

## Compatibilidad y calidad

Comprobada compilación y ejecución parcial en Windows 10 Pro 22H2 build 19045.6466, i5-10400. No equivale a certificar Windows antiguo, Windows 11, una instalación limpia de Framework 4.8 o periféricos. No es autocontenido ni corre WinForms nativamente en Mac.

Fortalezas: pocas dependencias, dominio aislable, decimal monetario, cantidades/precios validados, fuentes pequeñas y pruebas reproducibles. Debilidades: formato de código muy comprimido; UI construida en constructor largo, acoplamiento a DateTime.Now, sin repositorios ni snapshot de líneas; Receipt público admite combinaciones no validadas; nombres de producto no son identificadores; cantidad limitada por línea, no por producto agregado; sin política de desbordamiento monetario extremo. No se corrigieron por no ser fallos de compilación.

Cerrar pierde datos. No hay SKU, packs, stock, pagos, turnos, caja, usuarios, auditoría durable, respaldo, exportación, impresión ni sincronización. El resumen no se refresca automáticamente al cambiar el día. La lista de carrito no implementa la tabla objetivo. IVA 19/119 es regla de demo, no obligación fiscal. Priorización: conservar demo; especificar snapshots/transacción y pruebas de recuperación antes de añadir pantallas operativas.

El desarrollo Go solo está documentado como antecedente en A2: requiere su propia revisión de código y dependencias autorizadas antes de una decisión de aprovechamiento. No ejecutar los comandos de instalación ni iniciar sus procesos por leer su README.
''')
add('Documentacion/DIAGNOSTICO_ELEVENTA.md', f'''# Diagnóstico actual de Eleventa

| Propiedad | PC destino observado | Lenovo, evidencia histórica B |
|---|---|---|
| Registro MonoCaja | 5.50.05.2517 | 5.00.29.1881 |
| FileVersion Abarrotes.exe | 5.50.5.25 | 5.0.29.18 |
| Tamaño ejecutable | 51.703.568 bytes | 45.732.880 bytes |
| Ruta verificada por API limitada | C:\\Program Files (x86)\\AbarrotesPDV\\Abarrotes.exe | Misma ruta histórica |
| Proceso de muestra | PID 20648, sesión 1 | PID 7756, sesión 4; no reutilizar |
| Escritorio inspector | Default | CodexSandboxDesktop histórico |
| Integridad inspector/objetivo | Medium / High | Medium restringido / High |
| UIA | 1 ventana coincidente; árbol Window → TitleBar | Cero ventanas en escritorio inspeccionado |

Proceso previamente abierto, nunca iniciado ni detenido por esta revisión. WorkingSet inicial 86.646.784 bytes (~82,6 MiB); CPU acumulada 24,359375 s, no porcentaje. Muestra adicional en `{REL}/recursos_eleventa.json`, sin carga comercial controlada; no es benchmark ni comparación equivalente de rendimiento con Lenovo.

Metadatos de primer nivel muestran fbclient/gds32/ib_util Firebird 2.0.3.12981 y bibliotecas OpenSSL 1.0.2s; no se verificó carga efectiva ni se abrió una base. Utilidades de respaldo, soporte, firewall y actualización no ejecutadas. Sin lectura de módulos de memoria, configuración, claves o licencias.

Consulta E valida PID/ruta y enumera ventanas sin títulos. Seleccionada ventana principal verificada 2230040; solo aparecen Window y TitleBar, sin botones, tablas, menús ni etiquetas comerciales. Window informa offscreen=true aunque Win32 visible=true: no inferir que esté listo para interacción o que falten módulos. La causa exacta (integridad, estado de ventana o proveedor) no está aislada. No elevar ni alterar Eleventa.

El catálogo real importado se considera presente por declaración U, no por consulta a bases o lectura de productos. No se intentó comprobarlo extrayendo nombres/precios. Uso comercial y respaldo recuperable no acreditados; no hay entorno separado certificado.

El [historial oficial](https://descargas.eleventa.com/HistorialCambios-Produccion.html) distingue 5.00 de 5.10 y 5.50; documenta Transferencia/Cheque en 5.10 y MercadoPago/presto en 5.50. La página consultada muestra hasta 5.50.04; no acredita el sufijo exacto 5.50.05.2517. No se asignan esas capacidades a la instalación por la versión sola.

## Capacidades de inspección

No hay herramienta dedicada de Computer Use/control de escritorio expuesta para esta sesión. Tener ejecución local no demuestra control seguro de ventanas. UIA/.NET y EnumWindows funcionan para consulta limitada; no se usaron acciones, foco, teclas o clics. MSAA es alternativa evaluada, sin prueba contra Eleventa. Win32 puede aportar jerarquía sin contenido; no se usó WM_GETTEXT ni lectura de campos. Inspect.exe ya existe en Windows Kits/10/bin/10.0.26100.0, variantes x86/x64/arm64; no se abrió para evitar capturar propiedades libres de otras aplicaciones. No se instaló nada.

[Microsoft documenta Inspect con UIA y MSAA](https://learn.microsoft.com/en-us/windows/win32/winauto/inspect-objects) y las [restricciones de seguridad UIA](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-security-overview). Son contexto técnico, no diagnóstico concluyente de esta ventana. Continuación: operador presenta una pantalla sin operación activa y sin datos sensibles, consulta normal no elevada; si persiste árbol mínimo, documentar manualmente etiquetas genéricas y contexto. No automatizar navegación a ciegas.
''')

modules = [
('EF01','Acceso y navegación','Inicio / barra principal','Acceso, fondo, moneda opcional','Usuario; fondo; moneda','Entrar, salir, minimizar','F1/F2/F3/F4 según contexto','Credenciales nunca capturadas; apertura puede escribir','W introducción; sin prueba local'),
('EF02','Ventas','F1 documental','Ticket, búsqueda, cantidad, común, granel, varias ventas, descuentos/mayoreo, paquetes','Código, cantidad; columnas descripción/precio/importe/existencia según A3','Agregar, buscar, quitar, cambiar cantidad','Enter, INS, DEL y +/- documentales','Sin venta confirmada observada; límites, mensajes exactos P','A3/V02 secundario + W Ventas'),
('EF03','Cobro','F12 desde ticket, documental','Pago, recibido, cambio, notas, impresión','Forma de pago; recibido; cambio','Cobrar/imprimir, registrar, cancelar','F1/F2/F4/Esc en diálogo, documentales','Pagos habilitados, insuficiencia y textos P; no ejecutar','W Cobro; V02 no muestra cierre'),
('EF04','Consulta/corrección ventas y efectivo','Ventas, documental','Ventas anteriores, devoluciones, cancelaciones, entradas/salidas','Operación, motivo, efectivo; columnas P','Consultar, corregir, registrar movimiento','P','Escritura/caja, no probado','W índice Ventas'),
('EF05','Créditos','F2 documental','Saldos, abonos, liquidación, estado de cuenta','Cliente/saldo/pago; contenido excluido','Consultar, abonar','F2 módulo; resto P','Operaciones con datos personales; todo local P','B inventario EF05, W pendiente de nueva lectura'),
('EF06','Clientes','Barra documental','Administración de clientes','Campos/columnas exactos P','Crear/modificar/eliminar documentales','P','No consultar nombres ni listas','B inventario EF06; fuera de propuesta propia'),
('EF07','Productos','F3 documental','Búsqueda, alta, modificación, baja, kits, departamentos, promociones, catálogo, importación/exportación, masivos','Código, descripción, costo/precios, tipo, control stock, impuestos; tabla exacta P','Buscar, guardar, eliminar, importar/exportar','F3/F10 según B, no ejecutados','SKU duplicado, precio, composición y textos de error P','A3 + W Productos'),
('EF08','Inventario','F4 documental','Agregar, ajustar, bajos, reporte, movimientos, kardex','Producto/cantidad; saldos, movimiento, filtros','Buscar, agregar, ajustar, consultar','F4 documental','Negativos y kits requieren caso; mínimos documentados; máximos P','A3 + W Inventarios'),
('EF09','Compras/proveedores','Compras, documental','Proveedores, sugeridas, órdenes, recepción/cancelación','Proveedor, productos, cantidades; columnas P','Generar, recibir, cancelar','P','No usadas según A; recepción modifica stock','B EF09; no verificado local'),
('EF10','Corte y turnos','Corte documental','Cajero, día, historial, turnos, envío opcional','Fondo, efectivo, pagos, movimientos por A3','Consultar, hacer corte','P','Cierre/envío no ejecutados; importes de video no prueban cierre','A3 + B EF10'),
('EF11','Reportes','Reportes documental','Período, ventas, ganancias, departamentos, pagos, por cliente','Rango, agrupación, tablas; columnas P','Elegir período, consultar; exportación según reporte','P','No equiparar ingreso con ganancia; no exportar datos reales','A3 + B EF11'),
('EF12','Configuración','Configuración documental','Cajeros/permisos, ticket, moneda/impuestos/unidades, hardware, pagos, nube, respaldo, actualizaciones','Opciones estructurales; valores/secretos excluidos','Configurar, respaldar, actualizar (no ejecutar)','P','Puede escribir o comunicar externamente; sin pruebas','B EF12, no observado'),
('EF13','Facturas','Facturas documental','Facturación y abonos','Datos fiscales y documentos excluidos','Emitir/cancelar documentales, no ejecutar','P','Familia mexicana; no prueba validez Chile','A: no utilizada; B historial'),
('EF14','Servicios opcionales','Accesos sujetos a edición/configuración','Nube/pulso, recargas, servicios, tarjetas virtuales, presto/terminal','Campos P','Servicios externos, no ejecutar','P','Disponibilidad/build/contratos P','B EF14 + W historial 5.50'),
]
mt='| ID | Módulo | Acceso | Submódulos/diálogos | Campos/tablas | Acciones | Atajos | Validaciones/límite | Evidencia |\n|---|---|---|---|---|---|---|---|---|\n'
mt+='\n'.join('| '+' | '.join(row)+' |' for row in modules)
add('Documentacion/MODULOS_Y_SUBMODULOS.md','# Módulos y submódulos de Eleventa\n\n'+mt+'''

P = pendiente. Ninguna fila está verificada comercialmente en vivo en 5.50.05.2517. A3 es análisis de video anterior, no revisión directa de esta sesión. W describe familias; B conserva referencias históricas. Nombres exactos, tipos UIA, ventanas modales, relaciones campo/etiqueta, reglas y errores se deben registrar por pantalla y build. No inventar esos datos para completar la matriz.

Fuentes reconsultadas: [introducción](https://eleventa.com/aprender/conociendo-eleventa), [Ventas](https://eleventa.com/aprender/ventas), [Productos](https://eleventa.com/aprender/productos), [Inventarios](https://eleventa.com/aprender/inventarios), [Cobro](https://eleventa.com/aprender/cobrando-una-venta). Las referencias de EF05/06/09–14 se conservan en INVENTARIO_FUNCIONAL_ELEVENTA.md; no constituyen nueva lectura completa.
''')
add('Documentacion/MAPA_COMPLETO_ELEVENTA.md','''# Mapa de Eleventa: cobertura y pendientes

El nombre del entregable corresponde al objetivo; el inventario NO está completo ni verificado localmente. EF01–EF14 en MODULOS_Y_SUBMODULOS amplían la lista inicial e identifican pendientes. No se obtuvo un mapa comercial de la instalación.

```mermaid
flowchart TD
  A[Acceso documental] --> B[Barra principal documental]
  B --> V[Ventas y cobro EF02-04]
  B --> C[Créditos y clientes EF05-06]
  B --> P[Productos EF07]
  B --> I[Inventario EF08]
  B --> O[Compras EF09]
  B --> T[Corte EF10]
  B --> R[Reportes EF11]
  B --> S[Configuración EF12]
  B --> F[Facturas EF13]
  B -. según disponibilidad .-> X[Servicios EF14]
```

Relación funcional documental: productos alimentan ticket; kits relacionan componentes e inventario; venta/pago afectan caja y reportes; créditos dependen de clientes; recepción de compra afecta existencias; permisos condicionan accesos; corte agrega movimientos. Ninguna relación se probó transaccionalmente en Eleventa actual.

Árbol real seguro E: nodo 0 Window, padre -1; nodo 1 TitleBar, padre 0; nombres omitidos. No hay ruta comercial reconocida, encabezados, tablas, botones o submenús verificables. Los controles ausentes del resultado no se declaran inexistentes.

Para cerrar cobertura: registrar por módulo versión, pantalla presentada por operador, ID de captura estructural, ruta declarada, tipos/estados genéricos, restricciones y resultado. Comparar capturas anonimizadas por parent/type/name permitido/enabled/offscreen; los IDs de posición no son identidad estable de controles. El inspector existente produce instantáneas, no eventos de cambio ni historial automático de navegación. Esas funciones quedan pendientes; la correlación de dos capturas requiere contexto manual.
''')
add('Documentacion/FLUJOS_FUNCIONALES.md','''# Flujos funcionales de referencia

Todos son documentales o reconstruidos de A3; no ejecutados en Eleventa destino. Validaciones y mensajes exactos NO VERIFICADOS. No utilizar estas secuencias como instrucciones de prueba sobre la instalación comercial.

| ID | Flujo normal documental | Alternativas y dependencias pendientes |
|---|---|---|
| FE01 | Ventas → código/búsqueda → cantidad → revisar ticket → F12 → pago → recibido/cambio → confirmar con/sin impresión | Código desconocido, cantidad inválida, stock/kit insuficiente, descuento, pago insuficiente, cancelación; necesita catálogo, permisos y caja. |
| FE02 | Productos → alta/modificar → código/descripcion/precio/tipo → guardar | Duplicado, baja de producto usado, componentes de kit, importación con filas inválidas y promoción; sin prueba de guardado. |
| FE03 | Inventario → buscar → consultar saldo/movimientos → ajuste/agregado → confirmar | Motivo, permisos, negativos, componente sin control, mínimo/máximo y conciliación física; sin ajuste ejecutado. |
| FE04 | Ventas previas → seleccionar → devolución/anulación → motivo/autorización | Efectos en stock, pagos, IVA y corte dependen de reglas/build; no ejecutado. |
| FE05 | Caja → fondo → entradas/salidas → corte de cajero/día → consultar historial | Apertura/cierre son escritura; cruce de medianoche, diferencias, reimpresión y permisos pendientes. |
| FE06 | Reportes → tipo/período → consulta → exportación oficial si existe | A3 no acredita exportación; columnas/destinatario y exclusión de anuladas por validar. |
| FE07 | Créditos → cuenta → abono/liquidación → consulta | Datos personales y escritura excluidos; reglas de saldo/reversión pendientes. |
| FE08 | Compras → proveedor → orden → recepción | Efecto en stock/costos y parcialidades no verificados; no usado según A. |
| FE09 | Configuración → usuarios/permisos o respaldo | Sin guardar configuración, revelar credenciales, generar copia comercial o restaurar en instalación actual. |

Para documentar mensajes se necesita texto genérico revisado sin datos, estado anterior/posterior y evidencia del resultado. Ningún texto de error fue inventado a partir de validaciones de nuestro prototipo. Ver [flujo oficial de cobro](https://eleventa.com/aprender/cobrando-una-venta); describe producto, no prueba ejecución local.
''')

rfs=[
('DM-RF01','Catálogo, códigos, precios, departamentos e inactivación','Necesidad A; detalle candidato B/RF01','P1','Código único; precio válido; inactivar conserva venta histórica'),
('DM-RF02','Venta local por código/búsqueda y cantidades','A operación familiar; B/RF02; U','P0','Ticket reproducible; confirmar una vez con líneas históricas; error no deja venta parcial'),
('DM-RF03','Packs y control opcional por componente','A E06/E09; propuesta detallada','P1','Caso validado de componentes/unidades y falta de stock; no asumir stock infinito'),
('DM-RF04','Inventario y movimientos por punto','A necesidad; B/RF03','P1','Saldo concilia con movimientos; ajuste exige motivo y permiso; negativos por validar'),
('DM-RF05','Pagos anotados y caja/turnos','A uso declarado; B/RF04','P1','Distinguir efectivo/tarjeta y saldo esperado; no cobrar al terminal; diferencia auditada'),
('DM-RF06','Reporte útil y exportable por período','A E02/E08; B/RF05','P0','Destinatario valida columnas; ventas vigentes concilian; CSV abre correctamente sin fórmulas ejecutables'),
('DM-RF07','IVA contenido, estimación y referencia de reserva separadas','A E11/E13; B/RF06','P0','Marco identifica qué cifra ve; mostrar fuentes, período, actualización y faltantes; regla final pendiente'),
('DM-RF08','Consulta por punto/consolidada desde Mac','U; B/RF07; A Q07 pendiente','P1','Filtro local y agregado sin duplicados; antigüedad visible por local'),
('DM-RF09','Venta offline y sincronización diferida','U; B/RF10-12; propuesta técnica','P0','Venta sin red durable; reintento/ACK perdido no duplica; precio histórico estable'),
('DM-RF10','Usuarios, permisos y auditoría','A E12, matriz pendiente; B/RF08','P1','Vendedor no ajusta/administra sin autorización; registrar actor, operación, motivo y resultado'),
('DM-RF11','Respaldo y restauración independiente','U preliminar; B/RF09 propuesta','P0','Restauración aislada concilia ventas, pendientes y catálogo; RPO/RTO por acordar'),
('DM-RF12','Anulación compensatoria e historial','A Q09; propuesta','P1','Original permanece; autorización y motivo; compensación única de stock/pago según regla'),
('DM-RF13','Migración controlada por exportación oficial','A Q03; propuesta','P2','Muestra anonimizada, diccionario, validación/duplicados y reversión; sin conexión interna Eleventa'),
('DM-RF14','Antecedentes administrativos para estimación','A Q01/Q08, propuesta','P1','Identificar procedencia, completitud, revisión y período; no presumir crédito fiscal validado'),
]
rft='| ID | Requisito | Fuente/estado | Prioridad propuesta | Aceptación propuesta |\n|---|---|---|---|---|\n'+'\n'.join('| '+' | '.join(r)+' |' for r in rfs)
add('Documentacion/REQUERIMIENTOS_FUNCIONALES.md','# Requerimientos funcionales\n\n'+rft+'''

Los IDs DM evitan colisionar RF01–RF15 de A y RF01–RF12 de B. P0/P1/P2 ordenan desarrollo propuesto, no compromisos aprobados. Confirmado por fuentes secundarias del cliente: dolor de reserva, reportes, familiaridad y uso de catálogo/stock/corte/permisos. Confirmado por instrucción del proyecto U: tres POS independientes/offline/Mac. Reglas, campos y alcance de sustitución requieren validación individual. Ningún requisito de esta tabla se marca aceptado integralmente.

Pendientes críticos: definición de reserva y responsable contable; reporte real anonimizado; pack con unidades/control; negativos; fecha comercial y medianoche; autorizaciones de anulación; medios de pago; periféricos; prioridades del primer incremento; RPO/RTO; fuente para datos administrativos; costos y transición desde Eleventa. Clientes fuera de propuesta por A1; créditos/promociones/mayoreo/vales sin eliminación definitiva. No integrar terminales, SII, F29 ni emisión tributaria en este alcance.
''')
add('Documentacion/REQUERIMIENTOS_NO_FUNCIONALES.md','''# Requerimientos no funcionales

| ID | Condición propuesta | Verificación necesaria | Estado |
|---|---|---|---|
| DM-N01 | No depender de red ni otro POS para venta local | Desconectar red, confirmar, reiniciar y conciliar | Exigido U, no implementado durablemente |
| DM-N02 | Bajo consumo y arranque rápido en hardware antiguo | Medir readiness, RAM y latencia con catálogo/carga representativa | B propone <3s/<100 MiB, no aprobado ni demostrado |
| DM-N03 | Durabilidad transaccional y recuperación | Corte antes/después de commit, disco lleno, reinicio | Pendiente |
| DM-N04 | Teclado, legibilidad, contraste y escalado | Operador completa tarea en pantalla/resolución real, foco y errores | Pendiente; 800x600 es objetivo a revisar |
| DM-N05 | Acceso autenticado y autorización por local | Pruebas de denegación en servicio y UI; revocación y auditoría | Propuesta |
| DM-N06 | TLS, secretos protegidos y mínimos datos | Revisión de transporte, almacenamiento y logs | Sin conexión implementada |
| DM-N07 | Restauración sin depender de sincronización | Restore aislado con integridad, conteos y reenvío idempotente | RPO/RTO/retención por validar |
| DM-N08 | Mantenibilidad y despliegue reproducible | Capas, migraciones, versiones, compilación limpia y rollback | Demo compila; arquitectura objetivo pendiente |
| DM-N09 | Conectividad intermitente y consumo acotado | ACK perdido, duplicados, desorden, backoff y lotes pequeños | Diseño sin prueba |
| DM-N10 | Datos atrasados explícitos | Fecha de último envío/recepción y antigüedad por punto | Propuesta |
| DM-N11 | Plataforma y periféricos compatibles | Matriz OS/runtime/x86/impresora/lector/cajón | Solo entorno actual y GUI parcial probados |
| DM-N12 | Privacidad y trazabilidad | Logs sin secretos/comerciales; exportación autorizada y revisión | Aplicado en esta inspección, producción pendiente |

No fijar métricas de disponibilidad, volumen, costo o retención sin carga, presupuesto y responsables. Antes de producción conectada, acordar Windows soportado y mantenimiento. No concluir seguridad del PC por Full Access ni por éxito de compilación.
''')

mapping=[('EF01','Navegación compacta/teclado','CONSERVAR','P0','DM-RF02','A1; W, sin interfaz local verificable'),('EF02','Ticket/búsqueda/cantidades','CONSERVAR','P0','DM-RF02','A3; reglas pendientes'),('EF02','Descuentos, mayoreo, varias ventas, granel','PENDIENTE DE VALIDACIÓN','P2','DM-RF02','W; uso específico no ratificado'),('EF03','Cobro/pagos','MODIFICAR','P1','DM-RF05','A medios declarados; registro manual propio, sin integración'),('EF04','Anulación/devoluciones/movimientos efectivo','MODIFICAR','P1','DM-RF05/12','A Q09; permisos y compensación propuestos'),('EF05','Créditos/abonos','PENDIENTE DE VALIDACIÓN','P2','DM-RF05','A1 no eliminación definitiva'),('EF06','Clientes y reportes asociados','ELIMINAR','P1','DM-RF06','A1 dirección del equipo; ratificar con cliente'),('EF07','Catálogo y departamentos','CONSERVAR','P1','DM-RF01','A uso; detalle no aceptado'),('EF07','Kits/packs','MODIFICAR','P1','DM-RF03','A simplificar control; composición pendiente'),('EF07','Promociones/masivos/importación','PENDIENTE DE VALIDACIÓN','P2','DM-RF01/13','W; ninguna prueba local'),('EF08','Stock, ajustes, kardex, mínimos','MODIFICAR','P1','DM-RF04','A carga manual; negativos pendientes'),('EF08','Máximos/alertas avanzadas','PENDIENTE DE VALIDACIÓN','P2','DM-RF04','U lista de análisis, no hallazgo'),('EF09','Compras/proveedores operativo','ELIMINAR','P2','DM-RF14','Fuera de menú inicial A1; antecedentes administrativos siguen necesarios'),('EF10','Caja/corte/turnos','MODIFICAR','P1','DM-RF05','A3, alcance cierre pendiente'),('EF11','Reportes por período/producto/punto','MODIFICAR','P0','DM-RF06/08','A problema de compartir; muestra pendiente'),('EF12','Usuarios/permisos/respaldo','MODIFICAR','P1','DM-RF10/11','A/U; matriz y restauración pendientes'),('EF13','Facturación mexicana','ELIMINAR','P2','DM-RF07','Fuera de propuesta; no equivale a cumplimiento Chile'),('EF14','Servicios/nube/recargas/terminales','PENDIENTE DE VALIDACIÓN','P2','DM-RF08','No incorporados al alcance; W sujeto a edición'),('NUEVO','Visibilidad para reserva/IVA explicada','AGREGAR','P0','DM-RF07/14','A E11/E13; definición pendiente'),('NUEVO','POS independientes y outbox','AGREGAR','P0','DM-RF09','U, arquitectura propuesta'),('NUEVO','Panel Mac y datos atrasados por punto','AGREGAR','P1','DM-RF08','U; validación operativa pendiente'),('NUEVO','Restauración reconciliada tras offline','AGREGAR','P0','DM-RF11','Propuesta técnica, no función ausente probada de Eleventa')]
add('Documentacion/MATRIZ_ELEVENTA_DONDE_MONIN.md','# Matriz Eleventa → DONDE MONIN\n\n| Referencia | Función | Clasificación | Prioridad | Requisito | Evidencia/alcance |\n|---|---|---|---|---|---|\n'+'\n'.join('| '+' | '.join(x)+' |' for x in mapping)+'\n\nELIMINAR significa excluir de la propuesta inicial, sin modificar Eleventa ni borrar antecedentes. AGREGAR expresa necesidad propia, no prueba que Eleventa carezca de ella. Todos los detalles operativos requieren validación.\n')

add('Documentacion/ARQUITECTURA_OBJETIVO.md','''# Arquitectura objetivo propuesta

Continuar sobre las fuentes conservadas, sin construir un POS nuevo en esta sesión. La base WinForms ligera sigue siendo candidata para hardware antiguo. El Go histórico aporta estados e idempotencia documentados, pero no operación independiente sin servidor y depende de un componente excluido: no adoptarlo automáticamente. No instalar proveedores ni decidir nube por disponer de PC potente.

```mermaid
flowchart LR
  A[POS Windows por punto] --> L[(SQLite local)]
  A --> O[Agente diferido y outbox]
  O -->|HTTPS ocasional| API[API central]
  API --> P[(PostgreSQL)]
  M[Panel navegador Mac] -->|HTTPS| API
```

## Capas y modelo

WinForms → servicios de aplicación → dominio → interfaces de repositorio. Adaptador SQLite local y transporte desacoplado, tareas cortas fuera del hilo UI. Un monolito modular local evita cinco servicios por carro; el API central se mantiene separado. Versionar contrato sin imponer microservicios por pantalla. Verificar exigencias académicas concretas antes de declarar cumplimiento de LPS.

Entidades: Local, Device, User/Role, Product/Revision, KitComponent, Sale, SaleLine, Payment, StockMovement, CashSession/Movement, Outbox, Inbox, SyncCheckpoint y Audit. UUID para entidades/eventos; localId/deviceId/actorId; eventSchemaVersion; secuencia creciente por dispositivo; instante UTC, fecha comercial y zona explícitos. No usar reloj como identidad ni orden total. CLP en decimal/entero según política acordada; cantidades escaladas si se valida granel. Snapshot de descripción, precio, tasa y composición histórica por línea; venta confirmada inmutable.

## Transacción y sincronización

En una transacción local: venta, líneas, pago, movimientos y outbox. Confirmar UI tras commit durable, nunca tras el envío. Evaluar WAL y synchronous con proveedor x86 mantenido, archivos en disco local, migraciones y recuperación: [SQLite describe atomicidad y límites de hardware](https://www.sqlite.org/atomiccommit.html). No compartir archivo SQLite por red.

Envío al menos una vez: lote pequeño con eventId, origen, secuencia, versión y hash de contenido. API valida autenticación, pertenencia al local, esquema y reglas; transacción central inserta eventId único y sus efectos. Misma clave/contenido retorna recibo previo; misma clave/payload distinto genera conflicto, sin aplicar. Una [restricción única PostgreSQL](https://www.postgresql.org/docs/current/ddl-constraints.html) apoya deduplicación; no sustituye la transacción del dominio. ACK perdido produce reintento del mismo evento; guardar ACK local antes de retirar pendiente. No prometer entrega exactamente una vez.

Descarga por cursor durable y paginación; inbox deduplica y aplica cambio/cursor en una transacción. Secuencias por dispositivo para dependencias, no ordenar por hora de Windows. Backoff con jitter, lotes iniciales propuestos de hasta 100 eventos y límites medidos en hotspot; pausa sin red. Distinguir errores temporales de rechazo permanente; cuarentena visible por evento para no perder datos ni bloquear todo el flujo.

## Conflictos, inventario y caja

Catálogo central con revisión optimista; edición obsoleta abre conflicto explícito, sin último escritor silencioso. Precio histórico no cambia al descargar catálogo. Stock por local derivado de movimientos, sin fusionar saldos absolutos; catálogo indica qué componentes se controlan. Negativos, kits, transferencias y reservas requieren acuerdo. Anulación es compensación única con permiso/motivo. Caja pertenece a turno/local; no fusionar cierres ni asignar el día por reloj sin regla comercial.

## Seguridad y operación

API HTTPS, certificado validado; solo backend accede a PostgreSQL. Identidad de dispositivo y usuario, autorización por local y rol también en servidor. Tokens protegidos mediante mecanismos Windows por definir; nunca en fuentes/logs. Sin credenciales comerciales ni conexión Eleventa. Administración sensible offline necesita política de duración/revocación y auditoría; no asumir revocación inmediata sin red. Panel Mac muestra última recepción y antigüedad por cada punto, no un consolidado presentado como tiempo real.

Respaldo independiente de sincronización: snapshot consistente con [Backup API de SQLite](https://www.sqlite.org/backup.html), versión, integridad, cifrado/destino/retención autorizados. Central con recuperación según proveedor aún sin elegir. RPO/RTO y costo mensual requieren presupuesto de Marco. Probar restauración aislada; preservar IDs/outbox/inbox, reconciliar eventos enviados; no clonar una identidad de dispositivo a dos POS activos. Restauración no reinicia deduplicación ni recrea ventas.

Pruebas futuras: commit interrumpido, disco lleno, respuesta perdida, duplicados concurrentes, desorden, dos días offline, reloj incorrecto, conflicto de catálogo, revocación, migración fallida y restore tras ACK. Medir arranque/RAM/latencia antes de fijar soporte antiguo. Nada de esta arquitectura está implementado o desplegado por esta revisión.
''')

screens=[
('UI01','Ventas','Armar ticket familiar','Código/búsqueda, cantidad; tabla código, descripción, precio, cantidad, importe, existencia conocida','Agregar/Enter, Buscar, Cantidad, Quitar, Vaciar, F12 Cobrar','Vacío/desconocido/cantidad inválida; stock según regla pendiente; no cambiar precio histórico','Cobro UI02; F3 Productos/F4 Inventario propuestos; Esc no destruye sin aviso','DM-RF01/02/03/04','Catálogo local, composición, permisos'),
('UI02','Cobro','Confirmar registro manual del pago','Total, medio, recibido y vuelto si efectivo','Confirmar, Cancelar/Esc','Carrito no vacío, importe suficiente, doble confirmación idempotente; error conserva intención','Modal desde UI01; éxito retorna ticket y actualiza resumen','DM-RF02/05/07/09','Venta durable, caja y pagos; sin terminal real'),
('UI03','Productos','Gestionar catálogo','Código, descripción, precio CLP, departamento, activo, control, unidad y composición','Buscar, Nuevo, Guardar, Inactivar; importar solo tras validación','Código único; precio válido; kit sin ciclo; unidades/composición por definir; revisión optimista','F3 propuesto; detalle de pack; volver preservando cambios pendientes','DM-RF01/03/13','Repositorio catálogo y permisos; importador futuro'),
('UI04','Inventario','Consultar saldos y movimientos por punto','Código/nombre, local; tabla saldo, unidad, control, actualización; filtros de movimientos','Buscar, Movimientos, Agregar/Ajustar autorizado','Motivo/cantidad/unidad; negativos/mermas y mínimos por validar; sin edición silenciosa de saldo','F4 propuesto; detalle movimiento; volver a venta','DM-RF03/04/10','Catálogo, libro movimientos y actor'),
('UI05','Caja y corte','Comprender turno y diferencia','Turno/local, fondo, pagos, entradas/salidas, contado, esperado y diferencia','Consultar, Registrar movimiento, Abrir/Cerrar con confirmación','Un turno activo según regla; importes/motivo; cierre único; medianoche pendiente','Menú Corte; resumen a reportes/IVA','DM-RF05/10/12','Venta/pago, permisos y auditoría'),
('UI06','Reportes','Compartir información útil','Período, punto/todos, estado; tabla ventas por producto y pagos, pendientes separados','Consultar, Exportar, Limpiar filtros','Rango válido; acceso; conciliar fuente; exportación evita ejecución de fórmulas y columnas privadas','Desde navegación superior; detalle de venta UI08','DM-RF06/08','Ventas históricas, definiciones de reporte y formato validado'),
('UI07','IVA y reserva','Explicar medida administrativa','Período/local; IVA contenido, acumulado, antecedentes, fecha, completitud; reserva solo con regla aprobada','Consultar, Ver fuentes; registrar antecedentes solo con permiso y diseño validado','Faltantes visibles; no rotular como impuesto a pagar; fechas/redondeo/ajustes por validar','Desde venta/corte/reportes; volver conserva ticket','DM-RF07/14','Ventas y política contable validada, no SII'),
('UI08','Historial y anulación','Consultar y corregir con trazabilidad','ID, fecha comercial, líneas históricas, estado, pagos y motivo','Ver, Solicitar anulación, Confirmar autorizado','Original inmutable; compensación única; stock/caja según regla; motivo obligatorio','Desde reportes/ventas anteriores; retorno a origen','DM-RF12/10','Snapshots, permisos, movimientos y auditoría'),
('UI09','Sincronización','Conocer antigüedad sin impedir venta','Último envío/recepción, pendientes, error genérico, local/dispositivo','Reintentar, Ver conflictos','Sin reintentos duplicadores ni datos privados en error; resolver conflicto exige permiso','Indicador discreto → detalle; venta disponible offline','DM-RF08/09','Outbox/inbox, identidad y API futura'),
('UI10','Consulta administrativa Mac','Consultar cada carro y consolidado','Local/período, ventas, pagos, última recepción por local','Consultar, Exportar autorizado','Datos atrasados explícitos; aislamiento/rol; no sumar duplicados','Navegador autenticado; detalle local → reporte','DM-RF06/08/10','API/PostgreSQL y autenticación futura'),
('UI11','Acceso y permisos','Identificar operador y alcance','Identificador, secreto no expuesto; roles/alcance en vista administrativa separada','Entrar, Salir, Administrar autorizado','Denegación segura; duración offline/revocación por definir; no guardar claves en texto','Inicio → venta; administración separada','DM-RF10','Identidad local, autorización y política de sesiones'),
('UI12','Respaldo y recuperación','Recuperar operación verificablemente','Fecha, versión, estado/integridad; destino autorizado, sin secretos visibles','Crear copia, Verificar, Restaurar con procedimiento','No reemplazar datos activos sin copia; restauración aislada y conciliación; identidad dispositivo','Administración; progreso y resultado; fuera del flujo de cobro','DM-RF11','SQLite, migraciones, almacenamiento autorizado y auditoría'),
]
ui='# Especificación original de interfaz DONDE MONIN\n\n'+header+'''Navegación superior Ventas, Productos, Inventario, Corte, Reportes e IVA. Ticket central, acciones compactas, fuentes legibles, sin imágenes/marcas/recursos de Eleventa. Clientes fuera de propuesta A1; no usar barra lateral/tarjetas del diseño anterior como dirección vigente. Cobro es provisional: no observado en V02. Todas estas pantallas son objetivo, salvo la demo limitada Ventas/Resumen que existe.

Convenciones propuestas: Tab/Shift+Tab con foco visible; Enter solo acción inequívoca; Esc cancela diálogo sin confirmar venta; atajos contextuales anunciados. No reutilizar F1 de navegación como confirmación irreversible. Mensajes propios explican campo y corrección sin información privada. Estados vacío/cargando/error/éxito/permiso denegado/offline explícitos. Doble clic no duplica efectos. Los indicadores técnicos viven en detalle de administración, salvo antigüedad relevante.
'''
for sid,name,obj,fields,buttons,valid,nav,rf,dep in screens:
    ui+=f'\n## {sid} — {name}\n\n- Objetivo: {obj}.\n- Campos/tablas: {fields}.\n- Botones/acciones: {buttons}.\n- Validaciones: {valid}.\n- Navegación: {nav}.\n- Requisitos: {rf}.\n- Dependencias: {dep}.\n'
ui+='\nValidación de UI: Marco completa ticket → cobro ficticio → comprensión IVA → consulta corte; registrar errores/ayudas, interpretación de cifra y cambios. Medir tarea con su operador antes de aceptar accesibilidad, familiaridad o ahorro. No realizar aquí venta real ni trasladar la maqueta a producción.\n'
add('Documentacion/ESPECIFICACION_UI_DONDE_MONIN.md',ui)

usecases=[('CU01','Vendedor','Registrar venta offline','Sesión autorizada, catálogo local y turno según regla','Buscar/agregar → revisar → cobro manual → confirmar commit → recibo interno','Error de datos conserva ticket; fallo antes de commit no confirma; reintento usa ID estable','Venta/lineas/pago/movimientos/outbox atómicos','DM-RF02/05/09','UI01/02'),('CU02','Administrador','Mantener catálogo/pack','Permiso, unidades/componentes acordados','Buscar/crear → editar → validar → guardar revisión','Duplicado/ciclo/revisión vieja no guarda; resolver conflicto','Nueva revisión sin cambiar históricos','DM-RF01/03','UI03'),('CU03','Operador autorizado','Corregir inventario','Conteo y motivo ficticios, política acordada','Consultar → seleccionar producto → movimiento/ajuste → confirmar','Sin permiso o cantidad/unidad inválida no modifica','Movimiento auditable y saldo reproducible','DM-RF04/10','UI04'),('CU04','Cajero/administrador','Abrir y cerrar turno','Reglas de caja, rol y fecha acordadas','Abrir fondo → operar → contar → comparar → confirmar cierre','Diferencia requiere motivo; cierre repetido sin nuevo efecto','Turno cerrado inmutable, diferencias visibles','DM-RF05','UI05'),('CU05','Marco','Obtener reporte compartible','Ventas ficticias, formato validado','Elegir período/local → consultar → conciliar → exportar','Sin datos muestra vacío; fuente atrasada indica fecha; acceso denegado no exporta','Archivo útil y totales trazables','DM-RF06/08','UI06/10'),('CU06','Marco','Interpretar IVA/reserva','Regla y antecedentes explícitos','Seleccionar período → revisar cifra/fuentes/faltantes → decidir referencia administrativa','Incompleto no muestra obligación definitiva; no convertir contenido en pago fiscal','Consulta sin mutar ventas; interpretación validada','DM-RF07/14','UI07'),('CU07','Administrador','Anular venta','Venta confirmada, permiso y motivo','Ver histórico → solicitar → confirmar compensación','Reintento mismo ID no duplica reversión; regla de pagos por validar','Original y compensación vinculados','DM-RF12','UI08'),('CU08','Agente','Sincronizar al reconectar','Device autorizado, outbox durable','Enviar lote → validar/deduplicar → commit central → ACK local → descargar cursor','ACK perdido reintenta; conflicto visible; revocado no borra pendientes','Efectos únicos, antigüedad actualizada','DM-RF09','UI09'),('CU09','Responsable','Respaldar/restaurar','Destino/copia verificados y procedimiento autorizado','Snapshot → integridad → restore aislado → conciliar → habilitar tras revisión','Corrupto/incompatible rechaza; no clonar dispositivo activo','Operación recuperada y eventos reconciliados','DM-RF11','UI12'),('CU10','Administrador','Asignar acceso','Política roles aprobada','Seleccionar rol/alcance → confirmar → auditar','Denegar escalamiento y definir revocación offline','Acceso limitado por usuario/local','DM-RF10','UI11')]
uct='# Casos de uso DONDE MONIN\n\n'+header
for cid,actor,obj,pre,normal,alt,post,rf,screen in usecases:
    uct+=f'\n## {cid} — {obj}\n\nActor: {actor}. Requisitos: {rf}. Pantallas: {screen}.\n\nPrecondiciones: {pre}.\n\nFlujo: {normal}.\n\nAlternativas: {alt}.\n\nPostcondiciones: {post}.\n\nAceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.\n'
add('Documentacion/CASOS_USO_DONDE_MONIN.md',uct)

testcases=[('EL01','Identificar proceso y build','Eleventa ya abierto; consulta limitada, sin títulos','N/A','Leer registro/VersionInfo y verificar ruta nativa','Identidad coincidente','PASS técnico'),('EL02','Consultar árbol UIA seleccionado','PID/ruta/handle actual verificados; supervisor','N/A','Leer ControlView sin patrones de valores/acciones','Registrar cobertura sin inferir módulos','PASS consulta; cobertura comercial NO VERIFICADA'),('EL03','Reconocer módulos y campos','Operador presenta pantalla segura, etiquetas anónimas','N/A','Captura limitada y ruta declarada, sin navegación automática','Relacionar controles con módulo','NO VERIFICADO'),('EL10','Ticket, cantidades, descuento y cancelación','Entorno ficticio separado y respaldo restaurado','TEST-A 1190; 2 unidades; descuento solo si habilitado','Agregar → variar cantidad → revisar total → retirar/cancelar sin finalizar','Capturar comportamiento/mensajes reales, no resultado supuesto','NO VERIFICADO'),('EL11','Venta ficticia y pago insuficiente','Mismas condiciones; sin terminal ni tributación','TEST-A; recibido 1000 y luego 2380','Ensayar insuficiencia y confirmación exclusivamente en entorno separado','Resultado y efectos comprobados','NO VERIFICADO'),('EL12','Alta/modificación y búsqueda','Entorno separado','SKU TEST-P, precio 2500','Crear → buscar → modificar → revisar; probar duplicado','Campos/reglas observables con evidencia','NO VERIFICADO'),('EL13','Departamentos/promociones/importar/exportar','Entorno separado, archivo ficticio y destino proyecto','TEST-DEP y filas ficticias válidas/inválidas','Configurar de prueba → importar → revisar errores → exportar ficticio','Sin tocar catálogo real; columnas/error registrados','NO VERIFICADO'),('EL14','Inventario/movimientos/mínimos/máximos','Entorno separado; verificar si máximo existe','TEST-P saldo 10; ajuste -2','Registrar → consultar kardex → revisar alertas','Efecto único y estados observados; no asumir campo máximo','NO VERIFICADO'),('EL15','Packs y falta de componente','Entorno separado','TEST-K con TEST-C controlado y TEST-N sin control','Armar composición → vender/insuficiencia → consultar movimiento','Contrastar bloqueo/negativo sin extrapolar','NO VERIFICADO'),('EL16','Caja/corte/compra/crédito','Entorno separado, roles/turno ficticios','Fondo TEST 10000; operaciones ficticias','Ejecutar cada subcaso por separado y registrar efectos','Cierre, recepción/abono y reportes conciliados','NO VERIFICADO'),('EL17','Usuarios/permisos/configuración','Entorno separado; sin credenciales reales','Administrador/vendedor ficticios','Intentar acción denegada y autorizada; revisar registro','Sin acceso indebido; política observada','NO VERIFICADO'),('EL18','Reportes por período','Entorno separado con ventas ficticias conocidas','Dos fechas y anulación de prueba','Consultar filtros/exportación ficticia → conciliar','Totales/estados/columnas registrados','NO VERIFICADO')]
tc='# Casos de prueba Eleventa\n\n'+'''No ejecutar EL10–EL18 en la instalación actual. Catálogo real declarado por usuario. Uso no comercial no acreditado, sin entorno separado ni respaldo restaurado. No se creó entorno comercial copiando bases o instalando por iniciativa propia. Preparación pendiente: operador aporta entorno autorizado del proveedor con datos exclusivamente ficticios, ubicación separada y restauración comprobada; sin detener/modificar instalación actual. Si no se garantizan condiciones, continuar solo lectura segura.

PASS técnico certifica la consulta, nunca una venta. Para escenarios amplios, desglosar cada operación en ejecución individual antes de probar, con ID derivado, hora, build y evidencia revisada.
'''
for tid,obj,pre,data,proc,expected,state in testcases:
    tc+=f'\n## {tid} — {obj}\n\n- Objetivo: {obj}.\n- Precondiciones: {pre}.\n- Datos ficticios: {data}.\n- Procedimiento previsto: {proc}.\n- Criterio esperado (no observación): {expected}.\n- Estado actual: {state}.\n- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.\n'
add('PruebasEleventa/CASOS_PRUEBA.md',tc)
add('PruebasEleventa/RESULTADOS.md','''# Resultados de Eleventa — 11/11/2026

| Caso | Resultado observado | Evidencia | Estado |
|---|---|---|---|
| EL01 | MonoCaja registro 5.50.05.2517; archivo 5.50.5.25; ruta nativa coincide | Entorno/metadatos D y consulta 020100-88fa0c2e | PASS técnico |
| EL02 | 1 ventana UIA coincidente; árbol solo Window y TitleBar, nombres omitidos | consulta-20261111-020109-5cb2f588.json, salida supervisor 0 | PASS de consulta; módulos NO VERIFICADOS |
| EL03 | No hubo recorrido de pantallas ni controles comerciales legibles | Misma consulta; sin captura de módulo | NO VERIFICADO |
| EL10–EL18 | No ejecutados: instalación con catálogo real declarado, aislamiento/uso y restauración no acreditados | Ausencia de evidencia de entorno independiente; declaración U | NO VERIFICADO |

Las pruebas de dominio/GUI de DONDE MONIN son independientes y están en ESTADO_PROTOTIPO; no son resultados Eleventa. No hay FAIL de negocio observado porque no se ejecutaron operaciones de negocio. No confundir falta de cobertura con ausencia de función. No se hicieron ventas, cobros, cambios de catálogo/stock/caja, exportaciones reales, configuración ni contactos externos.
''')

add('Herramientas/InspectorEleventa/README.md',r'''# Inspector Eleventa — preparación conservadora

Se reutilizaron, sin alterar, las fuentes originales de InspectorUI/Continuidad en esta nueva ubicación solicitada. No es otra implementación del POS. Fuente y scripts SHA-256 en evidencias de consolidación. Bibliotecas Framework existentes, sin instalación.

Desde raíz, consultar PID vigente y después ejecutar con ese número:

```powershell
Get-Process Abarrotes | Select-Object Id,MainWindowHandle
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Continuidad\EjecutarConsulta.ps1 -TargetProcessId NUMERO_PID
```

El primer resultado enumera únicamente handles del proceso verificado y omite títulos. Elegir handle de ventana objetivo previamente verificado y ejecutar el mismo comando con `-WindowHandle NUMERO_HANDLE`. No reutilizar PID/handle de documentos. El script compila ConsultaWindows.exe propio en esta carpeta; crea JSON único en Evidencias/Continuidad_20261111. Esa carpeta identifica la revisión original del formato. Supervisor 20s termina solo su propio inspector.

Profundidad 4, 150 nodos y presupuesto cooperativo 8s. Registra padre, tipo, estados y solo nombres genéricos permitidos de botones/menús/pestañas. No valores, texto, AutomationId, títulos, credenciales, patrones de acciones ni navegación. Salida 0 solo prueba que escribió consulta. En el PC actual árbol mínimo, sin mapa de módulos.

Las instantáneas permiten comparar estructura manualmente; no implementa suscripción a cambios ni registra rutas automáticamente. No añadir captura libre de encabezados/tablas para completar campos: podrían contener datos. Para nueva pantalla hace falta contexto manual y evidencia segura. En escritorio aislado, ejecución manual desde PowerShell normal; no cambiar escritorio ni elevar. Inspect instalado es alternativa a evaluar por operador con alcance acotado, sin exportar propiedades libres.

Pruebas de seguridad existentes:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Continuidad\ProbarConsulta.ps1
```

Se repitieron rechazo de sobrescritura, conservación de hash, rechazo de destino fuera de Evidencias y ventana ajena. No certifican accesibilidad de módulos Eleventa.
''')

add('Documentacion/BACKLOG_DESARROLLO.md','''# Backlog propuesto

| Orden | Trabajo concreto | Dependencias | Evidencia de cierre |
|---|---|---|---|
| P0-01 | Validar reserva/IVA y reporte compartible con Marco y responsable contable | Muestra anonimizada y definición | Acta: significado, columnas, fuentes, faltantes, redondeo, ajustes y aceptación |
| P0-02 | Comparar aprovechamiento WinForms/Go sin tocar componente excluido | Auditoría futura autorizada del producto Go | Decisión registrada sobre lógica/contratos útiles y costo de dependencias |
| P0-03 | Completar observación segura por operador | Pantallas sin operación activa/datos sensibles | Evidencia anónima por módulo/build; rutas y validaciones observadas |
| P0-04 | Aprobar primer incremento y reglas de venta/pack/caja | Q04–Q10; permisos | Casos concretos aceptados; política negativos/medianoche/anulación |
| P0-05 | Diseñar snapshot/repo/migraciones/outbox y elegir proveedor SQLite | Compatibilidad x86/licencia/mantenimiento; autorización antes de instalación | Documento y decisión revisables; pruebas de commit/restore planificadas |
| P1-01 | Implementar persistencia local sobre base elegida | P0-02/04/05 | Venta durable sin red; fallos antes/después de commit sin parcialidad |
| P1-02 | Catálogo/packs/stock/caja y permisos | Reglas validadas y persistencia | Casos ficticios conciliados y auditados |
| P1-03 | UI compacta familiar, reporte e IVA explicado | A1 y P0-01/04 | Tarea con Marco registrada; ninguna cifra presentada como obligación definitiva |
| P1-04 | Respaldo/recuperación y ensayo aislado | Destino, retención, RPO/RTO | Integridad y eventos reconciliados sin duplicados |
| P2-01 | Contrato API, deduplicación/conflictos y seguridad | Modelo estable, presupuesto y autorización de servicios | Pruebas de ACK perdido/duplicados/revocación |
| P2-02 | Panel Mac con antigüedad y filtros | API futura | Marco interpreta datos atrasados y consolidado |
| P2-03 | Migración oficial gradual y transición | Diccionario/exportación autorizada | Carga validada con conciliación y reversión; nunca acceso interno |

Esta sesión documentó y probó la demo; no implementó estos incrementos. Sin fechas de compromiso inventadas. Confirmar denominación del curso, responsables, disponibilidad y calendario con equipo. No instalar ni desplegar solo por aparecer en backlog.
''')
add('Documentacion/ESTADO_DESARROLLO.md','''# Estado de desarrollo — revisión de consolidación

Complementa ESTADO_DESARROLLO.md de raíz, preservado como histórico.

| Fase solicitada | Resultado real |
|---|---|
| 0 | A y B recuperados; contradicciones y fuentes documentadas; Go revisado documentalmente, no su código completo. |
| 1 | WinForms auditado, compilado y pruebas repetidas PASS; fuentes sin cambios. |
| 2 | Instalación actual 5.50.05.2517 y ruta nativa verificadas; Lenovo por evidencia histórica. |
| 3 | Inspector reutilizado en ruta solicitada; consulta UIA mínima y seguridad de salida comprobada; sin interacción. |
| 4 | Inventario documental EF01–EF14; exploración local exhaustiva NO completada. |
| 5 | Plan de pruebas preparado; escritura NO ejecutada por falta de entorno/restore verificables. |
| 6 | Matriz y requisitos con fuentes, prioridades y pendientes; no aceptación de Marco. |
| 7 | Arquitectura propuesta especificada; sin implementación/conexiones. |
| 8 | Doce pantallas y diez casos de uso propuestos; no nuevas pantallas implementadas. |
| 9 | Informe, backlog y continuidad nuevos; históricos conservados. |

No se alteró AGENTS: reglas siguen aplicando. Los documentos nuevos enlazan el estado vigente sin sustituir observaciones del Lenovo. El historial no debe interpretarse como diagnóstico actual ni mezclarse con las pruebas nuevas. Próximo desarrollo depende de reglas validadas, persistencia y selección de dependencias autorizada.
''')
add('Documentacion/INFORME_FINAL_ANALISIS_ELEVENTA.md','''# Informe final de esta revisión de análisis

Se recuperaron las dos fuentes y se preservó el desarrollo. A cambia el entendimiento del problema: Don Marco ya tiene un POS útil y necesita reserva administrativa para IVA, reportes compartibles y menor carga de inventario. La dirección del equipo del 05/11 pide familiaridad y retirar Clientes. La denominación PINGESO 1/2-2026 sigue discrepante.

Desarrollo confirmado por revisión directa y prueba actual: demo WinForms/memoria, carrito, totales/IVA ficticios y resumen diario. 19 aserciones y tres acciones GUI propias con UIA básica pasan, salida 0. Existe además demo histórica Go/SQLite descrita por A y documentos del producto; no se ejecutó ni se auditó todo su código. No fusionar sus capacidades con las de WinForms.

Eleventa actual identificado como MonoCaja 5.50.05.2517 (FileVersion 5.50.5.25), frente al 5.00.29.1881 histórico del Lenovo. La consulta llega a Default y verifica ruta, pero el árbol solo contiene Window y TitleBar. Ningún módulo comercial está verificado en vivo; EF01–EF14 son inventario documental con límites explícitos. El [historial oficial](https://descargas.eleventa.com/HistorialCambios-Produccion.html) distingue las familias; no prueba todas las funciones del build actual.

No hubo navegación automática, captura de valores, escritura, exportación comercial ni respaldo/restauración de Eleventa. Datos reales importados se consideran presentes por declaración del usuario. No se acreditó uso exclusivamente no comercial, entorno ficticio aislado ni recuperación comprobada. Casos EL10–EL18 permanecen NO VERIFICADOS. Falta de cobertura no demuestra fallos del producto.

Entregables: contexto, auditoría, matrices, estado del prototipo, diagnóstico, mapa/submódulos/flujos, requisitos, arquitectura, UI/casos de uso, pruebas preparadas, backlog y continuidad en Documentacion y PruebasEleventa. Inspector preservado/reutilizado en Herramientas/InspectorEleventa. Inventarios SHA-256 antes/después y salidas actuales en evidencias de consolidación. No se instaló software ni cambió código del POS.

Pendientes: definición de reserva y responsable contable; ejemplo de reporte y pack; política de negativos/unidades; caja/medianoche/anulaciones; permisos; periféricos; aceptación del primer incremento; RPO/RTO, soporte/costo y transición. U establece arquitectura offline de tres puntos/Mac; no sustituye validación detallada del cliente.

Siguiente acción concreta: revisar con Marco un caso de reporte y de reserva, y observar pantallas seguras con operador. En paralelo, decidir aprovechamiento de las dos bases y especificar venta durable/restauración antes de autorizar nuevas dependencias. No iniciar sincronización real ni reescribir el POS por esta revisión.
''')
add('Documentacion/CONTINUIDAD_CODEX.md',f'''# Continuidad Codex — revisión 11/11/2026

1. Leer AGENTS de raíz, CONTEXTO_COMPLETO_PROYECTO histórico y Documentacion/CONTEXTO_MAESTRO_DONDE_MONIN.md. Después MATRIZ_DECISIONES, ESTADO_PROTOTIPO y este informe. La raíz copiada es la raíz de trabajo; no usar rutas del Lenovo como configuración.
2. Fuentes A/B recuperadas. A está en escritorio real y su hash consta en `{REL}/fuentes_externas.json`. Lecturas adicionales solo de documentos del producto PINGESO; MODULO y bases/secretos excluidos. No dar por auditado el código Go.
3. No rehacer la investigación: los documentos de mapa/módulos distinguen inventario documental de observación. No hay módulos de negocio locales verificados. Eleventa registro 5.50.05.2517 / archivo 5.50.5.25; Lenovo histórico 5.00.29.1881 / 5.0.29.18. PID/handle son efímeros.
4. Pruebas actuales en `{REL}/Verificacion`; Probar=0, GUI=0, 19 aserciones PASS y 3 botones/UIA propia. Fuentes del POS originales intactas. Apariencia/cobro modal/periféricos pendientes. No repetir tests por rutina si no cambia código o entorno relevante.
5. Herramientas/InspectorEleventa/Continuidad contiene copia fiel de consulta nativa original y scripts; compilada con Framework existente. Consultas E en Evidencias/Continuidad_20261111: 020100-88fa0c2e y 020109-5cb2f588. Default, inspector Medium, Eleventa High; árbol Window/TitleBar solamente. No atribuirlo ahora al escritorio aislado del Lenovo. No elevar ni reiniciar Eleventa para probar otra hipótesis.
6. No se efectuó escritura Eleventa: catálogo real declarado, sin entorno/restore certificado. PruebasEleventa lista precondiciones y casos NO VERIFICADOS. Obtener entorno ficticio por procedimiento autorizado antes de ensayar operaciones; no copiar bases comerciales.
7. WinForms es demo en memoria; Go es antecedente distinto con persistencia documentada, no offline independiente comprobado. Mantener ambos. Propuesta técnica local SQLite/outbox/API/PostgreSQL/panel web sin implementar; selección de proveedor/licencia/compatibilidad aún pendiente.
8. Resolver con cliente reserva/reportes/pack/negativos/turnos/permisos; con equipo semestre y primer incremento. BACKLOG_DESARROLLO ordena acciones, sin compromisos inventados. No instalar, conectar o desplegar sin autorización expresa.
9. Preservar ESTADO_DESARROLLO.md y AGENTS raíz: la actualización de estado está en Documentacion/ESTADO_DESARROLLO.md. Esta revisión no altera reglas permanentes. Documentos nuevos se generan con script que rehúsa sobrescribir. Para otra revisión usar carpeta/nombres nuevos; no volver a ejecutarlo sobre estos destinos.

IVA demo por venta difiere del redondeo por línea documentado en Go; no resolver copiando fórmula. Reserva, contenido e impuesto final son conceptos distintos. No existe aceptación tributaria o comercial. Logs técnicos y fuentes externas son privados para trabajo local; revisar antes de compartir.
''')

# Anclajes solicitados en raíz: nombres inexistentes, remiten a una sola versión vigente.
for name in ['INFORME_FINAL_ANALISIS_ELEVENTA','CONTEXTO_MAESTRO_DONDE_MONIN','BACKLOG_DESARROLLO','CONTINUIDAD_CODEX']:
    add(name+'.md',f'# {name.replace("_", " ")}\n\nRevisión de consolidación del 11/11/2026: [documento completo](Documentacion/{name}.md). Los documentos previos permanecen intactos. Para el estado actual ver [revisión de estado](Documentacion/ESTADO_DESARROLLO.md).')

conflicts=[p for p in docs if (ROOT/p).exists()]
if conflicts:
    raise SystemExit('No se sobrescribe: '+', '.join(conflicts))
for path,text in docs.items():
    p=ROOT/path
    p.parent.mkdir(parents=True,exist_ok=True)
    with p.open('x',encoding='utf-8',newline='\n') as f:
        f.write(text)
print(f'Documentos nuevos: {len(docs)}')
