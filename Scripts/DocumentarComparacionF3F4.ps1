# Genera revision aditiva desde archivos existentes; no consulta procesos ni ventanas.
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $root
$aPath='Evidencias/Automatizacion_20261111_024602_0c9c38/native.json'
$bPath='Evidencias/Automatizacion_20261111_030146_973966/native.json'
$cPath='Evidencias/Automatizacion_cambio_20261111_030454_023e68.json'
$destinations=@('Documentacion/ANALISIS_COMPARACION_F3_F4.md','Documentacion/MAPA_INVENTARIO_ELEVENTA.md','Documentacion/ESTADO_MODULOS_ELEVENTA.md')
foreach($p in $destinations){if(Test-Path -LiteralPath $p){throw "No sobrescribir: $p"}}
$folder=Join-Path $root ('Evidencias/AnalisisF3F4_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N').Substring(0,6))
New-Item -ItemType Directory -Path $folder | Out-Null
$protected=@(Get-ChildItem Evidencias -File -Recurse | Where-Object {!$_.FullName.StartsWith($folder+'\')})
$hashes=@($protected | Get-FileHash -Algorithm SHA256)
$hashes | ConvertTo-Json -Depth 3 | Set-Content -Encoding UTF8 (Join-Path $folder 'hashes_evidencias_antes.json')
$a=Get-Content -LiteralPath $aPath -Raw -Encoding UTF8 | ConvertFrom-Json
$b=Get-Content -LiteralPath $bPath -Raw -Encoding UTF8 | ConvertFrom-Json
$c=Get-Content -LiteralPath $cPath -Raw -Encoding UTF8 | ConvertFrom-Json
if($a.target.pid -ne $b.target.pid -or $a.target.sessionId -ne $b.target.sessionId -or $a.target.imagePath -ne $b.target.imagePath -or $a.selectedWindow.handle -ne $b.selectedWindow.handle -or $a.selectedWindow.class -ne $b.selectedWindow.class){throw 'Correlacion incompatible'}
$first=@{}; foreach($n in $a.children){$first[[string]$n.handle]=$n}
$second=@{}; foreach($n in $b.children){$second[[string]$n.handle]=$n}
$inventory=@{}
function Add-Inventory($handle){
    $node=$second[[string]$handle]
    if(!$node -or $inventory.ContainsKey([string]$handle)){throw 'Arbol invalido'}
    $inventory[[string]$handle]=$node
    foreach($child in $b.children | Where-Object {$_.parent -eq $handle}){Add-Inventory $child.handle}
}
Add-Inventory 1114974
$on=@();$off=@();$enabled=@();$bounds=@();$parent=@();$classes=@();$added=@();$removed=@()
foreach($n in $b.children){
    $key=[string]$n.handle
    if(!$first.ContainsKey($key)){$added+=,$n;continue}
    $old=$first[$key]
    if($old.visible -ne $n.visible){if($n.visible){$on+=,$n}else{$off+=,$n}}
    if($old.enabled -ne $n.enabled){$enabled+=,$n}
    if(($old.bounds|ConvertTo-Json -Compress) -ne ($n.bounds|ConvertTo-Json -Compress)){$bounds+=,$n}
    if($old.parent -ne $n.parent){$parent+=,$n}
    if($old.class -ne $n.class){$classes+=,$n}
}
foreach($n in $a.children){if(!$second.ContainsKey([string]$n.handle)){$removed+=,$n}}
$recomputed=@{}
foreach($n in @($on)+@($off)+@($enabled)+@($bounds)+@($parent)+@($classes)+@($added)+@($removed)){$recomputed[[string]$n.handle]=$true}
if($recomputed.Count -ne $c.changes.Count){throw 'Conteo de comparador no coincide'}
foreach($change in $c.changes){
    $key=[string]$change.handle
    if(!$recomputed.ContainsKey($key)){throw 'Handle de comparador inesperado'}
    if($change.change -eq 'added'){if($first.ContainsKey($key) -or !$second.ContainsKey($key)){throw 'Alta incorrecta'};continue}
    if($change.change -ne 'changed'){throw 'Tipo de cambio inesperado'}
    $fields=@(foreach($f in 'parent','class','visible','enabled','bounds'){if(($first[$key].$f|ConvertTo-Json -Compress) -ne ($second[$key].$f|ConvertTo-Json -Compress)){$f}})
    if(($fields -join ',') -ne ($change.fields -join ',')){throw 'Campos de comparador no coinciden'}
}
$scan=@(Get-ChildItem Evidencias -Filter resumen.json -Recurse | ForEach-Object {
    $s=Get-Content $_.FullName -Raw -Encoding UTF8|ConvertFrom-Json
    if($s.screenDeclaredByOperator -in @('F3_PRODUCTOS','F4_INVENTARIO')){
        $native=Join-Path $_.DirectoryName 'native.json'
        $r=@($s.results|Where-Object {$_.mode -eq 'native'})
        [pscustomobject]@{file=$_.FullName;screen=$s.screenDeclaredByOperator;timestamp=$s.timestamp;valid=($r.Count -eq 1 -and $r[0].exitCode -eq 0 -and !$r[0].timeout -and $r[0].jsonPresent -and (Test-Path -LiteralPath $native))}
    }
})
$scan | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $folder 'seleccion_capturas.json')
foreach($screen in 'F3_PRODUCTOS','F4_INVENTARIO'){
    $latest=$scan|Where-Object {$_.screen -eq $screen -and $_.valid}|Sort-Object {[datetimeoffset]$_.timestamp} -Descending|Select-Object -First 1
    $expected=if($screen -eq 'F3_PRODUCTOS'){$aPath}else{$bPath}
    if((Split-Path $latest.file -Parent) -ne (Split-Path (Join-Path $root $expected) -Parent)){throw 'La seleccion ya no es la mas reciente'}
}
function Write-New($path,$content){[IO.File]::WriteAllText((Join-Path $root $path),$content,(New-Object Text.UTF8Encoding($false)))}
$hashTable=(@($aPath,$bPath,$cPath)|ForEach-Object {"| $_ | $((Get-FileHash -LiteralPath $_).Hash) |"}) -join "`n"
$changeTable=(@($c.changes|Sort-Object {[long]$_.handle}|ForEach-Object {
    $change=$_;$key=[string]$change.handle
    $details=if($change.change -eq 'added'){"alta en enumeracion; visible=$($second[$key].visible); padre=$($second[$key].parent)"}else{(@($change.fields|ForEach-Object {"${_}: $($first[$key].$_|ConvertTo-Json -Compress) → $($second[$key].$_|ConvertTo-Json -Compress)"})) -join '; '}
    "| $key | $($change.class) | $($change.change) | $details |"
})) -join "`n"
$geometry=(@($bounds|ForEach-Object {"| $($_.handle) | $($_.class) | [$($first[[string]$_.handle].bounds -join ',')] | [$($_.bounds -join ',')] |"})) -join "`n"
$enableTable=(@($enabled|ForEach-Object {"| $($_.handle) | $($_.class) | $($_.parent) | $($first[[string]$_.handle].enabled) → $($_.enabled) |"})) -join "`n"
$analysis=@"
# Análisis comparativo F3 Productos / F4 Inventario

Revisión aditiva del 11/11/2026. Solo archivos existentes; no se ejecutó el inspector ni se consultó Eleventa. Se ejecutó CompararCapturas.ps1 con salida 0: **73 diferencias por handle** (21 agregados y 52 existentes modificados).

## Selección y procedencia

- A, F3 más reciente válida: [native.json](../$aPath) y [resumen.json](../Evidencias/Automatizacion_20261111_024602_0c9c38/resumen.json).
- B, F4 válida: [native.json](../$bPath) y [resumen.json](../Evidencias/Automatizacion_20261111_030146_973966/resumen.json).
- [Comparación nueva](../$cPath). No reemplaza comparaciones anteriores.
- F3 anterior: Automatizacion_20261111_024204_1e58e9; se descartó por existir una posterior válida. Se revisaron todas las etiquetas F3/F4 de resumen.json; salida native=0, timeout=false y JSON presente en A y B.

| Dato | A: F3 | B: F4 |
|---|---|---|
| timestampUtc | $($a.timestampUtc) | $($b.timestampUtc) |
| Hora local -03:00 | 02:46:02 | 03:01:46 |
| PID / sesión Windows | 20648 / 1 | 20648 / 1 |
| Ejecutable verificado por inspector | C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe | misma ruta |
| Ventana seleccionada / clase / parent | 1378186 / TfrmPrin / 2230040 | igual |
| Escritorio / estación | Default / WinSta0 | igual |
| Principal | visible y habilitada; maximizada; no minimizada | igual |
| Rectángulo principal | [0,0,1920,1080] | igual |
| Descendientes / limited | 167 / false | 188 / false |
| Trabajador native | exitCode=0; timeout=false; 133 ms | exitCode=0; timeout=false; 148 ms |

Mismo PID, ruta, formulario y sesión Windows: verificado en los registros. La continuidad de instancia es compatible con el intervalo de unos 15 min 44 s y los mismos 167 handles/clases/padres conservados, pero no queda certificada: falta hora de inicio/identificador de instancia y no existe grabación continua. Los handles y PID son reutilizables. sessionId no identifica sesión comercial. El comparador solo exige PID y HWND; esta revisión comprueba además los restantes metadatos. La versión 5.50 del contexto no se midió en estos JSON.

## Clasificación de diferencias

| Categoría | Cantidad |
|---|---:|
| Nuevos en enumeración | $($added.Count) |
| Retirados | $($removed.Count) |
| Existentes que pasan a visibles | $($on.Count) |
| Existentes que pasan a ocultos | $($off.Count) |
| Cambios enabled | $($enabled.Count) |
| Cambios bounds | $($bounds.Count) |
| Cambios parent | $($parent.Count) |
| Cambios class | $($classes.Count) |

Los 47 cambios visible son del subárbol Productos: pasan true → false. No hay controles preexistentes que pasen false → true. Inventario aporta 21 altas: $(@($added|Where-Object {$_.visible}).Count) visibles y $(@($added|Where-Object {!$_.visible}).Count) ocultas. Al no existir en A no se presentan como cambios false → true. Alta significa primera presencia en esta enumeración, sin certificar instante de creación. La nueva rama amplía la jerarquía; ningún control conservado cambia de padre.

Los 52 controles modificados se desglosan en 47 de visibilidad, 2 de habilitación y 3 de geometría, sin solapamiento en este par. El total 73 no cuenta funciones ni acciones. IsWindowVisible depende también de ancestros: ocultar un formulario afecta a sus descendientes sin 47 acciones independientes.

### Habilitación

| HWND | Clase | Padre | A → B |
|---|---|---|---|
$enableTable

Son botones comunes de navegación, fuera del subárbol Inventario; no asignarles F3/F4 por estado o posición sin etiquetas. El cambio es compatible con selección de módulo, pero no prueba permisos o acción.

### Geometría

| HWND | Clase | A | B |
|---|---|---|---|
$geometry

Rectángulos left/top/right/bottom de GetWindowRect, en coordenadas de pantalla; no x/y/ancho/alto ni mediciones independientes de DPI. Cambios de geometría no prueban reglas comerciales. El orden de enumeración tampoco equivale a cambio de padre o de orden Z.

## Registro íntegro de los 73 cambios

| HWND | Clase | Cambio | Detalle A → B |
|---|---|---|---|
$changeTable

## Contraste documental y alcance

El [análisis F1/F3](ANALISIS_COMPARACION_F1_F3.md) ya documenta TfrmProductos con 53 nodos, de los que 47 estaban visibles; ahora esos 47 se ocultan. TfrmVentas continúa oculto. La nueva clase TfrmInventario y su ascendencia aportan evidencia estructural independiente de Screen, que sigue siendo una declaración manual.

[MODULOS_Y_SUBMODULOS](MODULOS_Y_SUBMODULOS.md), EF08, e [INVENTARIO_FUNCIONAL_ELEVENTA](../INVENTARIO_FUNCIONAL_ELEVENTA.md), EF08, enumeran agregar/ajustar, bajos, reporte, movimientos y kardex como antecedentes documentales. Los siete botones, campo compuesto y árbol/lista de Inventario son compatibles con una interfaz de esas capacidades en términos generales; no permiten mapear cada botón ni acreditar esas funciones. No se reconsultaron fuentes externas: el contraste usa exclusivamente documentación local existente.

El detalle jerárquico y los pendientes están en [MAPA_INVENTARIO_ELEVENTA](MAPA_INVENTARIO_ELEVENTA.md); el plan de continuidad en [ESTADO_MODULOS_ELEVENTA](ESTADO_MODULOS_ELEVENTA.md). DM-RF04 sigue candidato por validar; esta revisión no aprueba requisitos ni cambia el POS.

## Integridad y límites

| Archivo | SHA256 |
|---|---|
$hashTable

limited=false indica que no se alcanzó el límite de enumeración; no garantiza cobertura de controles sin HWND ni instantánea atómica. visible=true no certifica foco, ausencia de oclusión o dibujo correcto. enabled=true puede coexistir con visible=false. No se leyeron títulos, valores, filas, columnas ni datos comerciales. Estas muestras native no actualizan los límites históricos de UIA/MSAA ni acreditan reglas, guardado o accesos de usuario. Inspector Medium y Eleventa High en ambas capturas: la lectura nativa funcionó sin elevar.

Los hashes y la comprobación de conservación se guardan en la carpeta de esta revisión: $($folder.Substring($root.Length+1)). El script generador rehúsa sobrescribir estos entregables. CompararCapturas.ps1 no se modificó; tampoco fuentes del inspector, evidencias históricas o prototipo.
"@
Write-New $destinations[0] $analysis
$treeLines=New-Object 'System.Collections.Generic.List[string]'
function Render-Tree($handle,$depth){
    $n=$second[[string]$handle]
    $treeLines.Add(('  '*$depth)+"$($n.class) HWND=$handle V=$($n.visible) E=$($n.enabled) [$($n.bounds -join ',')]")
    foreach($child in $b.children|Where-Object {$_.parent -eq $handle}){Render-Tree $child.handle ($depth+1)}
}
Render-Tree 1114974 0
$tree=$treeLines -join "`n"
$nodeTable=(@($inventory.Values|Sort-Object handle|ForEach-Object {"| $($_.handle) | $($_.parent) | $($_.class) | $($_.visible) | $($_.enabled) |"})) -join "`n"
$map=@"
# Mapa estructural de Inventario de Eleventa

Revisión 11/11/2026. Fuente: [F4 native](../$bPath). Inventario identificado por clase **TfrmInventario, HWND 1114974**, visible y habilitado, dentro de TfrmPrin 1378186. Su subárbol tiene **21 nodos: raíz y 20 descendientes**, todos nuevos respecto a [F3](../$aPath).

Ascendencia comprobada por parent: TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → TfrmInventario 1114974. Productos 657568 y Ventas 395286 son ramas hermanas ocultas en F4; no pertenecen a Inventario. TApplication 2230040 es parent/owner superior reportado de la principal, no el formulario funcional seleccionado.

Inventario ocupa [2,108,1918,1051], igual zona funcional que Productos: 1916 × 943. Todas las relaciones de este árbol vienen de parent, no del orden de enumeración.

## Árbol completo del subárbol Inventario

V=visible, E=enabled. Se conserva el orden de enumeración solo como presentación. Las etiquetas funcionales están omitidas.

~~~text
$tree
~~~

## Tipos y asignación segura

| Grupo | Evidencia técnica | Interpretación y límite |
|---|---|---|
| Formulario | TfrmInventario 1114974 | Asociación estructural a Inventario, reforzada por Screen del operador |
| Botones | TdxButton 2032750, 1182226, 461192, 1836080, 5111882, 395660 en TGPanel 1902660 | Seis visibles/habilitados en barra; etiquetas y acciones exactas pendientes |
| Botón adicional | TdxButton 3147678 en TGPanel 395774 | Séptimo botón; oculto por la rama de pestaña no presentada |
| Campo de edición | TEdit 330242 dentro de TFlatPanel 395682 y TBambuCodigoBarras 1115940 | Visible/habilitado. Clase compuesta sugiere entrada de código de barras; etiqueta, finalidad exacta y validación no verificadas; sin contenido leído |
| Tabla/lista candidata | TVirtualStringTree 526772 | Existe y está oculta; candidato a árbol/lista tabular. Columnas, filas, saldos y propósito no verificados |
| Paneles | TGPanel 2427318, 1902660, 1116448, 395774; TFlatPanel 1247402, 395682, 658172 | Siete contenedores (cuatro TGPanel y tres TFlatPanel); dos ocultos: 395774 y 658172 |
| Contenedor de pestañas | TPageControl 395790 | Visible; no se consultó índice de selección |
| Pestañas | TTabSheet 788710 visible y 1247684 oculta | Dos páginas detectadas, nombres/acciones pendientes; visibilidad no prueba pulsación o foco |

Total: 1 formulario + 7 botones + 7 paneles + 1 contenedor de pestañas + 2 páginas + 1 componente compuesto de código + 1 edición + 1 árbol/lista = 21. Hay 16 nodos visibles y 5 ocultos; los 21 tienen enabled=true. Los cinco ocultos son TTabSheet 1247684, TGPanel 395774, TdxButton 3147678, TFlatPanel 658172 y TVirtualStringTree 526772. No son funciones ausentes ni errores por estar ocultos.

## Registro de pertenencia

| HWND | Padre | Clase | Visible | Enabled |
|---|---|---|---|---|
$nodeTable

## Contraste y funciones pendientes

El inventario documental EF08 describe agregar/ajustar existencias, inventario bajo, reporte, movimientos y kardex. Estas clases no permiten convertir siete botones en siete funciones: no se capturaron nombres, encabezados ni páginas adicionales. Dos páginas técnicas no prueban que existan exactamente dos submódulos funcionales. La lista oculta no prueba un reporte consultado.

| Función o dato | Estado actual | Validación que falta |
|---|---|---|
| Vista principal Inventario | Estructura local verificada | Etiquetas genéricas, foco y relación acción/estado por observación manual segura |
| Entrada/búsqueda por código | Inferencia por clase compuesta + TEdit | Etiqueta y comportamiento; no introducir códigos reales ni ejecutar búsqueda como prueba |
| Agregar existencias | Documentada, sin correspondencia local | Botón exacto, campos, cantidades y efecto; requiere entorno ficticio autorizado |
| Ajustar existencias | Documentada, sin correspondencia local | Motivo, permisos, signo, auditoría, efecto y errores; no ensayar sobre stock real |
| Inventario bajo | Documentada | Acceso, encabezados/filtros sin valores; regla y umbral exactos pendientes |
| Reporte de inventario / exportación | Documentada | Asociación a página/tabla, columnas y control activo; no exportar información comercial |
| Movimientos / kardex | Documentada | Navegación, filtros y columnas; trazabilidad de operaciones no probada |
| Control de stock por producto | Documentado | Opciones, unidades y dependencia de Producto; no editar configuración |
| Negativos y mínimos/máximos | Pendiente | Reglas concretas, mensajes y permisos; no inferir máximos a partir de mínimos documentados |
| Kits/packs, granel y devoluciones | Pendiente | Consumo por componente, unidades y compensaciones, con casos ficticios futuros |
| Permisos, errores y persistencia | No verificados | Roles, denegaciones, límites y guardado; lectura estructural no los demuestra |

No se requiere desarrollar otro inspector. Continuidad y comandos en [ESTADO_MODULOS_ELEVENTA](ESTADO_MODULOS_ELEVENTA.md). No se modificó el catálogo, inventario o ventas. No se implementaron funciones del POS.
"@
Write-New $destinations[1] $map
$status=@'
# Estado de módulos Eleventa y procedimiento siguiente

Revisión aditiva 11/11/2026. Actualiza el estado funcional mediante anexo; no sustituye resultados históricos. La comparación F3/F4 produjo 73 diferencias por handle con CompararCapturas.ps1, salida 0. Evidencia local estructural no equivale a validación comercial.

| Módulo / Screen | Evidencia local disponible | Estado funcional y siguiente comprobación |
|---|---|---|
| Ventas / F1_VENTAS | TfrmVentas visible en comparación F1/F3 anterior | Estructura verificada; etiquetas y reglas comerciales pendientes; no cobrar |
| Productos / F3_PRODUCTOS | TfrmProductos 657568: 53 nodos, 47 visibles en F3 y ocultos en F4 | Estructura verificada; campos y acciones exactos pendientes; sin editar |
| Inventario / F4_INVENTARIO | TfrmInventario 1114974: 21 nodos, 16 visibles, 5 ocultos | Vista estructural verificada; funciones EF08 siguen pendientes según mapa |
| Créditos / F2_CREDITOS | Antecedente documental EF05 | Prioridad 3; solo estructura segura, sin cuentas, saldos, clientes ni abonos |
| Clientes / CLIENTES | Presencia de TfrmClientesNuevo oculta en F4 | Presencia de clase no verifica pantalla presentada ni funcionamiento; prioridad 3 sin datos personales |
| Corte / CORTE | Antecedente documental EF10 | Prioridad 2; estructura segura de consulta; no cerrar/abrir turno ni extraer importes |
| Reportes / REPORTES | Antecedente documental EF11 | Prioridad 1; identificar acceso y estructura si no exige exportar ni leer datos reales |
| Compras / COMPRAS | Antecedente documental EF09 | Prioridad 4; no órdenes, recepción, cancelación o cambios de stock |
| Facturas / FACTURAS | Antecedente documental EF13 | Prioridad 4; no emisión, cancelación, timbrado ni datos fiscales |
| Configuración / CONFIGURACION | Antecedente documental EF12 | Prioridad 5; solo etiquetas seguras; sin cambios, secretos, respaldo/restauración o conexiones |
| Servicios opcionales | Antecedente documental EF14; sin identificador Screen propio | Documentación local primero; mantener SIN_CONTEXTO para estado no representado, con nota genérica; no activar servicios |

Prioridades de inspección propuestas, no funcionalidades aprobadas del POS. Corte queda después de Reportes por su proximidad a operaciones de caja. Si el acceso seguro no es posible se documenta el bloqueo y se pasa al siguiente módulo. Las denominaciones Screen no garantizan que exista un acceso del mismo nombre en esta versión. No se inventan atajos de teclado.

## Procedimiento con el inspector existente

1. Revisar restricciones y README de Diagnostico. Trabajar desde la raíz en Windows PowerShell normal, sin administrador. Eleventa debe estar abierto por su operador; no iniciarlo, reiniciarlo o cambiar su integridad. No continuar si hay venta, solicitud de acceso/fondo, edición o diálogo dudoso. Mantener intacto el estado.
2. Identificar PID vigente y elegir manualmente el proceso autorizado; no reutilizar 20648 o 1378186 como constantes. Descubrir ventanas con el comando siguiente. Revisar topWindows de windows.json de la nueva carpeta, clase, estado y contexto visual seguro. No elegir MainWindowHandle automáticamente: puede apuntar a TApplication.

```powershell
Get-Process Abarrotes | Select-Object Id,MainWindowHandle
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID -Mode windows -Screen SIN_CONTEXTO
```

3. El operador presenta manualmente el módulo solo si es navegación de lectura segura. No usar botones de agregar/guardar/ajustar/recibir/emitir/cerrar turno, exportar, imprimir o enviar. No introducir valores de prueba sobre datos reales. Registrar nota local con hora, Screen, ruta genérica de navegación y ausencia de operación en curso, sin datos personales/comerciales. Si una vista expone información sensible o exige operación, dejarla pendiente. El inspector omite títulos/valores; no añadir capturas libres para suplirlos.
4. Elegir handle vigente verificado por clase y contexto; cada ejecución valida pertenencia PID y ruta permitida. Capturar un solo modo native para mantener bajo consumo. Ejemplo para la próxima vista segura de Reportes, sustituyendo ambos marcadores por números actuales:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID -WindowHandle NUMERO_HANDLE -Mode native -Screen REPORTES
```

5. Para los demás módulos cambiar únicamente Screen por CORTE, F2_CREDITOS, CLIENTES, COMPRAS, FACTURAS o CONFIGURACION según lo que el operador ya abrió. F1_VENTAS, F3_PRODUCTOS, F4_INVENTARIO y SIN_CONTEXTO siguen admitidos. Screen es una declaración, nunca activa botones ni navega. Sin handle el script solo descubre ventanas.
6. Conservar cada carpeta única. Revisar resumen.json: modo native, exitCode=0, timeout=false, jsonPresent=true y archivo realmente presente/legible. Revisar en native.json ruta, PID, sessionId, clase/handle de principal, desktop/estación, visible y minimized, children y limited. No considerar exitCode=0 una certificación funcional. No elevar ante fallos UIA/MSAA ni crear otro inspector.
7. Comparar contra la captura anterior solo cuando coincidan PID, ruta, sesión Windows y formulario. El comparador exige únicamente PID/handle: revisar los demás datos manualmente. Si cambió el HWND principal o el proceso, no forzar el comparador ni editar capturas; registrar correlación manual. No certificar continuidad absoluta sin datos de inicio de instancia. Para capturas compatibles:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\CompararCapturas.ps1 -Before RUTA_ABSOLUTA_NATIVE_ANTES -After RUTA_ABSOLUTA_NATIVE_DESPUES
```

Ambos archivos deben estar dentro de Evidencias. Registrar salida y exit code; el comparador genera archivo nuevo. Separar altas/bajas, visibilidad, habilitación, geometría y parent. Anotar qué formulario está visible y qué hermano queda oculto; construir árbol por parent. Si es seguro, una captura de retorno presentada manualmente puede reforzar la reversibilidad sin ejecutar operaciones comerciales.
8. Documentar por separado clases/handles verificables, etiquetas genéricas observadas por operador, funciones documentales y reglas pendientes. No inferir acciones por coordenadas ni asignar nombres de columnas a TVirtualStringTree. Pruebas transaccionales esperan un entorno independiente ficticio y autorización; no modificar catálogo, ventas, existencias ni datos de Eleventa.

Bypass afecta solo al proceso PowerShell, no cambia políticas persistentes. Los módulos pueden reutilizar formularios o crear otros: registrar la diferencia sin inventar compatibilidad. Las capturas native no resuelven por sí solas los límites históricos UIA/MSAA.

## Información que quedó verificada y pendientes

Mismos metadatos de proceso/sesión/formulario en F3/F4; principal visible/no minimizada; Productos pasa a oculto; Inventario aparece como rama nueva visible; 7 botones, 1 edición dentro de componente de código, 1 árbol/lista oculto, 7 paneles, 1 contenedor de pestañas y 2 páginas. No se probaron pulsaciones, foco, etiquetas comerciales, columnas, reglas, permisos, movimientos o persistencia.

Los requisitos propios, incluidos DM-RF04 de inventario y los relativos a packs, auditoría y sincronización, mantienen su estado previo de propuesta o pendiente de validación. La facilidad de uso, tres locales, operación offline y consulta desde Mac conservan su trazabilidad anterior; esta inspección no implementa ni aprueba funciones.

Referencias locales: [análisis F3/F4](ANALISIS_COMPARACION_F3_F4.md), [mapa de Inventario y pendientes](MAPA_INVENTARIO_ELEVENTA.md), [análisis previo F1/F3](ANALISIS_COMPARACION_F1_F3.md), [módulos documentales](MODULOS_Y_SUBMODULOS.md), [requerimientos](REQUERIMIENTOS_FUNCIONALES.md) y [plan anterior](PLAN_ANALISIS_MODULOS.md). No se consultaron servicios externos.
'@
Write-New $destinations[2] $status
$annex=@'


## Anexo de continuidad F3/F4 — 11/11/2026

La revisión posterior incorpora evidencia estructural de Inventario: TfrmInventario 1114974 visible bajo TfrmPrin 1378186, PID 20648, sesión Windows 1. F3 más reciente válida: Automatizacion_20261111_024602_0c9c38; F4: Automatizacion_20261111_030146_973966. CompararCapturas.ps1 terminó con salida 0 y 73 diferencias: 21 altas, 47 controles de Productos que pasan a ocultos, 2 cambios de habilitación y 3 de geometría; sin bajas o cambios de padre/clase entre controles conservados. Inventario tiene 21 nodos (16 visibles y 5 ocultos); no se verificaron sus acciones comerciales.

Este anexo actualiza el estado estructural previo; conserva el alcance histórico de los apartados anteriores. EF08 ahora tiene vista local estructural verificada, mientras agregar/ajustar, bajos, reportes, movimientos/kardex, permisos y reglas siguen pendientes. No cambia la aprobación de requisitos del POS.

Detalle y siguiente procedimiento: [ANALISIS_COMPARACION_F3_F4](ANALISIS_COMPARACION_F3_F4.md), [MAPA_INVENTARIO_ELEVENTA](MAPA_INVENTARIO_ELEVENTA.md) y [ESTADO_MODULOS_ELEVENTA](ESTADO_MODULOS_ELEVENTA.md). No se modificaron evidencias anteriores ni se consultó Eleventa en esta revisión.
'@
$annexPaths=@('Documentacion/ESTADO_INSPECCION_FUNCIONAL.md','Documentacion/MODULOS_Y_SUBMODULOS.md','Documentacion/PLAN_ANALISIS_MODULOS.md')
foreach($path in $annexPaths){
    $full=Join-Path $root $path
    $before=[IO.File]::ReadAllBytes($full)
    Copy-Item -LiteralPath $full -Destination (Join-Path $folder ([IO.Path]::GetFileName($full)+'.antes'))
    [IO.File]::AppendAllText($full,$annex,(New-Object Text.UTF8Encoding($false)))
    $after=[IO.File]::ReadAllBytes($full)
    for($i=0;$i -lt $before.Length;$i++){if($before[$i] -ne $after[$i]){throw 'Contenido previo alterado'}}
}
foreach($h in $hashes){if((Get-FileHash -LiteralPath $h.Path -Algorithm SHA256).Hash -ne $h.Hash){throw "Evidencia anterior alterada: $($h.Path)"}}
@("Comparador ejecutado previamente: exit code 0; $($c.changes.Count) cambios",'Conteo y campos de los 73 cambios recalculados y cotejados: PASS',"Subarbol Inventario: $($inventory.Count) nodos",'Seleccion de capturas mas recientes validas: PASS',"Conservacion SHA256 de $($hashes.Count) archivos de evidencia previos: PASS",'Contenido anterior de los tres informes anexados conservado byte a byte: PASS','No se ejecuto inspector ni se consulto Eleventa.') | Set-Content -Encoding UTF8 (Join-Path $folder 'verificacion.txt')
Get-Content (Join-Path $folder 'verificacion.txt')
Write-Output "REVISION=$folder"
