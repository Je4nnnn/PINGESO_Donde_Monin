# Analisis de evidencias existentes. Nunca llama al inspector o a Eleventa.
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Set-Location -LiteralPath $root
. (Join-Path $root 'Herramientas\InspectorEleventa\RecorridoFunciones.ps1')
$targets=@('INFORME_ESTRUCTURAL_CONSOLIDADO.md','MAPA_GENERAL_ELEVENTA.md','COBERTURA_INSPECCION.md','PLAN_PRUEBAS_FUNCIONALES.md')
foreach($name in $targets){if(Test-Path (Join-Path $root ('Documentacion\'+$name))){throw 'Consolidacion ya existente; crear revision nueva, no sobrescribir'}}
$id='ConsolidacionEstructural_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N')
$folder=Join-Path $root ('Evidencias\'+$id)
New-Item -ItemType Directory -Path $folder|Out-Null
$old=@(Get-ChildItem Evidencias,Documentacion,Herramientas/InspectorEleventa,Prototipo/src -File -Recurse|Where-Object {!$_.FullName.StartsWith($folder+'\')}|Get-FileHash -Algorithm SHA256)
Write-DMJson (Join-Path $folder 'hashes_previos.json') $old
$runs=@(Get-ChildItem Evidencias -Directory -Filter 'Recorrido_*'|ForEach-Object {
    $path=Join-Path $_.FullName 'manifiesto.json'
    if(Test-Path $path){$m=Read-DMJson $path;if($m.origin -like 'RECORRIDO_INTERACTIVO*'){[pscustomobject]@{path=$path;data=$m}}}
}|Sort-Object {[datetimeoffset]$_.data.timestamp} -Descending)
if(!$runs.Count){throw 'No hay manifiesto interactivo final'}
$run=$runs[0];$manifest=$run.data
$expected=@(Get-DMModules)
if(($manifest.steps.screen -join ',') -ne ($expected -join ',')){throw 'Siete pasos ausentes o fuera de orden'}
$reportPath=Join-Path $manifest.reports 'RESULTADOS_RECORRIDO.md'
$null=Get-Content -LiteralPath $reportPath -Raw -Encoding UTF8
$captures=New-Object 'System.Collections.Generic.List[object]'
$historical=@('Automatizacion_20261111_024544_5b98a9','Automatizacion_20261111_024602_0c9c38','Automatizacion_20261111_030146_973966')
foreach($name in $historical){
    $dir=Join-Path $root ('Evidencias\'+$name);$s=Read-DMJson (Join-Path $dir 'resumen.json')
    $v=Test-DMCapture $root $dir $s.targetPid $s.selectedHandle $s.screenDeclaredByOperator
    $captures.Add([pscustomobject]@{screen=$s.screenDeclaredByOperator;path=$v.path;hash=$v.hash;summary=$v.summary;data=$v.data;status='TECNICO_OK';branch=$null})
}
foreach($s in $manifest.steps){
    $record=Read-DMJson (Join-Path $s.logFolder 'registro.json')
    if(($record|ConvertTo-Json -Depth 8 -Compress) -ne ($s|ConvertTo-Json -Depth 8 -Compress)){throw 'Registro por paso discrepa del manifiesto'}
    if($s.status -ne 'TECNICO_OK'){continue}
    $v=Test-DMCapture $root $s.evidence $s.targetPid $s.handle $s.screen 'native' $s.exitCode
    if($v.hash -ne $s.hash -or $v.path -ne $s.native){throw 'Hash/ruta del manifiesto discrepa'}
    $captures.Add([pscustomobject]@{screen=$s.screen;path=$v.path;hash=$v.hash;summary=$v.summary;data=$v.data;status=$s.status;branch=$null})
}
$allNodes=New-Object 'System.Collections.Generic.List[object]'
$unique=@{};$forms=@{};$visibleForms=@{};$stats=New-Object 'System.Collections.Generic.List[object]'
function Get-Branch($Data,[long]$Handle){
    $stack=New-Object 'System.Collections.Generic.Stack[long]';$stack.Push($Handle);$seen=@{}
    while($stack.Count){$h=$stack.Pop();if($seen.ContainsKey([string]$h)){throw 'Ciclo de jerarquia'};$seen[[string]$h]=$true
        $node=@($Data.children|Where-Object {$_.handle -eq $h});if($node.Count -ne 1){throw 'Raiz/descendiente ambiguo'};$node[0]
        $children=@($Data.children|Where-Object {$_.parent -eq $h})
        for($i=$children.Count-1;$i -ge 0;$i--){$stack.Push($children[$i].handle)}
    }
}
foreach($c in $captures){
    $n=$c.data
    if(!(Test-DMComparable $captures[0].data $n)){throw 'Metadatos de correlacion distintos entre capturas'}
    $roots=@($n.children|Where-Object {$_.class -match '^Tfrm|^Tdlg' -and $_.visible})
    if($roots.Count -ne 1){throw 'No hay un unico candidato de formulario visible'}
    $c.branch=@(Get-Branch $n $roots[0].handle)
    $stats.Add([pscustomobject]@{screen=$c.screen;form=$roots[0].class;handle=$roots[0].handle;parent=$roots[0].parent;branch=$c.branch.Count;visible=@($c.branch|Where-Object {$_.visible}).Count;enabled=@($c.branch|Where-Object {$_.enabled}).Count;captureChildren=$n.children.Count;buttons=@($c.branch|Where-Object {$_.class -match 'Button$'}).Count;fields=@($c.branch|Where-Object {(Get-DMKind $_.class) -eq 'Campo/componente candidato'}).Count;lists=@($c.branch|Where-Object {(Get-DMKind $_.class) -eq 'Lista/tabla candidata'}).Count;tabs=@($c.branch|Where-Object {(Get-DMKind $_.class) -eq 'Pagina/pestanas (clase)'}).Count;panels=@($c.branch|Where-Object {(Get-DMKind $_.class) -eq 'Panel/contenedor (clase)'}).Count})
    foreach($x in @($n.selectedWindow)+@($n.children)){
        $key=[string]$x.handle
        if($unique.ContainsKey($key) -and $unique[$key].class -ne $x.class){throw 'HWND reutilizado con clase diferente; revisar conteo'}
        $unique[$key]=$x
        if($x.class -match '^Tfrm|^Tdlg'){$forms[$key]=$x;if($x.visible){$visibleForms[$key]=$true}}
        $allNodes.Add([pscustomobject]@{screen=$c.screen;source=$c.path;pid=$n.target.pid;session=$n.target.sessionId;handle=$x.handle;parent=$x.parent;class=$x.class;kind=(Get-DMKind $x.class);visible=$x.visible;enabled=$x.enabled;bounds=$x.bounds;inPresentedBranch=($c.branch.handle -contains $x.handle)})
    }
}
Write-DMJson (Join-Path $folder 'capturas_validadas.json') @($captures|Select-Object screen,path,hash,summary,status)
Write-DMJson (Join-Path $folder 'estadisticas_modulos.json') ($stats.ToArray())
Write-DMJson (Join-Path $folder 'inventario_observaciones.json') ($allNodes.ToArray())
Write-DMJson (Join-Path $folder 'inventario_handles_distintos.json') @($unique.Values|Select-Object handle,parent,class,visible,enabled,bounds)
# Usa comparaciones previas para los pares existentes; solo genera el enlace F4 -> REPORTES que faltaba.
$comparisons=New-Object 'System.Collections.Generic.List[object]'
$known=@('Evidencias/Automatizacion_cambio_20261111_024614_8a404f.json','Evidencias/Automatizacion_cambio_20261111_030454_023e68.json')+@($manifest.comparisons.evidence)
for($i=1;$i -lt $captures.Count;$i++){
    $a=$captures[$i-1];$b=$captures[$i]
    $prior=@($known|ForEach-Object {$d=Read-DMJson $_;if($d.before -eq $a.path -and $d.after -eq $b.path){[pscustomobject]@{path=[IO.Path]::GetFullPath($_);data=$d}}})
    $fresh=$false
    if(!$prior.Count){
        $logs=Join-Path $folder ('comparacion_nueva_'+$i);New-Item -ItemType Directory -Path $logs|Out-Null
        $r=Invoke-DMTool $root (Join-Path $root 'Herramientas\InspectorEleventa\Diagnostico\CompararCapturas.ps1') @{Before=$a.path;After=$b.path} $logs
        if($r.exitCode -ne 0 -or !$r.path){throw 'Fallo en comparacion de enlace'}
        $prior=@([pscustomobject]@{path=$r.path;data=(Read-DMJson $r.path)});$fresh=$true
    }
    $diff=$prior[0].data;$left=@{};$right=@{};$recalculated=@{}
    foreach($n in $a.data.children){$left[[string]$n.handle]=$n}
    foreach($n in $b.data.children){$right[[string]$n.handle]=$n}
    foreach($key in $left.Keys){
        if(!$right.ContainsKey($key)){$recalculated[$key]=[pscustomobject]@{change='removed';fields=@()}}
        else{$fields=@(foreach($f in 'parent','class','visible','enabled','bounds'){if(($left[$key].$f|ConvertTo-Json -Compress) -ne ($right[$key].$f|ConvertTo-Json -Compress)){$f}});if($fields.Count){$recalculated[$key]=[pscustomobject]@{change='changed';fields=$fields}}}
    }
    foreach($key in $right.Keys){if(!$left.ContainsKey($key)){$recalculated[$key]=[pscustomobject]@{change='added';fields=@()}}}
    if($recalculated.Count -ne @($diff.changes).Count){throw 'Conteo de comparacion discrepa'}
    $q=[pscustomobject]@{before=$a.screen;after=$b.screen;path=$prior[0].path;fresh=$fresh;count=$recalculated.Count;added=0;removed=0;shown=0;hidden=0;enabled=0;bounds=0;parent=0;class=0}
    foreach($d in $diff.changes){
        $key=[string]$d.handle;$expectedChange=$recalculated[$key]
        if(!$expectedChange -or $d.change -ne $expectedChange.change -or (@($d.fields) -join ',') -ne ($expectedChange.fields -join ',')){throw 'Campo/handle de comparacion discrepa'}
        if($d.change -eq 'added'){$q.added++}elseif($d.change -eq 'removed'){$q.removed++}else{foreach($field in $d.fields){if($field -eq 'visible'){if($right[$key].visible){$q.shown++}else{$q.hidden++}}else{$q.$field++}}}
    }
    $comparisons.Add($q)
}
Write-DMJson (Join-Path $folder 'comparaciones_cotejadas.json') ($comparisons.ToArray())
$captureTable=(@($captures|ForEach-Object {"| $($_.screen) | $($_.data.timestampUtc) | $($_.data.children.Count) | $($_.data.limited) | $($_.path) | $($_.hash) |"})) -join "`n"
$statTable=(@($stats|ForEach-Object {"| $($_.screen) | $($_.form) $($_.handle) | $($_.branch) | $($_.visible) | $($_.enabled) | $($_.buttons) | $($_.fields) | $($_.lists) | $($_.tabs) | $($_.panels) |"})) -join "`n"
$comparisonTable=(@($comparisons|ForEach-Object {"| $($_.before) → $($_.after) | $($_.count) | $($_.added) | $($_.removed) | $($_.shown) | $($_.hidden) | $($_.enabled) | $($_.bounds) | $($_.parent) | $($_.class) | $($_.path) |"})) -join "`n"
$statusTable=(@($manifest.steps|ForEach-Object {"| $($_.screen) | $($_.status) | $($_.structure) | $($_.confirmed) | $($_.exitCode) | $($_.native) |"})) -join "`n"
$evidenceRelative='Evidencias/'+$id
$summary=@"
# Informe estructural consolidado de Eleventa

Revision aditiva: $(Get-Date -Format o). **9/10 modulos previstos tienen captura nativa tecnicamente valida (90% de la lista, no de todas las pantallas ni funciones)**. Recorrido nuevo: 6/7 correctos, COMPRAS BLOQUEADO, 0 omitidos y 0 fallidos. No se ejecutaron nuevas inspecciones o pruebas comerciales en esta consolidacion.

## Procedencia y validacion

Manifiesto interactivo mas reciente: $($run.path)

Informe correspondiente: $reportPath

Se excluyeron recorridos SoloInformes y fixtures ficticios. Los seis hashes del manifiesto coinciden; cada registro por modulo coincide con su paso del manifiesto. Se validaron resumen.json y native.json de las nueve capturas: trabajador native exitCode=0, timeout=false, JSON presente y legible; modo, fecha, PID, ruta, HWND, sessionId, escritorio, clase, visibilidad y estructura coherentes. Todos limited=false. La confirmacion del operador declara contexto; no valida automaticamente el modulo ni sus acciones. Las fechas de pasos son inicio de espera: para correlacion temporal usar timestampUtc de native, no confundir ambos relojes.

| Modulo declarado | Estado | Estructura | Confirmado | ExitCode | Native exacto |
|---|---|---|---|---|---|
$statusTable

## Correlacion de las nueve capturas

PID 20648; ejecutable C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe; sesion Windows 1; TfrmPrin HWND 1378186; parent/owner superior reportado 2230040; Default/WinSta0. Principal visible, habilitada, maximizada y no minimizada. Inspector Medium / Eleventa High en los registros: lectura nativa no requiere elevar en estas muestras. No se comprobo continuidad absoluta de instancia: PID/HWND reutilizables, sin hora de inicio; sesion Windows no es turno/caja. La version 5.50 del contexto no esta autenticada por estas capturas, que no incluyen hash/build comercial.

## Conteos sin duplicar observaciones

- **$($unique.Count) handles distintos** en la union de selectedWindow + children de nueve capturas.
- **$($forms.Count) formularios por clase Tfrm*/Tdlg***: 1 principal y 9 formularios de modulo; todos aparecen visibles en al menos una muestra.
- **$($unique.Count-$forms.Count) nodos de otras clases**, denominados controles en este informe.
- **$($unique.Count-1) handles descendientes distintos**, incluyendo los 9 formularios de modulo y excluyendo solo TfrmPrin.
- **$($allNodes.Count) observaciones de nodos** contando repeticiones en nueve capturas, no 1717 controles distintos.

No se detecto un mismo handle con clases distintas. Estas cantidades describen registros historicos correlacionados; no acreditan objetos simultaneos ni vida continua de cada handle. No se incluye TApplication 2230040 como nodo contado: es owner/parent reportado, fuera del arbol seleccionado. Los controles sin HWND pueden faltar.

## Subarbol presentado por modulo

Cada raiz es el unico formulario Tfrm*/Tdlg* visible bajo la principal en esa captura. La asociacion por nombre de clase y contexto es evidencia estructural, no certificacion de semantica de botones o flujo. Campos/listas son candidatos por clase. Las paginas y su contenedor cuentan por separado; controles compuestos pueden contar como varias ventanas.

| Declaracion | Formulario candidato | Nodos rama | Visibles | Habilitados | Botones | Campos/componentes | Listas/tablas | Pestanas/paginas | Paneles |
|---|---|---|---|---|---|---|---|---|---|
$statTable

COMPRAS no tiene native.json ni formulario asociado verificado. Un estado BLOQUEADO no prueba ausencia de la funcion. Configuracion se identifica como TdlgConfig 1116282, aunque no empieza por Tfrm. No inventar nombres de sus botones.

## Comparaciones estructurales cotejadas

Se reutilizaron siete comparaciones guardadas y se recalcularon desde sus fuentes todos sus handles/campos. Se ejecuto el comparador existente solo para el enlace faltante F4_INVENTARIO → REPORTES, salida 0, sin consultar Eleventa. Compras se omite en CLIENTES → FACTURAS por estar bloqueado. No es cronologia continua de navegacion.

| Par | Total | Altas | Bajas | Pasan visibles | Pasan ocultos | Enabled | Bounds | Parent | Clase | Comparacion exacta |
|---|---|---|---|---|---|---|---|---|---|---|
$comparisonTable

Altas/bajas son presencia/ausencia en la enumeracion, sin probar creacion/destruccion efectiva. Ocultos permanecen enumerados. Visibilidad puede heredarse de ancestros; no prueba reglas comerciales, foco, permisos o accion. Varias dimensiones pueden afectar al mismo control: no sumar columnas como funciones. Los cambios de parent se refieren a controles conservados; una rama nueva amplia la jerarquia aunque esa columna sea cero.

## Reutilizacion estructural

TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 es contenedor de formularios hermanos. Ventas, Productos y Clientes permanecen creados y cambian visibilidad; Inventario, Reportes, Corte, Creditos, Facturacion y Configuracion aparecen en sus muestras y faltan en otras. Esto es compatible con vistas persistentes y vistas cargadas a demanda, sin probar su implementacion interna. La barra comun TGPanel 460910 cambia habilitacion de botones; sin etiquetas no asignar funcion ni permiso. Paneles, TdxButton, TEdit y componentes de paginas se repiten como familias de clases, sin implicar mismo comportamiento ni licencia para copiar recursos.

## Suficiente para disenar / insuficiente para cerrar reglas

Hay evidencia suficiente para especificar una interfaz propia con navegacion superior compacta, Ventas/Productos/Inventario separados, formularios hermanos, listas/tablas candidatas y operacion por teclado como direccion del cliente/equipo. No se puede deducir el contrato de datos, etiquetas exactas, columnas, calculos, permisos, mensajes, guardado, devoluciones o consumo de packs a partir de este arbol.

La necesidad principal sigue siendo reserva administrativa/IVA y reportes compartibles, no replicar diez modulos. La [matriz](MATRIZ_ELEVENTA_DONDE_MONIN.md) contiene un anexo de clasificacion actualizado; ELIMINAR excluye de propuesta, nunca modifica Eleventa. AGREGAR significa necesidad propia, no carencia probada del producto comercial.

Se leyo CONTEXTO_MAESTRO y C:\Users\Yvn\Desktop\CONTEXTO_DONDE_MONIN_PARA_IA.md, SHA256 61F19640BEFE06B2C33FA9658C397405550F305EE274D43CF77AE2633B76EC73, coincidente con registro anterior. Es sintesis secundaria; no nueva entrevista o acta de aceptacion. Tres POS offline, sincronizacion diferida y panel Mac son instrucciones U del proyecto; ratificar su operacion y prioridad con Don Marco. La exclusion inicial de Clientes/Compras/Facturas procede de direccion del equipo y uso declarado, no aprobacion de todos los detalles.

## Recomendacion de inicio

Continuar ahora con especificacion y validacion de un incremento minimo reconocible: catalogo ficticio → venta ficticia → resumen diario/IVA contenido estimado → reporte por punto. No empezar aun el POS definitivo. Antes de programarlo: acordar alcance con Marco, formato del reporte, definicion de IVA/reserva con responsable, packs/negativos/permisos y criterios de aceptacion; disponer de casos ficticios trazables y decidir como evolucionar el WinForms existente frente al antecedente Go sin mezclarlos por defecto. No hace falta copiar ni validar todas las funciones de Eleventa para iniciar un incremento aprobado; las funciones excluidas pueden permanecer pendientes.

El [plan funcional](PLAN_PRUEBAS_FUNCIONALES.md) es preparacion, no autorizacion ni prueba ejecutada. No se configuro entorno, instalo software, copio base comercial, emitio documento, vendio, cobro o cerro caja. No se inicio desarrollo del POS.

## Evidencias y auditoria

| Modulo | timestampUtc | Descendientes | limited | Native exacto | SHA256 |
|---|---|---|---|---|---|
$captureTable

Resumenes y hashes adicionales, inventario seguro por observacion y por handle, estadisticas y comparaciones cotejadas: $folder. Arboles y controles detallados en [MAPA_GENERAL_ELEVENTA](MAPA_GENERAL_ELEVENTA.md); limites de cobertura en [COBERTURA_INSPECCION](COBERTURA_INSPECCION.md). Se conservaron evidencias y contenidos previos; dos informes existentes reciben anexos identificados con copia anterior dentro de esta revision.
"@
Write-DMNew (Join-Path $root ('Documentacion\'+$targets[0])) $summary
$map=New-Object 'System.Collections.Generic.List[string]'
$map.Add("# Mapa general de Eleventa — consolidacion de nueve capturas`n`nListado de diez modulos previstos; COMPRAS BLOQUEADO sin arbol verificado. Incluye nodos ocultos. No es un mapa funcional completo. Clases son tecnicas; no se inventan etiquetas de botones. Estados V/E vienen de la captura. Jerarquia por parent; bounds es left/top/right/bottom de pantalla.`n`nMetadatos y conteos: INFORME_ESTRUCTURAL_CONSOLIDADO.md. Inventario completo de 1717 observaciones (incluye comun y ramas inactivas): $folder\inventario_observaciones.json. Union de 373 HWND: $folder\inventario_handles_distintos.json. Los estados del inventario por handle corresponden a la ultima observacion, no a un unico instante simultaneo.")
foreach($c in $captures){
    $n=$c.data;$form=$c.branch[0]
    $map.Add("`n## $($c.screen) (declarado)`n`nFormulario visible asociado estructuralmente: $($form.class) HWND $($form.handle); padre $($form.parent); $($c.branch.Count) nodos en rama. Principal TfrmPrin 1378186 → TFlatPanel 526470 → TFlatPanel 395384 → raiz de rama. Verificacion de clase/estado independiente de la etiqueta; acciones funcionales no probadas.`n`nNative exacto: $($c.path)`n`nResumen exacto: $($c.summary)`n`nSHA256: $($c.hash)`n`nFormularios observados en toda la captura:`n`n| HWND | Clase | Padre | Visible | Enabled |`n|---|---|---|---|---|")
    foreach($x in @($n.selectedWindow)+@($n.children)|Where-Object {$_.class -match '^Tfrm|^Tdlg'}){$map.Add("| $($x.handle) | $($x.class) | $($x.parent) | $($x.visible) | $($x.enabled) |")}
    $map.Add("`nArbol de la rama presentada (nombres de botones omitidos):`n`n~~~text")
    $lookup=@{};foreach($x in $c.branch){$lookup[[string]$x.handle]=$x}
    foreach($x in $c.branch){$depth=0;$cursor=$x;while($lookup.ContainsKey([string]$cursor.parent)){$depth++;$cursor=$lookup[[string]$cursor.parent]};$map.Add(('  '*$depth)+"$($x.class) HWND=$($x.handle) parent=$($x.parent) V=$($x.visible) E=$($x.enabled) [$($x.bounds -join ',')]")}
    $map.Add("~~~`n`nClasificacion y estados de cada nodo de esta rama:`n`n| HWND | Clase | Tipo candidato | Visible | Enabled |`n|---|---|---|---|---|")
    foreach($x in $c.branch){$kind=if($x.class -match '^Tdlg'){'Formulario/dialogo (clase)'}else{Get-DMKind $x.class};$map.Add("| $($x.handle) | $($x.class) | $kind | $($x.visible) | $($x.enabled) |")}
    $map.Add("`nRelacion: las otras raices bajo 395384 son hermanas, no descendientes de este modulo. Los nodos comunes/inactivos de la captura completa se conservan en inventario_observaciones.json, con inPresentedBranch=false. Botones/campos/listas/paginas se identifican por clase, sin valores, encabezados o acciones. Limites: controles sin HWND, snapshot no atomico, visibilidad no acredita foco/oclusion y enabled no prueba permisos. No se ejecutaron operaciones de este modulo para validar comportamientos.")
}
$map.Add("`n## COMPRAS`n`nBLOQUEADO en el paso 05 del manifiesto interactivo. Sin confirmacion, handle=0, sin native.json. No se asocia formulario, campos, tabla o funcion. No inferir inexistencia. Pendiente solo si resulta relevante y existe acceso seguro o entorno ficticio autorizado.")
Write-DMNew (Join-Path $root ('Documentacion\'+$targets[1])) ($map -join "`r`n")
$coverage=@"
# Cobertura de inspeccion — consolidacion

## Tres medidas distintas

- Recorrido de siete modulos: **6/7 (85,7%) capturas tecnicas correctas**, COMPRAS BLOQUEADO; ningun omitido ni fallido registrado.
- Lista global de diez modulos: **9/10 (90%)** con una captura estructural valida seleccionada.
- Cobertura funcional: **no cuantificable con estos datos**. No se ejecuto una bateria de reglas de negocio; no equivale a 90% funcional. Los casos EL10–EL18 siguen NO VERIFICADOS.

373 handles distintos, de los que 10 tienen clase de formulario/dialogo (1 principal + 9 ramas) y 363 son otros controles. 1717 observaciones contando repeticiones; 372 handles descendientes excluyendo solo la principal. No sumar nodos de cada captura como si fueran objetos distintos. No se detectaron cambios de clase para un mismo handle; aun asi no se certifica continuidad de instancia. El owner TApplication queda fuera del conteo.

## Estado por modulo

| Modulo declarado | Estado | Estructura | Confirmado | ExitCode | Native exacto |
|---|---|---|---|---|---|
$statusTable

F1_VENTAS, F3_PRODUCTOS y F4_INVENTARIO: TECNICO_OK revalidado desde resumen/native historicos. Los nueve pares resumen/native coinciden en PID, ruta, principal, sesion Windows y escritorio; limited=false. Cada etiqueta se contrasta con el formulario candidato visible por clase, sin acreditar nombres/acciones ni reconocimiento automatico por contenido.

## Lo verificado / lo no verificado

| Aspecto | Conclusion |
|---|---|
| Capturas y correlacion | Verificados registros, salidas, hashes, formularios y arboles; no sesion comercial ni continuidad absoluta |
| Clasificacion Win32 | Botones, campos/componentes, paginas, paneles y listas candidatas por clase |
| Estados | Visible/enabled/bounds/parent observados; no foco, orden Z o accion de negocio |
| Comparaciones | Ocho pares cotejados; siete reutilizados y enlace F4→REPORTES generado con comparador existente |
| Identidad funcional de cada boton | NO VERIFICADA: no nombres disponibles en native |
| Columnas, textos y mensajes | NO VERIFICADOS por estas capturas; sin lectura de valores/filas |
| Guardar, cobrar, ajustar, descontar, anular, cerrar caja | NO PROBADOS funcionalmente |
| UIA/MSAA, OCR y apariencia | Sin nueva evidencia; estos native no mejoran su cobertura historica |
| Compras | BLOQUEADO; no inferir ausencia o compatibilidad |
| Build exacto | Contexto previo 5.50; no autentica version en estos JSON |
| Aceptacion de Marco | No demostrada por arbol o PASS tecnico |

## Pendientes con Marco y con el equipo

Q01/Q08: significado de IVA contenido, estimacion y reserva; fuentes, responsable y redondeo. Q02/Q03: reporte anonimizado, columnas/destinatario y origen. Q04/Q11: alcance del primer incremento, sustitucion o complemento y tarea de aceptacion. Q05/Q06: composicion/unidades de packs, componentes sin control y negativos. Q07: operacion de tres puntos, conectividad y datos por punto/consolidado. Q09/Q10: anulaciones, mermas, turnos y permisos. Q12: responsable/muestras/seguimiento. Ademas: perifericos, soporte, costos, respaldo/restauracion y transicion. La direccion de excluir Clientes/Compras/Facturas no resuelve todos esos detalles.

Offline, sincronizacion diferida y panel Mac son condiciones U de proyecto; no se encontraron pruebas de implementacion ni aprobacion detallada por Marco. No traducir una propuesta SQLite/API/PostgreSQL a conexion real sin autorizacion. Las pruebas historicas WinForms son del prototipo propio, no Eleventa; no se repitieron por esta tarea documental.

Procedencia: $($run.path). Informe correlacionado: $reportPath. Inventario detallado, hashes y validacion: $folder. Documentos: INFORME_ESTRUCTURAL_CONSOLIDADO.md, MAPA_GENERAL_ELEVENTA.md y PLAN_PRUEBAS_FUNCIONALES.md. Evidencias anteriores y anexos historicos conservados.
"@
Write-DMNew (Join-Path $root ('Documentacion\'+$targets[2])) $coverage
$plan=@'
# Plan de pruebas funcionales de Eleventa — NO EJECUTADO

Este plan complementa PruebasEleventa/CASOS_PRUEBA.md (EL10–EL18); no cambia sus resultados ni autoriza ejecutarlos. Todas las pruebas estan NO EJECUTADAS / NO VERIFICADAS. No modificar la instalacion comercial, su configuracion, bases, productos, stock o caja. No crear otro inspector.

## Condiciones previas obligatorias

1. Obtener autorizacion expresa para preparar y usar un entorno independiente de prueba suministrado o permitido por el proveedor/licencia, en equipo/VM dedicado autorizado. No instalar, clonar, activar, conectar o configurar por iniciativa propia. No copiar bases, catalogo, clientes, credenciales, licencias, DLL o ejecutables de la instalacion real para construir el entorno.
2. Verificar con el operador que la instalacion/almacenamiento de laboratorio es independiente y contiene solo datos ficticios. Registrar identidad del entorno y build mediante mecanismos permitidos. La ruta comercial permitida del inspector actual no se modifica para apuntar a laboratorio; si no es compatible, documentar el limite y usar observacion manual segura, sin otro inspector o bypass.
3. El entorno debe estar preparado para no emitir documentos tributarios, cobrar en terminales/bancos, enviar correos o sincronizar con servicios/cuentas reales. Si no se puede garantizar previamente sin tocar la instalacion real, BLOQUEADO. No desactivar firewall, UAC, antivirus o politicas para lograrlo.
4. Tener un punto inicial ficticio y procedimiento de restauracion propio del laboratorio, autorizado y previamente comprobado; no respaldar/restaurar la instalacion comercial. No probar perdida de energia, corrupcion, ataques, datos masivos o acciones destructivas. No se prepara ni ejecuta restauracion en esta fase.
5. Operador humano ejecutara cada caso individual autorizado; el inspector existente sigue siendo solo lectura, sin automatizar clics/teclas/valores. Elegir antes un caso y su resultado esperado, registrar datos/efectos y comparar despues. Parar ante indicios de entorno real o solicitud de conexion/licencia/tributacion.

## Datos ficticios propuestos

SKU TEST-A: precio bruto de laboratorio 1190, stock inicial 10; TEST-B: precio bruto 2380, stock inicial 8; TEST-K: pack hipotetico de 1 TEST-A + 1 TEST-C, composicion por validar. TEST-C: componente ficticio con control opcional. Departamento TEST-DEP. Usuarios vendedor/administrador de laboratorio sin credenciales reales. Fondo simulado 10000; entrada 1000 y salida 500, solo en laboratorio autorizado.

Estos datos no son catalogo inicial de Marco ni configuracion observada de Eleventa. Impuestos, moneda, unidades y redondeo se anotan tal como esten autorizados en el entorno, sin cambiar la configuracion comercial. Los numeros siguientes son oraculos aritmeticos de caso, no reglas tributarias ni resultados PASS de Eleventa.

## Casos a ejecutar posteriormente y por separado

| ID / antecedente | Precondicion y acciones humanas previstas solo en laboratorio | Resultado esperado propuesto / evidencia necesaria | Estado |
|---|---|---|---|
| PF01 / EL12 Alta | Crear TEST-A con codigo unico y campos ficticios en laboratorio autorizado | Registro visible tras guardar y reabrir; campos/obligatorios y stock inicial coherentes; anotar nombres reales de controles sin inferirlos | NO EJECUTADO |
| PF02 / EL12 Modificacion | Cambiar precio ficticio de TEST-A a 1300, revisar y restaurar solo fixture autorizado antes del resto | Persistencia del cambio; ventas anteriores conservan su precio si esa es la regla observada. No darla por garantizada; registrar discrepancia | NO EJECUTADO |
| PF03 / EL12 Duplicado | Intentar segundo TEST-A y omitir un obligatorio identificado | Registrar si rechaza o como resuelve; texto exacto de mensaje en entorno ficticio, sin duplicacion/alteracion inesperada | NO EJECUTADO |
| PF04 / EL10 Totales | Ticket ficticio: 2 TEST-A a 1190 + 1 TEST-B a 2380 | Subtotal bruto aritmetico 4760, antes de descuentos/recargos segun escenario; verificar cantidad, precio, redondeo y total mostrado | NO EJECUTADO |
| PF05 / EL10 Cantidad/quitar | Cambiar cantidad y quitar una linea sin confirmar venta; caso independiente del PF04 | Total se recalcula segun lineas restantes; registrar si reservar ticket afecta existencias; no asumir atomicidad | NO EJECUTADO |
| PF06 / EL10 Descuento | Solo si el laboratorio tiene funcion autorizada, aplicar 10% al ticket de 4760; luego caso separado por linea | Si descuento global sobre ese bruto: 476 y total 4284. Registrar alcance real, redondeo, permisos y si la funcion no existe; no inventarla o activarla en real | NO EJECUTADO |
| PF07 / EL11 Registro de venta | Ticket ficticio PF04, pago manual simulado sin terminal; recibido 5000 | Total caso 4760 y vuelto aritmetico 240; venta interna registrada una vez y reflejada en historial/reportes/stock segun regla observada; no emitir documento tributario | NO EJECUTADO |
| PF08 / EL11 Insuficiente/cancelar | Pago simulado 4000 para total 4760; cancelar el dialogo y observar antes de nuevo intento | Registrar advertencia/rechazo o regla real; no considerar confirmada sin evidencia; no duplicar registro/efecto por reintento manual | NO EJECUTADO |
| PF09 / EL14 Movimiento | Inicial TEST-A=10; venta ficticia de 2; entrada +3; ajuste -1, cada subcaso identificado | Si todas las operaciones usan mismo producto/unidad y control activo: 10→8→11→10. Verificar movimiento, motivo, actor y saldo; no asumir negativos o signo de ajuste | NO EJECUTADO |
| PF10 / EL15 Pack | Fixture TEST-K y componentes; caso con stock suficiente y otro insuficiente separado | Registrar composicion consumida y si bloquea/permite negativo; contrastar control opcional, sin inventar maximos/minimos. Requiere definicion y autorizacion del caso | NO EJECUTADO |
| PF11 / EL18 Reportes | Solo operaciones ficticias identificadas; seleccionar periodo conocido y uno vacio sin cambiar reloj del equipo | Conciliar lineas/ventas vigentes por producto y pago; si fixture de una sola venta PF07, bruto caso 4760. Columnas/alcance reales registrados; exportar solo ficticio si autorizado por separado | NO EJECUTADO |
| PF12 / EL16 Caja simulada | Jornada de laboratorio: fondo 10000 + venta efectivo 4760 + entrada 1000 - salida 500, sin otras operaciones | Efectivo esperado del caso 15260; comparar fondo/ventas/movimientos/contado. Apertura/cierre simulado solo si autorizados en ese entorno; nunca caja real | NO EJECUTADO |
| PF13 / EL17 Permisos | Roles de laboratorio preparados previamente; intentar ajuste/descuento con vendedor y administrador | Contrastar autorizacion/denegacion y mensajes; no cambiar permisos de cuentas reales; sin lectura de secretos | NO EJECUTADO |
| PF14 / EL10–EL14 Errores | Casos separados de codigo inexistente, vacio, cantidad cero/negativa y decimal segun unidad | Observar limites y texto, sin inventar limites o exigir una regla no acordada. Sin cargas masivas o entradas destructivas. Anotar si acepta y efecto de cada caso | NO EJECUTADO |
| PF15 / EL18 Redondeo/impuestos | Solo si fixture/moneda/reglas de laboratorio conocidas, comparar cantidades y descuentos con distinta precision | Distinguir bruto/neto/impuesto y nivel de redondeo observado; no trasladar impuesto mexicano a Chile ni deducir reserva/impuesto final | NO EJECUTADO |

Cada fila amplia se divide en subcasos PFxx-a/b con fixture independiente antes de ejecutar. Un caso no comparte datos contaminados por PF02/PF09 u otra prueba salvo cadena explicitamente planificada. No cambiar fecha/hora de Windows para simular periodos: usar fixtures historicos suministrados por el entorno o documentar el limite.

## Registro y criterios de salida

Por subcaso: ID, autorizacion/entorno/build, fecha y operador, preestado ficticio, entradas, pasos manuales, esperado calculado antes, resultado observado, mensaje literal solo ficticio, efecto en venta/stock/caja/reporte y evidencia local revisada. Registrar PASS/FAIL/BLOQUEADO/NO_EJECUTADO solo despues de comprobar el resultado, sin atribuir PASS por exit code del inspector. Mantener archivos nuevos por ejecucion, sin sobrescribir los actuales.

Cerrar la etapa funcional prioritaria cuando una venta ficticia completa concilie ticket/total/stock/caja/reporte, reglas de descuento/errores esten descritas y Marco valide el comportamiento que quiere conservar/modificar. No hace falta aprobar Clientes/Compras/Facturas si estan fuera del incremento. La prueba de Eleventa describe referencia; la aceptacion del producto propio necesita sus propios criterios y pruebas.

## Pruebas propias futuras de DONDE MONIN, separadas de Eleventa

Conservar tres clientes locales independientes y datos ficticios por punto. Planificar posteriormente perdida/recuperacion de conectividad sin afectar servicios reales, UUID e idempotencia, reintentos y conflictos, ultima sincronizacion visible, reportes Mac con antiguedad y restauracion local independiente. Todavia no implementados ni autorizados para ejecucion aqui.

Para IVA diario propio: la demo usa tasa estimada 19% y 19/119 sobre bruto afecto con redondeo por venta; con bruto 4760 el contenido aritmetico seria 760 si todo fuese afecto a esa tasa. Es solo un caso de demo, no expectativa de Eleventa ni impuesto a pagar. Validar tasa/reglas/fuentes con responsable competente antes de produccion; no se establece criterio legal nuevo en este plan.

La siguiente decision es de alcance y entorno: confirmar Q01–Q12, criterios de reporte y reserva, packs/negativos/permisos y primer incremento. No instalar ni preparar el laboratorio automaticamente, no ejecutar estos casos y no empezar el POS definitivo en esta fase.
'@
Write-DMNew (Join-Path $root ('Documentacion\'+$targets[3])) $plan
$matrix=@'


## Anexo de consolidacion estructural — 11/11/2026

Esta revision actualiza el alcance de la evidencia local respecto de la matriz historica: nueve capturas validas entre diez modulos previstos; COMPRAS BLOQUEADO. Los formularios y controles estan identificados estructuralmente, sin probar transacciones. Clases o visibilidad no convierten una funcion documental en comportamiento observado. ELIMINAR significa excluir de la propuesta inicial; AGREGAR expresa necesidad propia y no carencia demostrada de Eleventa. Clasificacion vigente propuesta, no aprobacion integral de Marco.

| Funcionalidad | Clasificacion | Sustento y relevancia | Evidencia local / pendiente |
|---|---|---|---|
| Venta familiar, ticket, teclado y navegacion compacta | CONSERVAR | Contexto A, direccion A1 y DM-RF02 | TfrmVentas y barra comun; nombres/reglas/cobro pendientes |
| Catalogo, codigos y departamentos | CONSERVAR | Uso declarado A; DM-RF01 | TfrmProductos; alta/modificacion y campos exactos no probados |
| Packs y componentes con/sin control | MODIFICAR | Menor carga manual, A E06/E09; DM-RF03 | Clases no certifican composicion, consumo o bloqueo; caso real pendiente |
| Stock, ajustes, movimientos/kardex y mermas | MODIFICAR | A valora control pero necesita simplificar; DM-RF04 | TfrmInventario; movimientos/negativos/unidades/permisos pendientes |
| Reportes compartibles por producto/periodo/punto | MODIFICAR | Dolor A E02/E08; DM-RF06/08 | TfrmReportes; columnas, destinatario y exportacion no probados |
| Caja, pagos anotados y corte | MODIFICAR | A uso declarado; DM-RF05/12 | TfrmCorte; apertura/cierre/conciliacion no ejecutados; sin integracion terminal |
| IVA contenido estimado diario y acumulado | AGREGAR | Necesidad administrativa A, instruccion U; DM-RF07 | No deducido de Eleventa; separar contenido, estimacion y reserva; tasa/fuentes/redondeo pendientes |
| Referencia para reservar y antecedentes administrativos | AGREGAR | A E11/E13; DM-RF07/14 | Definir medida, responsable, compras/ajustes/anulaciones y periodos; no impuesto final |
| Administracion de tres puntos | AGREGAR | U exige tres POS; A declara carrito y dos foodtrucks | No confirma simultaneidad; IDs de punto, roles, consulta y consolidacion por acordar |
| Operacion local sin internet | AGREGAR | U, DM-RF09 | Condicion arquitectonica propia; no implementada ni demostrada en referencia |
| Sincronizacion diferida | AGREGAR | U, conectividad ocasional; DM-RF09 | Outbox/UUID/idempotencia/conflictos/antiguedad propuestos; sin conexion implementada |
| Panel administrativo Mac | AGREGAR | U, DM-RF08 | Consulta por punto y consolidada; permisos, antiguedad y acceso seguro pendientes |
| Permisos y auditoria | MODIFICAR | A E12, DM-RF10 | TdlgConfig no demuestra politica; roles y autorizaciones con Marco |
| Respaldo/restauracion por local | AGREGAR | U/propuesta DM-RF11 | RPO/RTO, responsable y restauracion independiente por definir; no carencia probada de Eleventa |
| Clientes y reportes personales asociados | ELIMINAR | Direccion del equipo A1, no necesidad del primer incremento | TfrmClientesNuevo verificado estructuralmente; ratificar exclusion con cliente |
| Compras/proveedores operativos | ELIMINAR | A declara no utilizarlos; fuera de menu inicial | BLOQUEADO local; excluir pantalla no elimina necesidad de antecedentes administrativos |
| Facturacion tributaria mexicana | ELIMINAR | Uso declarado A y alcance propio | TfrmFacturacion detectado; no emitir ni inferir validez tributaria chilena |
| Creditos/abonos | PENDIENTE DE VALIDACIÓN | No eliminacion definitiva A1 | TfrmCreditos detectado; uso y reglas no probados |
| Descuentos, promociones, mayoreo, vales y varias ventas | PENDIENTE DE VALIDACIÓN | Documentales/antecedentes; prioridad segun caso de Marco | Sin prueba comercial; no mapear botones por clase |
| Minimos/maximos, lotes, vencimientos y produccion | PENDIENTE DE VALIDACIÓN | No convertir perecibilidad o documento en compromiso | Negativos/minimos documentales por validar; maximos/lotes no demostrados |
| Integraciones bancarias, terminales, SII/F29, nube y servicios | PENDIENTE DE VALIDACIÓN | Fuera de implementacion actual; no prometer conexion | Sin evidencia de integracion aprobada; emision tributaria fuera de incremento |

Fuentes: CONTEXTO_MAESTRO_DONDE_MONIN.md, CONTEXTO_DONDE_MONIN_PARA_IA.md externo (hash registrado en informe), REQUERIMIENTOS_FUNCIONALES.md, MATRIZ_DECISIONES.md y manifiesto de recorrido 032327. Ver INFORME_ESTRUCTURAL_CONSOLIDADO.md, COBERTURA_INSPECCION.md y PLAN_PRUEBAS_FUNCIONALES.md. No se modifico el estado de aceptacion de los requisitos.
'@
$continuity=@"


## Anexo final de analisis estructural — $(Get-Date -Format o)

Actualiza afirmaciones historicas de falta de cobertura sin borrar sus resultados. Recorrido mas reciente: $($run.path). Seis de siete modulos nuevos TECNICO_OK; COMPRAS BLOQUEADO, sin omitidos/fallidos. Sumados F1/F3/F4: nueve de diez modulos con captura nativa valida; semantica funcional no probada.

Conteos: 373 HWND distintos contando principal; 10 formularios (TfrmPrin + 9 ramas, incluida TdlgConfig), 363 controles de otras clases; 1717 observaciones contando repeticiones. PID 20648, sesion Windows 1, TfrmPrin 1378186 y ruta permitida coinciden; son metadatos historicos, no configuracion ni garantia de continuidad. Se cotejaron hashes y ocho comparaciones; solo se genero la faltante F4→REPORTES con comparador existente. Sin nuevas inspecciones o acciones sobre Eleventa.

Leer ahora INFORME_ESTRUCTURAL_CONSOLIDADO.md, MAPA_GENERAL_ELEVENTA.md, COBERTURA_INSPECCION.md, anexo de MATRIZ_ELEVENTA_DONDE_MONIN.md y PLAN_PRUEBAS_FUNCIONALES.md. Evidencia de consolidacion: $folder. El contexto externo A se leyo y su hash coincide con el registro original. No es acta de aceptacion.

Siguiente etapa: acordar alcance minimo con Marco, medida IVA/reserva/reporte, packs/negativos/permisos, operacion de tres puntos y criterios de aceptacion; autorizar y acreditar laboratorio ficticio independiente antes de EL10–EL18/PF01–PF15. No ejecutar plan aun, copiar bases comerciales, instalar o cambiar configuracion. No desarrollar el POS definitivo todavia. Se puede continuar especificacion propia sin replicar modulos excluidos. WinForms y antecedente Go se conservan separados; arquitectura offline/sync/Mac sigue propuesta sin implementar.
"@
$appendTargets=@{ 'Documentacion/MATRIZ_ELEVENTA_DONDE_MONIN.md'=$matrix; 'Documentacion/CONTINUIDAD_CODEX.md'=$continuity }
foreach($path in $appendTargets.Keys){
    $full=Join-Path $root $path;$bytes=[IO.File]::ReadAllBytes($full)
    Copy-Item -LiteralPath $full -Destination (Join-Path $folder ([IO.Path]::GetFileName($full)+'.antes'))
    [IO.File]::AppendAllText($full,$appendTargets[$path],(New-Object Text.UTF8Encoding($false)))
    $after=[IO.File]::ReadAllBytes($full)
    for($i=0;$i -lt $bytes.Length;$i++){if($bytes[$i] -ne $after[$i]){throw 'Contenido previo de anexo alterado'}}
}
$changed=@(foreach($h in $old){if((Get-FileHash -LiteralPath $h.Path).Hash -ne $h.Hash){$h.Path}})
if($changed.Count -ne 2 -or @($changed|Where-Object {$appendTargets.Keys -notcontains $_.Substring($root.Length+1).Replace('\','/')}).Count){throw 'Cambios inesperados en archivos previos'}
Write-DMJson (Join-Path $folder 'resultado_verificacion.json') ([pscustomobject]@{timestamp=(Get-Date -Format o);oldFiles=$old.Count;previousEvidenceUnchanged=$true;annexesPreserveOriginalBytes=$true;captures=$captures.Count;routeSuccess=@($manifest.steps|Where-Object {$_.status -eq 'TECNICO_OK'}).Count;blocked=@($manifest.steps|Where-Object {$_.status -eq 'BLOQUEADO'}).screen;distinctHandles=$unique.Count;forms=$forms.Count;otherControls=($unique.Count-$forms.Count);observations=$allNodes.Count;comparisons=$comparisons.Count;newComparisons=@($comparisons|Where-Object {$_.fresh}).Count;inspectorInvoked=$false;functionalTestsExecuted=$false})
Write-Output "CAPTURAS=$($captures.Count)/10; HWND=$($unique.Count); FORMULARIOS=$($forms.Count); OTROS_CONTROLES=$($unique.Count-$forms.Count); OBSERVACIONES=$($allNodes.Count)"
Write-Output "REVISION=$folder"
