$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Set-Location $root
$ap='Evidencias/Automatizacion_20261111_024544_5b98a9/native.json'
$bp='Evidencias/Automatizacion_20261111_024602_0c9c38/native.json'
$cp='Evidencias/Automatizacion_cambio_20261111_024614_8a404f.json'
$a=Get-Content $ap -Raw -Encoding UTF8|ConvertFrom-Json
$b=Get-Content $bp -Raw -Encoding UTF8|ConvertFrom-Json
$c=Get-Content $cp -Raw -Encoding UTF8|ConvertFrom-Json
$destinations=@('Documentacion/ANALISIS_COMPARACION_F1_F3.md','Documentacion/MAPA_CONTROLES_ELEVENTA.md','Documentacion/ESTADO_INSPECCION_FUNCIONAL.md')
foreach($p in $destinations){if(Test-Path $p){throw "No sobrescribir: $p"}}
$ix=@{};$iy=@{}
foreach($n in $a.children){$ix[[string]$n.handle]=$n}
foreach($n in $b.children){$iy[[string]$n.handle]=$n}
function Module($n){
 $seen=@{};while($n){if($n.class -like 'Tfrm*'){return $n.class};$key=[string]$n.parent;if($seen.ContainsKey($key)){throw 'Ciclo'};$seen[$key]=$true;$n=$iy[$key]};return 'Comun'
}
function Category($class){
 switch -Regex ($class){
 '^(TdxButton|TFlatRadioButton|TFlatCheckBox|TRzSpinButtons)$' {return 'Botones / seleccion'}
 '^(TEdit|Edit|TFlatEdit|TFlatMemo|TFlatSpinEditFloat|TRzSpinEdit|TBambuCodigoBarras|TFlatComboBox|TAdvListEditor)$' {return 'Campos de entrada candidatos'}
 '^(TVirtualStringTree|TRzCheckList)$' {return 'Tablas / listas candidatas'}
 '^(TRzTabControl|TPageControl|TTabSheet|TRzPageControl|TRzTabSheet)$' {return 'Pestanas / contenedores'}
 'Panel$|^TScrollBox$' {return 'Paneles / contenedores'}
 default {return 'Otros controles'}
 }
}
$sources=@"
## Evidencias y procedencia

- A (F1 declarada): [native.json](../$ap), [resumen.json](../Evidencias/Automatizacion_20261111_024544_5b98a9/resumen.json).
- B (F3 declarada): [native.json](../$bp), [resumen.json](../Evidencias/Automatizacion_20261111_024602_0c9c38/resumen.json).
- C: [comparacion de 82 cambios](../$cp), registrada 02:46:14 -03:00.
- Metodo revisado: [InspectorAvanzado.cs](../Herramientas/InspectorEleventa/Diagnostico/InspectorAvanzado.cs) y [CompararCapturas.ps1](../Herramientas/InspectorEleventa/Diagnostico/CompararCapturas.ps1). Solo se leyeron archivos existentes; no se ejecuto ninguno de estos inspectores ni el comparador.

SHA256 de las fuentes principales (calculados para esta revision):

| Archivo | SHA256 |
|---|---|
"@
foreach($p in @($ap,$bp,$cp)){$sources+="`n| $p | $((Get-FileHash $p -Algorithm SHA256).Hash) |"}
$analysis=@"
# Analisis de comparacion F1 / F3

Revision aditiva del 11/11/2026. Los informes historicos permanecen intactos.

La evidencia demuestra una transicion estructural de Ventas visible a Productos visible, independientemente de las etiquetas Screen. F1 estaba presentada en A en el sentido de visibilidad Win32 de TfrmVentas; no se registro el foco de teclado ni la pulsacion F1. F3 estaba presentada en B en el mismo sentido. No constituye una prueba de operaciones comerciales ni una grabacion continua de la navegacion.

$sources

## Seleccion y correlacion

Se buscaron todas las etiquetas en los resumen.json existentes. F1 tambien aparece en 024102_632d0c y 024515_09af12; F3 en 024204_1e58e9. Las capturas A/B son las mas recientes para cada etiqueta y C las referencia expresamente. No se eligieron por nombre de carpeta solamente.

| Dato | A | B |
|---|---|---|
| timestampUtc | $($a.timestampUtc) | $($b.timestampUtc) |
| Hora Chile (-03:00) | 02:45:45 | 02:46:02 |
| PID / nombre / sesion | 20648 / Abarrotes / 1 | 20648 / Abarrotes / 1 |
| Ejecutable | Program Files (x86)/AbarrotesPDV/Abarrotes.exe | misma ruta |
| Ventana elegida | TfrmPrin 1378186 | TfrmPrin 1378186 |
| Ventana de aplicacion / parent reportado | 2230040 | 2230040 |
| Escritorio / estacion | Default / WinSta0 | Default / WinSta0 |
| Principal | visible=true, enabled=true, maximized=true, minimized=false | igual |
| Rectangulo principal | [0,0,1920,1080] | igual |
| Descendientes / limited | 167 / false | 167 / false |
| Resultado del trabajador | exitCode=0, sin timeout | exitCode=0, sin timeout |

Mismo PID, formulario, ruta y sesion Windows: VERIFICADO en ambos registros. Continuidad de la misma instancia: fuertemente compatible por el intervalo de unos 17 segundos y los mismos 167 handles/clases/padres; no certificada de forma absoluta. Los JSON no incluyen hora de inicio ni identificador de instancia del proceso. sessionId=1 identifica sesion Windows, no una sesion comercial. El comparador solo exige PID y HWND iguales; no valida ruta, inicio o sesion por si mismo. MainWindowHandle apunta a TApplication, no al formulario funcional: no intercambiarlos.

## Resultado de los 82 cambios

| Dimension | Controles afectados |
|---|---:|
| Agregados | 0 |
| Eliminados | 0 |
| Posicion o tamano (bounds) | 0 |
| Visibilidad (visible) | 80 |
| Habilitacion (enabled) | 2 |
| Jerarquia (parent) | 0 |
| Clase | 0 |

Se recalcularon los campos parent/class/visible/enabled/bounds por handle desde A/B y se cotejaron con C. Son 82 controles cambiados, no 82 funciones, pantallas ni operaciones. La enumeracion puede cambiar de orden sin constituir cambio de jerarquia; no se compara orden Z.

Cambios por pertenencia al subarbol (formulario incluido):

| Subarbol | Cambio | Cantidad |
|---|---|---:|
"@
$groups=@($c.changes|ForEach-Object {$n=$iy[[string]$_.handle]; [pscustomobject]@{group=((Module $n)+' / '+($_.fields -join ','))}}|Group-Object group)
foreach($g in $groups){$parts=$g.Name -split ' / ';$analysis+="`n| $($parts[0]) | $($parts[1]) | $($g.Count) |"}
$analysis+=@"


Los cambios de visibilidad de TfrmVentas y sus descendientes frente a TfrmProductos y sus descendientes son los relevantes para identificar el cambio de modulo. No representan 80 acciones independientes: IsWindowVisible depende tambien de la visibilidad de los ancestros. Los controles pueden permanecer creados mientras su modulo esta oculto.

Los dos cambios enabled estan en botones de la barra comun TGPanel 460910: TdxButton 460858 pasa false a true y TdxButton 657480 true a false. Son compatibles con un indicador de modulo seleccionado/deshabilitado, pero sin etiquetas o observacion manual no se asignan definitivamente a F1/F3 ni se interpretan como permisos.

## Registro completo de cambios

V = visible, E = enabled. Valores de origen y destino extraidos de A/B, no inferidos de la etiqueta. Ver el arbol y clasificacion en [MAPA_CONTROLES_ELEVENTA.md](MAPA_CONTROLES_ELEVENTA.md).

| HWND | Clase | Subarbol | Campo | A → B |
|---|---|---|---|---|
"@
foreach($ch in $c.changes|Sort-Object {[long]$_.handle}){foreach($field in $ch.fields){$x=$ix[[string]$ch.handle];$y=$iy[[string]$ch.handle];$analysis+="`n| $($ch.handle) | $($y.class) | $(Module $y) | $field | $($x.$field) → $($y.$field) |"}}
$analysis+=@"


## Geometria y antecedentes

Ambos formularios ocupan [2,108,1918,1051], area 1916 x 943, dentro del mismo contenedor 395384: vistas alternativas sobre la misma zona, sin desplazamiento entre A/B. La barra comun TGPanel 460910 ocupa [1,66,1919,107]; la estructura es compatible con navegacion superior compacta. No se pueden asignar etiquetas por coordenadas. Los rectangulos son left/top/right/bottom de GetWindowRect, no x/y/ancho/alto, ni medidas fisicas independientes de DPI.

[RESULTADOS_INSPECCION_INTERACTIVA](RESULTADOS_INSPECCION_INTERACTIVA.md) ya registro Ventas con 33 nodos y Productos con 53, incluidas sus raices. Se cotejan ahora sus clases y geometria con las muestras historicas en el mapa adjunto. El [diagnostico anterior](DIAGNOSTICO_AUTOMATIZACION_ELEVENTA.md) documento 108 descendientes y principal visible=false; ahora son 167 y principal visible=true. Es una comparacion entre momentos distintos, no 59 altas dentro de estos 82 cambios. El [anexo anterior](ANEXO_CAMBIOS_ESTRUCTURALES_20261111.md) registro solo tres cambios de geometria en otro par, sin probar F1/F3; conserva esa validez historica.

La [especificacion propia](ESPECIFICACION_UI_DONDE_MONIN.md) propone ticket, codigo, campos y navegacion superior: las clases de boton, edicion y lista son compatibles de forma general; no comprueban columnas, nombres, acciones ni reglas propuestas. [FUENTES_Y_EVIDENCIAS](FUENTES_Y_EVIDENCIAS.md) advierte que V01/V02 son referencias de antecedentes, no grabaciones revisadas directamente. No se encontraron archivos png/jpg/jpeg en el arbol local mediante inventario de rutas. Por tanto no se hizo cotejo visual de pixeles o apariencia con capturas originales; la comparacion visual queda NO VERIFICADA. No se recuperaron recursos externos ni imagenes privadas.

## Limites

visible=false significa resultado de IsWindowVisible para esa ventana/cadena de ancestros, no inexistencia, falta de permisos ni modulo inaccesible. visible=true tampoco acredita ausencia de oclusion, foco o contenido correctamente pintado. En A/B la principal esta visible: no debe arrastrarse el diagnostico historico de principal oculta a estas muestras.

El inspector es Medium (RID 8192), no elevado ni restringido; Eleventa High (RID 12288), elevado. La lectura nativa funciono; la diferencia no invalida por si sola estos datos ni prueba que explique toda limitacion UIA/MSAA. No se probo entrada automatica ni se intenta resolver elevando. Estas dos capturas solo son native: no actualizan el resultado historico UIA de Pane genericos ni los errores MSAA E_FAIL.

No hay etiquetas funcionales, valores, filas, columnas, foco, evento de tecla, estado de seleccion de pestanas ni prueba de guardado. Los controles sin HWND pueden faltar. limited=false solo indica que no se alcanzo el limite del enumerador. La enumeracion no es un snapshot atomico. El ejecutable/ruta se verifico por la herramienta existente; no hay hash del binario comercial en A/B para autenticar build. La version 5.50 del contexto no se convierte en metadato medido por estas capturas.
"@
$map=@"
# Mapa de controles Eleventa

Revision estructural 11/11/2026. Roles candidatos por clase nativa, sin semantica comercial confirmada. Arbol completo de TfrmPrin y sus 167 descendientes; no es inventario completo de toda la aplicacion.

$sources

## Clasificacion

Los recuentos incluyen los formularios en Otros. Campos/combo/editores son candidatos de entrada; no se leyo si admiten escritura. Radios y casillas se agrupan con botones de seleccion. TRzCheckList es lista candidata y TVirtualStringTree tabla/lista candidata; no se verificaron columnas. No aparece clase de menu en este arbol: su ausencia no demuestra que no existan menus dibujados o emergentes.

| Subarbol | Categoria | Cantidad |
|---|---|---:|
"@
foreach($module in @('TfrmVentas','TfrmProductos','Comun','TfrmClientesNuevo')){
 $nodes=@($b.children|Where-Object {(Module $_) -eq $module})
 foreach($g in ($nodes|Group-Object {Category $_.class}|Sort-Object Name)){$map+="`n| $module | $($g.Name) | $($g.Count) |"}
}
$map+="`n| Todo el arbol | Menus identificados por clase | 0 |`n`n## Clases por formulario`n`n| Formulario | Clase | Cantidad |`n|---|---|---:|"
foreach($module in @('TfrmVentas','TfrmProductos')){foreach($g in ($b.children|Where-Object {(Module $_) -eq $module}|Group-Object class|Sort-Object Name)){$map+="`n| $module | $($g.Name) | $($g.Count) |"}}
$map+="`n`n## Cotejo con captura historica`n`nReferencia: [native historico](../Evidencias/Automatizacion_20261111_021441_a9299b/native.json). Se comparan handles de la misma maquina como correlacion local, sin asumir identidad permanente.`n`n| Formulario | Nodos actuales | Handles coincidentes historicos | Misma clase | Mismos bounds |`n|---|---:|---:|---:|---:|"
$old=Get-Content Evidencias/Automatizacion_20261111_021441_a9299b/native.json -Raw -Encoding UTF8|ConvertFrom-Json
$oi=@{};foreach($n in $old.children){$oi[[string]$n.handle]=$n}
foreach($module in @('TfrmVentas','TfrmProductos')){
 $ns=@($b.children|Where-Object {(Module $_) -eq $module});$same=0;$cl=0;$geo=0
 foreach($n in $ns){$o=$oi[[string]$n.handle];if($o){$same++;if($o.class -eq $n.class){$cl++};if(($o.bounds -join ',') -eq ($n.bounds -join ',')){$geo++}}}
 $map+="`n| $module | $($ns.Count) | $same | $cl | $geo |"
}
$map+=@"


Coincidencias de geometria/tipo respaldan continuidad estructural; no certifican identidad funcional de cada campo ni transicion en la captura historica oculta.

## Arbol jerarquico completo

Orden por HWND para lectura; no representa orden Tab, Z ni secuencia de acciones. Cada linea contiene clase, HWND, V=A/B y E=A/B, rectangulo de B. En este par todos los bounds y padres coinciden. La jerarquia se reconstruye por parent, no por orden de EnumChildWindows. TfrmPrin esta asociado a TApplication 2230040 como parent/owner reportado; no se representa TApplication como contenedor visual. Ventanas superiores auxiliares de topWindows no se mezclan con los descendientes.

~~~text
"@
function Tree($node,$depth){
 $key=[string]$node.handle;$x=$ix[$key];if(!$x){$x=$a.selectedWindow}
 ('  '*$depth)+$node.class+' #'+$node.handle+' V='+$x.visible+'/'+$node.visible+' E='+$x.enabled+'/'+$node.enabled+' rect=['+($node.bounds -join ',')+']'
 foreach($kid in ($b.children|Where-Object parent -eq $node.handle|Sort-Object handle)){Tree $kid ($depth+1)}
}
$tree=@(Tree $b.selectedWindow 0)
if($tree.Count -ne 168){throw "Arbol incompleto: $($tree.Count)"}
$map+="`n"; $map+=($tree -join "`n")+"`n~~~`n`nTfrmClientesNuevo y auxiliares son presencia estructural; no se verifico su acceso funcional ni se amplia el alcance del producto. Los roles no justifican copiar controles, recursos o implementacion de Eleventa.`n"
$state=@"
# Estado de inspeccion funcional

Revision aditiva 11/11/2026. Complementa los informes historicos sin reescribir sus resultados.

| Comprobacion | Estado | Alcance |
|---|---|---|
| Inspecciones A/B | PASS tecnico corroborado | exitCode 0, JSON presente, sin timeout; no PASS comercial |
| Mismo PID/ruta/sesion Windows/formulario | VERIFICADO | PID 20648, sesion 1, TfrmPrin 1378186 |
| Misma instancia sin reinicio | Compatible; no certificada | Falta hora de inicio/identificador de instancia |
| Ventas presentada en primera captura | VERIFICADO estructuralmente | TfrmVentas visible=true; Productos false; principal visible y no minimizada |
| Productos presentada en segunda captura | VERIFICADO estructuralmente | TfrmProductos visible=true; Ventas false |
| Foco de teclado en F1 / pulsacion F1 o F3 | NO VERIFICADO | No hay foco/evento de entrada; Screen es declaracion |
| Transicion Ventas → Productos | VERIFICADO entre instantaneas | Inversion de visibilidad y 2 botones comunes cambian enabled; no cronologia continua |
| Etiquetas, acciones y reglas comerciales | NO VERIFICADO | Roles por clase; sin lectura de datos o ejecucion de acciones |
| Comparacion visual con imagenes originales | NO VERIFICADO | No hay png/jpg/jpeg locales inventariados; V01/V02 solo antecedentes |
| Otros modulos | Pendiente | Presencia de clase no prueba acceso ni funcionalidad |

La condicion solicitada de marcar F1 como NO VERIFICADO si solo existe la etiqueta no aplica a la visibilidad estructural: A contiene evidencia independiente de TfrmVentas visible y TfrmProductos oculto. Si «activa» exige foco/seleccion visual confirmada por operador, esa acepcion sigue NO VERIFICADA. Falta una nota contemporanea del operador que confirme pantalla Ventas y foco, correlacionada con el ID/hora de captura, sin datos comerciales. No es necesario ejecutar ventas ni abrir cobro para ello.

## Decision para continuar

SI hay evidencia suficiente para continuar la exploracion estructural de otros modulos mediante navegacion manual del operador y el inspector existente. No hay evidencia suficiente para cerrar el inventario funcional, automatizar operaciones ni convertir candidatos del proyecto en requisitos aprobados.

Para cada modulo siguiente: operador presenta manualmente una vista sin operacion en curso; registra nota generica de modulo/ruta y hora, luego captura con herramienta existente desde consola normal. Correlacionar PID, ruta, HWND, sesion y estado principal visible/no minimizado; contrastar formulario visible y ocultamiento del anterior. Repetir captura de retorno permite reforzar reversibilidad. Para certificar continuidad estricta falta un registro autorizado de hora de inicio de proceso; no se creo otro inspector. No elevar permisos ni eludir aislamiento. Si una vista exige editar o ejecutar operacion comercial, dejar pendiente.

Conservar dos niveles separados: mapa tecnico verificable por clases/padres/rectangulos/estados y ficha funcional por etiquetas genericas observadas con seguridad. No asignar «precio», «costo», «guardar» o «cobrar» a un HWND solo por ubicacion o tipo. No leer filas ni valores privados.

## Restricciones vigentes

Los indicadores visible=false de controles inactivos o pestanas ocultas no indican errores automaticamente; visible=true no garantiza foco ni ausencia de oclusion. La integridad sigue Medium para inspector y High para Eleventa: la enumeracion nativa funciona, la cobertura UIA/MSAA previa sigue limitada y no se demostro una causa unica. PASS tecnico no acredita funcionamiento comercial. No se altero Eleventa, productos, bases, configuracion o fuentes del prototipo; no se hicieron ventas ni nuevas inspecciones en esta revision.

Detalle completo: [analisis](ANALISIS_COMPARACION_F1_F3.md) y [mapa y arbol](MAPA_CONTROLES_ELEVENTA.md).

$sources
"@
# Verificacion independiente contra el contenido registrado en C.
$actual=@()
foreach($key in $ix.Keys){if(!$iy.ContainsKey($key)){throw 'Baja inesperada'};$fields=@(foreach($f in @('parent','class','visible','enabled','bounds')){if(($ix[$key].$f|ConvertTo-Json -Compress) -ne ($iy[$key].$f|ConvertTo-Json -Compress)){$f}});if($fields.Count){$actual+=($key+':'+($fields -join ','))}}
if($ix.Count -ne $iy.Count -or $actual.Count -ne 82){throw 'Conteo inesperado'}
$expected=@($c.changes|ForEach-Object {$_.handle+':'+($_.fields -join ',')})
if(Compare-Object $actual $expected){throw 'Diferencia contra comparacion original'}
$utf8=New-Object Text.UTF8Encoding($false)
for($i=0;$i -lt 3;$i++){$content=@($analysis,$map,$state)[$i];$full=Join-Path $root $destinations[$i];$stream=New-Object IO.FileStream($full,[IO.FileMode]::CreateNew);try{$bytes=$utf8.GetBytes($content);$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}}
Write-Output 'Documentos creados. Comparacion corroborada: 82 controles. Arbol: 168 nodos incluida raiz.'
