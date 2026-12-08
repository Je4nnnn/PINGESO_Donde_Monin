[CmdletBinding()]
param(
    [ValidateRange(0,2147483647)][int]$TargetProcessId=0,
    [ValidateRange(0,9223372036854775807)][long]$WindowHandle=0,
    [switch]$SoloInformes
)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'RecorridoFunciones.ps1')
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$runId='Recorrido_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N')
$folder=Join-Path $root ('Evidencias\'+$runId)
New-Item -ItemType Directory -Path $folder | Out-Null
$inspector=Join-Path $PSScriptRoot 'Diagnostico\EjecutarDiagnostico.ps1'
$comparator=Join-Path $PSScriptRoot 'Diagnostico\CompararCapturas.ps1'
# Detecta deriva de identificadores sin cambiar el inspector ni duplicar su ValidateSet.
$metadata=Get-Command -Name $inspector
$allowed=@($metadata.Parameters['Screen'].Attributes|Where-Object {$_ -is [System.Management.Automation.ValidateSetAttribute]}|ForEach-Object {$_.ValidValues})
foreach($module in Get-DMModules){if($allowed -cnotcontains $module){throw "Screen no admitido por inspector: $module"}}
$steps=@();$comparisons=@()
if($SoloInformes){
    # Analisis local reproducible de las tres capturas historicas; nunca invoca el inspector.
    $historical=@('Automatizacion_20261111_024544_5b98a9','Automatizacion_20261111_024602_0c9c38','Automatizacion_20261111_030146_973966')
    foreach($name in $historical){
        $source=Join-Path $root ('Evidencias\'+$name)
        $s=Read-DMJson (Join-Path $source 'resumen.json')
        $v=Test-DMCapture $root $source $s.targetPid $s.selectedHandle $s.screenDeclaredByOperator
        $steps += [pscustomobject]@{screen=$s.screenDeclaredByOperator;timestamp=$s.timestamp;targetPid=$s.targetPid;handle=$s.selectedHandle;status='TECNICO_OK';structure='ESTRUCTURA_REGISTRADA';evidence=$source;native=$v.path;hash=$v.hash;functionality='NO_PROBADA';origin='HISTORICO_NO_CAPTURADO_EN_ESTE_RECORRIDO'}
    }
    foreach($module in Get-DMModules){$steps += [pscustomobject]@{screen=$module;timestamp=$null;targetPid=$null;handle=$null;status='NO_EJECUTADO';structure='NO_VERIFICADO';evidence=$null;native=$null;functionality='NO_PROBADA'}}
    $destination=Join-Path $root 'Documentacion'
    if(Test-Path -LiteralPath (Join-Path $destination 'RESULTADOS_RECORRIDO.md')){$destination=Join-Path $destination ('Recorridos\'+$runId)}
    $origin='SOLO_INFORMES_HISTORICOS; siete modulos restantes NO EJECUTADOS'
}else{
    # Guard previo a cualquier invocacion del inspector. No hay opcion para omitirlo.
    $temp=Join-Path $folder 'TemporalPropio';New-Item -ItemType Directory -Path $temp | Out-Null
    try {
        $context=Get-DMContext $temp
        Assert-DMContext $context.desktop $context.elevated
        Write-DMJson (Join-Path $folder 'contexto.json') $context
    } catch {Write-DMNew (Join-Path $folder 'bloqueo_contexto.txt') ($_|Out-String);throw}
    if($TargetProcessId -eq 0){
        $text=Read-Host 'PID vigente elegido manualmente (numero positivo; no se seleccionan procesos automaticamente)'
        $parsed=0
        if(![int]::TryParse($text,[ref]$parsed) -or $parsed -le 0){throw 'PID invalido'}
        $TargetProcessId=$parsed
    }
    Write-Host 'Solo lectura. No inicie sesion, cree/cierre turnos, cobre, emita, edite, exporte ni cambie configuraciones.'
    Write-Host 'Si el acceso exige una operacion comercial o expone datos privados, seleccione BLOQUEADO.'
    $capture={param($screen,$stepFolder,$chosenPid,$suggestedHandle)
        # Descubrimiento fresco por cada modulo, sobre el PID elegido. Sin titulos.
        $discoveryFolder=Join-Path $stepFolder 'descubrimiento';New-Item -ItemType Directory -Path $discoveryFolder | Out-Null
        $discovery=Invoke-DMTool $root $inspector @{TargetProcessId=$chosenPid;Mode='windows';Screen='SIN_CONTEXTO'} $discoveryFolder
        if(!$discovery.path){throw 'No se obtuvo descubrimiento; revisar logs'}
        $windows=Test-DMCapture $root $discovery.path $chosenPid 0 'SIN_CONTEXTO' 'windows' $discovery.exitCode
        $windows.data.topWindows | Select-Object handle,class,visible,minimized,enabled | Format-Table | Out-Host
        $text=Read-Host "Handle numerico del formulario visible de $screen, verificado manualmente en esta lista (sugerido $suggestedHandle). Escriba CANCELAR para no inspeccionar"
        $chosenHandle=0L
        if(![long]::TryParse($text,[ref]$chosenHandle) -or $chosenHandle -le 0){throw 'Seleccion de handle cancelada o invalida; no se ejecuta native'}
        $candidate=@($windows.data.topWindows|Where-Object {$_.handle -eq $chosenHandle -and $_.visible -eq $true -and $_.minimized -eq $false})
        if($candidate.Count -ne 1){throw 'Handle no figura como ventana visible/no minimizada del PID verificado'}
        $nativeFolder=Join-Path $stepFolder 'captura';New-Item -ItemType Directory -Path $nativeFolder | Out-Null
        $run=Invoke-DMTool $root $inspector @{TargetProcessId=$chosenPid;WindowHandle=$chosenHandle;Mode='native';Screen=$screen} $nativeFolder
        $run|Add-Member -NotePropertyName handle -NotePropertyValue $chosenHandle
        $run
    }
    $reader={param($prompt) Read-Host $prompt}
    $steps=@(Invoke-DMRoute $root $TargetProcessId $WindowHandle $folder $reader $capture)
    $destination=Join-Path $root ('Documentacion\Recorridos\'+$runId)
    $origin='RECORRIDO_INTERACTIVO; Screen declarado, funcionalidad no probada'
}
# Primero persiste los pasos: un fallo posterior de comparacion/informes no los pierde.
Write-DMJson (Join-Path $folder 'pasos.json') @($steps)
$compare={param($before,$after,$logFolder) Invoke-DMTool $root $comparator @{Before=$before;After=$after} $logFolder}
$comparisons=@(Invoke-DMComparisons $root $steps $folder $compare)
Write-DMJson (Join-Path $folder 'comparaciones.json') @($comparisons)
New-DMReports $root $steps $comparisons $destination $origin
Write-DMJson (Join-Path $folder 'manifiesto.json') ([pscustomobject]@{timestamp=(Get-Date -Format o);origin=$origin;reports=$destination;steps=$steps;comparisons=$comparisons;allowedScreen=$allowed})
Write-Host "EVIDENCIA_RECORRIDO=$folder"
Write-Host "INFORMES=$destination"
Write-Host 'Finalizado. Consulte estados y errores por modulo; esto no certifica funciones comerciales.'
$failures=@($steps|Where-Object {$_.status -eq 'ERROR'}).Count + @($comparisons|Where-Object {$_.status -eq 'ERROR'}).Count
if($failures -gt 0){Write-Host "ERRORES_TECNICOS=$failures (los demas pasos e informes se conservaron)";exit 1}
