# Orquestacion y analisis de archivos. No contiene operaciones sobre ventanas objetivo.
function Get-DMModules { @('REPORTES','CORTE','F2_CREDITOS','CLIENTES','COMPRAS','FACTURAS','CONFIGURACION') }
function Write-DMNew([string]$Path,[string]$Text) {
    $bytes=(New-Object Text.UTF8Encoding($true)).GetBytes($Text)
    $stream=New-Object IO.FileStream($Path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
    try { $stream.Write($bytes,0,$bytes.Length) } finally { $stream.Dispose() }
}
function Write-DMJson($Path,$Value) { Write-DMNew $Path ($Value | ConvertTo-Json -Depth 16) }
function Assert-DMContext([string]$Desktop,[bool]$Elevated) {
    if($Desktop -cne 'Default' -or $Elevated){throw 'Recorrido bloqueado: requiere escritorio Default y PowerShell normal sin elevacion.'}
}
function Get-DMContext([string]$TempFolder) {
    # Consulta unicamente el nombre del escritorio del propio hilo. No abre ni cambia escritorios.
    if(-not ('DMRecorridoDesktop' -as [type])) {
        $oldTemp=$env:TEMP;$oldTmp=$env:TMP
        try {
        $env:TEMP=$TempFolder;$env:TMP=$TempFolder
        Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class DMRecorridoDesktop {
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool GetUserObjectInformation(IntPtr h,int index,StringBuilder text,int size,out int needed);
 public static string Name(){int n;var b=new StringBuilder(256);if(!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,b,512,out n))throw new InvalidOperationException("Escritorio propio no verificable");return b.ToString();}
}
'@
        } finally {$env:TEMP=$oldTemp;$env:TMP=$oldTmp}
    }
    $identity=[Security.Principal.WindowsIdentity]::GetCurrent()
    try {$admin=(New-Object Security.Principal.WindowsPrincipal($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)} finally {$identity.Dispose()}
    [pscustomobject]@{desktop=[DMRecorridoDesktop]::Name();elevated=$admin}
}
function Read-DMJson([string]$Path) { Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json }
function Assert-DMPath([string]$Root,[string]$Path) {
    $full=[IO.Path]::GetFullPath($Path)
    $allowed=(Join-Path $Root 'Evidencias')+'\'
    if(!$full.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)){throw 'Archivo fuera de Evidencias'}
    # Evita redirecciones por junction/symlink dentro del proyecto.
    $current=Get-Item -LiteralPath $full
    if($current -is [IO.FileInfo]){
        if($current.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'No se admiten archivos redirigidos'}
        $current=$current.Directory
    }
    while($current -and $current.FullName.Length -ge $Root.Length){
        if($current.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'No se admiten rutas redirigidas'}
        $current=$current.Parent
        if(!$current){break}
    }
    $full
}
function Test-DMCapture([string]$Root,[string]$Folder,[int]$TargetProcessId,[long]$WindowHandle,[string]$Screen,[string]$Mode='native',[int]$ExitCode=0) {
    if($ExitCode -ne 0){throw "Inspector termino con codigo $ExitCode"}
    $summaryPath=Assert-DMPath $Root (Join-Path $Folder 'resumen.json')
    $nativePath=Assert-DMPath $Root (Join-Path $Folder ($Mode+'.json'))
    $s=Read-DMJson $summaryPath; $n=Read-DMJson $nativePath
    $workers=@($s.results|Where-Object {$_.mode -eq $Mode})
    if($workers.Count -ne 1 -or $workers[0].exitCode -ne 0 -or $workers[0].timeout -isnot [bool] -or $workers[0].timeout -or $workers[0].jsonPresent -ne $true){throw 'Resultado tecnico ausente, fallido o timeout'}
    if($s.targetPid -ne $TargetProcessId -or $s.selectedHandle -ne $WindowHandle -or $s.screenDeclaredByOperator -cne $Screen){throw 'Resumen no corresponde a la solicitud'}
    if($n.mode -ne $Mode -or $n.target.pid -ne $TargetProcessId -or $n.target.sessionId -isnot [int] -or $n.target.imagePath -ine 'C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe' -or $n.target.queryLimitedAllowed -ne $true){throw 'Proceso/ruta/sesion no verificables'}
    if($n.threadDesktop -cne 'Default' -or $n.windowStation -cne 'WinSta0'){throw 'Captura fuera del escritorio esperado'}
    $null=[datetimeoffset]::Parse($n.timestampUtc)
    if($Mode -eq 'native'){
        if($n.selectedWindow.handle -ne $WindowHandle -or $WindowHandle -le 0 -or !$n.selectedWindow.class -or $n.selectedWindow.visible -ne $true -or $n.selectedWindow.minimized -ne $false){throw 'Formulario no verificable, oculto o minimizado'}
        if($null -eq $n.children -or $n.limited -isnot [bool]){throw 'Estructura nativa ausente'}
        $seen=@{}
        foreach($row in @($n.selectedWindow)+@($n.children)){
            if($row.handle -le 0 -or $seen.ContainsKey([string]$row.handle) -or $row.class -notmatch '^[A-Za-z0-9_.+:-]{1,100}$' -or $row.visible -isnot [bool] -or $row.enabled -isnot [bool] -or @($row.bounds).Count -ne 4){throw 'Nodo nativo invalido o duplicado'}
            $seen[[string]$row.handle]=$true
        }
    } elseif($null -eq $n.topWindows){throw 'Falta descubrimiento de ventanas'}
    [pscustomobject]@{path=$nativePath;summary=$summaryPath;data=$n;hash=(Get-FileHash -LiteralPath $nativePath -Algorithm SHA256).Hash}
}
function Get-DMKind([string]$Class) {
    switch -Regex ($Class){
        '^Tfrm|^TApplication$' {return 'Formulario (clase)'}
        'Button$' {return 'Boton (clase)'}
        'TabSheet$|TabControl$|PageControl$' {return 'Pagina/pestanas (clase)'}
        'Panel$|ScrollBox$' {return 'Panel/contenedor (clase)'}
        'Tree$|Grid$|List$|ListBox$' {return 'Lista/tabla candidata'}
        'Edit|ComboBox|CodigoBarras|Spin' {return 'Campo/componente candidato'}
        default {return 'Otro control tecnico'}
    }
}
function Test-DMComparable($A,$B) {
    ($A.target.pid -eq $B.target.pid -and $A.target.sessionId -eq $B.target.sessionId -and $A.target.imagePath -ieq $B.target.imagePath -and $A.selectedWindow.handle -eq $B.selectedWindow.handle -and $A.selectedWindow.class -ceq $B.selectedWindow.class -and $A.threadDesktop -ceq $B.threadDesktop -and $A.windowStation -ceq $B.windowStation)
}
function Invoke-DMTool([string]$Root,[string]$Script,[hashtable]$Arguments,[string]$LogFolder) {
    # Argumentos estructurados: no Invoke-Expression ni comandos construidos con entrada humana.
    $before=@(Get-ChildItem (Join-Path $Root 'Evidencias') -Directory | Select-Object -ExpandProperty FullName)
    $old=$ErrorActionPreference
    $argList=@('-NoProfile','-ExecutionPolicy','Bypass','-File',$Script)
    foreach($key in $Arguments.Keys){$argList+=('-'+$key);$argList+=([string]$Arguments[$key])}
    try {
        $ErrorActionPreference='Continue'
        $output=@(& (Join-Path $PSHOME 'powershell.exe') @argList 2>&1)
        $code=$LASTEXITCODE
    } finally {$ErrorActionPreference=$old}
    Write-DMNew (Join-Path $LogFolder 'salida.txt') (($output|ForEach-Object {$_.ToString()}) -join "`r`n")
    Write-DMJson (Join-Path $LogFolder 'proceso.json') ([pscustomobject]@{exitCode=$code;timestamp=(Get-Date -Format o);script=$Script;arguments=$Arguments})
    $marked=@($output|ForEach-Object {if($_.ToString() -match '^EVIDENCIA=(.+)$'){$Matches[1]}})
    $path=$null
    if($marked.Count -eq 1){$path=$marked[0]}
    $created=@(Get-ChildItem (Join-Path $Root 'Evidencias') -Directory | Where-Object {$before -notcontains $_.FullName} | Select-Object -ExpandProperty FullName)
    # Aun si falla antes de imprimir EVIDENCIA, conserva rutas candidatas y sus logs originales.
    Write-DMJson (Join-Path $LogFolder 'carpetas_nuevas.json') @($created)
    [pscustomobject]@{exitCode=$code;path=$path;created=$created}
}
function Invoke-DMRoute([string]$Root,[int]$TargetProcessId,[long]$WindowHandle,[string]$Folder,[scriptblock]$ReadAnswer,[scriptblock]$Capture) {
    $steps=New-Object 'System.Collections.Generic.List[object]'
    $stop=$false;$index=0
    foreach($module in Get-DMModules){
        $index++
        $stepFolder=Join-Path $Folder ('{0:D2}_{1}' -f $index,$module)
        New-Item -ItemType Directory -Path $stepFolder | Out-Null
        $step=[pscustomobject]@{screen=$module;timestamp=(Get-Date -Format o);targetPid=$TargetProcessId;handle=$WindowHandle;status='NO_VERIFICADO';reason='';confirmed=$false;evidence=$null;native=$null;hash=$null;exitCode=$null;structure='NO_VERIFICADO';functionality='NO_PROBADA';logFolder=$stepFolder}
        try {
            if($stop){$step.reason='RECORRIDO_FINALIZADO_POR_OPERADOR'}else{
                Write-Host "`nMODULO ESPERADO: $module"
                Write-Host 'Abra manualmente solo una vista segura. Sin acceso, caja, registros, cobros, emision, ajustes o cambios.'
                do {$answer=(& $ReadAnswer "Escriba CONFIRMAR $module, BLOQUEADO, OMITIR o SALIR").Trim().ToUpperInvariant()} until($answer -in @("CONFIRMAR $module",'BLOQUEADO','OMITIR','SALIR'))
                switch($answer){
                    'BLOQUEADO' {$step.status='BLOQUEADO';$step.reason='ACCESO_NO_SEGURO_O_RESTRINGIDO'}
                    'OMITIR' {$step.status='OMITIDO';$step.reason='DECISION_OPERADOR'}
                    'SALIR' {$stop=$true;$step.reason='RECORRIDO_FINALIZADO_POR_OPERADOR'}
                    default {
                        $step.confirmed=$true
                        $result=& $Capture $module $stepFolder $TargetProcessId $WindowHandle
                        $step.exitCode=$result.exitCode;$step.evidence=$result.path
                        if($result.PSObject.Properties['handle']){$step.handle=$result.handle}
                        if(!$result.path){throw 'Inspector no devolvio ruta EVIDENCIA; revisar salida y carpetas_nuevas.json'}
                        $validated=Test-DMCapture $Root $result.path $TargetProcessId $step.handle $module 'native' $result.exitCode
                        $step.native=$validated.path;$step.hash=$validated.hash
                        $step.status='TECNICO_OK';$step.structure=if($validated.data.limited){'ESTRUCTURA_PARCIAL'}else{'ESTRUCTURA_REGISTRADA'}
                        $step.reason='MODULO_DECLARADO; ASOCIACION_FUNCIONAL_NO_VERIFICADA'
                    }
                }
            }
        } catch {$step.status='ERROR';$step.reason='FALLO_TECNICO';Write-DMNew (Join-Path $stepFolder 'error.txt') ($_ | Out-String)}
        $steps.Add($step)
        Write-DMJson (Join-Path $stepFolder 'registro.json') $step
        Write-Host "$module : $($step.status) / $($step.structure)"
    }
    $steps.ToArray()
}
function Invoke-DMComparisons([string]$Root,[object[]]$Steps,[string]$Folder,[scriptblock]$Compare) {
    $valid=@($Steps|Where-Object {$_.status -eq 'TECNICO_OK'})
    for($i=1;$i -lt $valid.Count;$i++){
        $a=$valid[$i-1];$b=$valid[$i]
        $dir=Join-Path $Folder ('comparacion_{0:D2}' -f $i);New-Item -ItemType Directory -Path $dir | Out-Null
        $record=[pscustomobject]@{before=$a.native;after=$b.native;status='NO_COMPARABLE';evidence=$null;count=$null;added=0;removed=0;shown=0;hidden=0;enabled=0;bounds=0;parent=0;class=0}
        try {
            if((Get-FileHash $a.native).Hash -ne $a.hash -or (Get-FileHash $b.native).Hash -ne $b.hash){throw 'Captura cambio desde validacion'}
            $x=Read-DMJson $a.native;$y=Read-DMJson $b.native
            if(Test-DMComparable $x $y){
                $run=& $Compare $a.native $b.native $dir
                $record.evidence=$run.path
                if($run.exitCode -ne 0 -or !$run.path){throw 'Comparador fallo'}
                $null=Assert-DMPath $Root $run.path
                $diff=Read-DMJson $run.path
                if($diff.before -ne $a.native -or $diff.after -ne $b.native){throw 'Comparacion ajena'}
                $record.count=@($diff.changes).Count
                $next=@{};foreach($n in $y.children){$next[[string]$n.handle]=$n}
                foreach($change in $diff.changes){
                    if($change.change -eq 'added'){$record.added++}
                    elseif($change.change -eq 'removed'){$record.removed++}
                    else {
                        foreach($field in $change.fields){
                            if($field -eq 'visible'){if($next[[string]$change.handle].visible){$record.shown++}else{$record.hidden++}}
                            elseif($field -in @('enabled','bounds','parent','class')){$record.$field++}
                        }
                    }
                }
                $record.status='COMPARADO'
            }
        } catch {$record.status='ERROR';Write-DMNew (Join-Path $dir 'error.txt') ($_|Out-String)}
        Write-DMJson (Join-Path $dir 'registro.json') $record
        $record
    }
}
function New-DMReports([string]$Root,[object[]]$Steps,[object[]]$Comparisons,[string]$Destination,[string]$Origin) {
    if(!(Test-Path -LiteralPath $Destination)){New-Item -ItemType Directory -Path $Destination | Out-Null}
    $names=@('MAPA_ESTRUCTURAL_COMPLETO.md','INVENTARIO_CONTROLES.md','RESULTADOS_RECORRIDO.md','PENDIENTES_FUNCIONALES.md')
    foreach($name in $names){if(Test-Path -LiteralPath (Join-Path $Destination $name)){throw 'Informe existente: usar revision nueva'}}
    $map=New-Object 'System.Collections.Generic.List[string]';$inventory=New-Object 'System.Collections.Generic.List[string]'
    $results=New-Object 'System.Collections.Generic.List[string]'
    $header="Revision: $(Get-Date -Format o). Origen: $Origin. Solo estructura; Screen es declaracion. Funcionalidades NO PROBADAS. El nombre completo expresa el objetivo; cobertura incompleta."
    $map.Add("# Mapa estructural consolidado`n`n$header")
    $inventory.Add("# Inventario de controles`n`n$header`n`nCada fila es una observacion por captura, no un control unico entre procesos. Clase sugiere tipo, nunca accion.`n`n| Screen declarado | PID/sesion | HWND | Padre | Clase | Tipo candidato | Visible | Enabled | Bounds | Native exacto |`n|---|---|---|---|---|---|---|---|---|---|")
    $results.Add("# Resultados del recorrido`n`n$header`n`n| Modulo declarado | Fecha | PID / HWND | Resultado | Estructura | Funcion | Resumen/carpeta exacta |`n|---|---|---|---|---|---|---|")
    foreach($s in $Steps){
        $results.Add("| $($s.screen) | $($s.timestamp) | $($s.targetPid) / $($s.handle) | $($s.status) | $($s.structure) | NO_PROBADA | $($s.evidence) |")
        if($s.status -ne 'TECNICO_OK'){continue}
        if((Get-FileHash -LiteralPath $s.native).Hash -ne $s.hash){throw 'Captura alterada antes de informes'}
        $n=Read-DMJson $s.native
        $map.Add("`n## $($s.screen) (declarado)`n`nNative: $($s.native)`n`nResumen: $(Join-Path $s.evidence 'resumen.json')`n`nSHA256: $($s.hash)`n`nPID $($n.target.pid); sesion $($n.target.sessionId); principal $($n.selectedWindow.class) $($n.selectedWindow.handle); limited=$($n.limited). Formularios observados no equivalen a modulos funcionalmente verificados.`n`n~~~text")
        $nodes=@($n.selectedWindow)+@($n.children);$lookup=@{}
        foreach($node in $nodes){$lookup[[string]$node.handle]=$node}
        foreach($node in $nodes){
            $depth=0;$cursor=$node;$visited=@{};$issue=''
            while($lookup.ContainsKey([string]$cursor.parent)){
                if($visited.ContainsKey([string]$cursor.handle)){$issue=' [CICLO]';break}
                $visited[[string]$cursor.handle]=$true;$depth++;$cursor=$lookup[[string]$cursor.parent]
            }
            if($node.handle -ne $n.selectedWindow.handle -and !$lookup.ContainsKey([string]$node.parent)){$issue+=' [PADRE_FUERA_DE_CAPTURA]'}
            $map.Add(('  '*$depth)+"$($node.class) HWND=$($node.handle) parent=$($node.parent) V=$($node.visible) E=$($node.enabled)$issue")
            $kind=Get-DMKind $node.class
            $inventory.Add("| $($s.screen) | $($n.target.pid)/$($n.target.sessionId) | $($node.handle) | $($node.parent) | $($node.class) | $kind | $($node.visible) | $($node.enabled) | [$($node.bounds -join ',')] | $($s.native) |")
        }
        $map.Add('~~~')
    }
    $results.Add("`n## Comparaciones entre capturas tecnicamente validas consecutivas`n`nSe salta sobre modulos omitidos/fallidos; no significa adyacencia de pantallas. Metadatos iguales no certifican instancia sin reinicio. Si cambia principal/proceso/sesion no se fuerza comparacion.`n`n| Antes exacto | Despues exacto | Estado | Total | Altas | Bajas | Visibles | Ocultos | Enabled | Bounds | Parent | Clase | Comparacion exacta |`n|---|---|---|---|---|---|---|---|---|---|---|---|---|")
    foreach($c in $Comparisons){$results.Add("| $($c.before) | $($c.after) | $($c.status) | $($c.count) | $($c.added) | $($c.removed) | $($c.shown) | $($c.hidden) | $($c.enabled) | $($c.bounds) | $($c.parent) | $($c.class) | $($c.evidence) |")}
    $results.Add("`nConfirmacion del operador no verifica modulo. TECNICO_OK exige resumen/trabajador/JSON, PID/ruta/handle y estructura coherentes. ESTRUCTURA_REGISTRADA no prueba etiquetas, foco, acciones, permisos o persistencia. Errores completos y registros por paso en su logFolder del manifiesto. limited=false no cubre controles sin HWND. No se capturan valores, filas o titulos. Los informes no reproducen textos de errores para evitar incorporar nombres libres.")
    $pending=@'
# Pendientes funcionales

Ninguna confirmacion manual ni clase de boton prueba una funcion. El recorrido registra estructura; no ejecuta acciones de negocio. BLOQUEADO/OMITIDO/ERROR/NO_VERIFICADO no significan ausencia del modulo.

| Modulo | Falta validar | Limite actual |
|---|---|---|
| REPORTES | Acceso, etiquetas genericas, filtros y columnas; definiciones y conciliacion | No exportar/imprimir/enviar ni leer cifras reales |
| CORTE | Vista de consulta, permisos y estructura; reglas de turno | No abrir/cerrar caja o turnos, ni copiar importes |
| F2_CREDITOS | Etiquetas/accesos y estructura; reglas de abono | No saldos, cuentas personales, abonos o liquidaciones |
| CLIENTES | Acceso seguro, campos y permisos | No nombres/listas personales ni crear/editar/eliminar |
| COMPRAS | Accesos y estructura de orden/recepcion | No crear registros, recibir/cancelar ni modificar stock |
| FACTURAS | Accesos, campos genericos y disponibilidad | No datos fiscales, emision/cancelacion/timbrado |
| CONFIGURACION | Secciones y etiquetas seguras | No cambios comerciales, credenciales, conexiones, backup/restauracion |
| F1/F3/F4 previos | Etiquetas, columnas, foco, reglas y permisos; Inventario: agregar/ajustar, bajos, movimientos/kardex | Referencias estructurales previas, sin pruebas de negocio |

Si el acceso exige login, cierre de caja, registro u operacion comercial: BLOQUEADO. No forzar navegacion, elevar permisos o modificar Eleventa. La relacion formulario/modulo y cada boton/accion requiere evidencia independiente y segura. Reglas transaccionales esperan entorno ficticio independiente autorizado. No implica desarrollo o aprobacion de funciones del POS.

Limitaciones: snapshot no atomico; handles/PID reutilizables; sessionId es sesion Windows; sin hora de inicio no se certifica continuidad. Visibilidad no prueba foco/oclusion; hidden puede heredarse de ancestros. Tipos por clase son candidatos. UIA/MSAA conservan sus limites anteriores. Resultados y rutas exactas en RESULTADOS_RECORRIDO.md y MAPA_ESTRUCTURAL_COMPLETO.md de esta misma revision.
'@
    Write-DMNew (Join-Path $Destination $names[0]) ($map -join "`r`n")
    Write-DMNew (Join-Path $Destination $names[1]) ($inventory -join "`r`n")
    Write-DMNew (Join-Path $Destination $names[2]) ($results -join "`r`n")
    Write-DMNew (Join-Path $Destination $names[3]) $pending
}
