# Pruebas de archivos y orquestacion con datos ficticios. Nunca llama al inspector.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'RecorridoFunciones.ps1')
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=Join-Path $root ('Evidencias\PruebasRecorrido_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder|Out-Null
$script:assertions=0
function Assert($Condition,$Message){if(!$Condition){throw "FAIL $Message"};$script:assertions++;Write-Output "PASS $Message"}
function Reject([scriptblock]$Action,[string]$Message){$rejected=$false;try{& $Action|Out-Null}catch{$rejected=$true};Assert $rejected $Message}
foreach($path in @('RecorrerModulos.ps1','RecorridoFunciones.ps1','ProbarRecorrido.ps1')){
    $tokens=$null;$errors=$null
    $null=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot $path),[ref]$tokens,[ref]$errors)
    Assert ($errors.Count -eq 0) "Sintaxis $path"
}
Reject {Assert-DMContext 'CodexSandboxDesktop-ficticio' $false} 'Bloqueo de escritorio aislado (simulado)'
Reject {Assert-DMContext 'Default' $true} 'Bloqueo de elevacion (simulado)'
Assert-DMContext 'Default' $false
Assert $true 'Contexto normal admitido (simulado)'
function New-Fixture([string]$Name,[string]$Screen,[int]$Session=1,[bool]$Visible=$true){
    $dir=Join-Path $folder $Name;New-Item -ItemType Directory -Path $dir|Out-Null
    $s=[pscustomobject]@{timestamp='2026-01-01T12:00:00Z';screenDeclaredByOperator=$Screen;targetPid=123;selectedHandle=456;results=@([pscustomobject]@{mode='native';exitCode=0;timeout=$false;jsonPresent=$true})}
    $n=[pscustomobject]@{timestampUtc='2026-01-01T12:00:00Z';mode='native';target=[pscustomobject]@{pid=123;sessionId=$Session;imagePath='C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe';queryLimitedAllowed=$true};threadDesktop='Default';windowStation='WinSta0';limited=$false;selectedWindow=[pscustomobject]@{handle=456;parent=0;class='TfrmFicticio';visible=$true;enabled=$true;minimized=$false;bounds=@(0,0,800,600)};children=@([pscustomobject]@{handle=789;parent=456;class='TdxButton';visible=$Visible;enabled=$true;bounds=@(0,0,10,10)})}
    Write-DMJson (Join-Path $dir 'resumen.json') $s;Write-DMJson (Join-Path $dir 'native.json') $n
    $dir
}
$good=New-Fixture 'valido' 'REPORTES'
$v=Test-DMCapture $root $good 123 456 REPORTES
Assert ($v.data.children.Count -eq 1) 'Captura ficticia valida'
Reject {Test-DMCapture $root $good 999 456 REPORTES} 'PID discrepante rechazado'
Reject {Test-DMCapture $root $good 123 999 REPORTES} 'Handle discrepante rechazado'
Reject {Test-DMCapture $root $good 123 456 CORTE} 'Screen discrepante rechazado'
Reject {Test-DMCapture $root $good 123 456 REPORTES native 1} 'Exit code no cero rechazado'
Reject {Assert-DMPath $root (Join-Path $root 'README.md')} 'Archivo fuera de Evidencias rechazado'
foreach($case in @('timeout','ruta','sesion','oculta','json','duplicado','sin_resultado','sin_estructura')){
    $dir=New-Fixture ('rechazo_'+$case) REPORTES
    $s=Read-DMJson (Join-Path $dir 'resumen.json');$n=Read-DMJson (Join-Path $dir 'native.json')
    switch($case){
        timeout {$s.results[0].timeout=$true}
        ruta {$n.target.imagePath='C:\FICTICIO\otro.exe'}
        sesion {$n.target.sessionId=$null}
        oculta {$n.selectedWindow.visible=$false}
        json {$s.results[0].jsonPresent=$false}
        duplicado {$n.children[0].handle=456}
        sin_resultado {$s.results=@()}
        sin_estructura {$n.children=$null}
    }
    # Solo fixtures de esta prueba se reescriben; no son evidencia historica.
    $s|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $dir 'resumen.json') -Encoding UTF8
    $n|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $dir 'native.json') -Encoding UTF8
    Reject {Test-DMCapture $root $dir 123 456 REPORTES} "Rechazo $case"
}
Assert ((Get-DMKind TdxButton) -eq 'Boton (clase)') 'Boton clasificado sin accion atribuida'
Assert ((Get-DMKind TVirtualStringTree) -eq 'Lista/tabla candidata') 'Lista clasificada como candidata'
$base=Read-DMJson $v.path
foreach($case in @('pid','sessionId','imagePath','handle','class','threadDesktop')){
    $changed=$base|ConvertTo-Json -Depth 12|ConvertFrom-Json
    switch($case){
        pid {$changed.target.pid=124}
        sessionId {$changed.target.sessionId=2}
        imagePath {$changed.target.imagePath='C:\FICTICIO\otro.exe'}
        handle {$changed.selectedWindow.handle=999}
        class {$changed.selectedWindow.class='TfrmOtro'}
        threadDesktop {$changed.threadDesktop='Otro'}
    }
    Assert (!(Test-DMComparable $base $changed)) "Comparacion incompatible rechazada: $case"
}
$stub=Join-Path $folder 'ProcesoPropioFallido.ps1'
Write-DMNew $stub "Write-Error 'ERROR_FICTICIO_SIN_ELEVENTA'; exit 7"
$stubLogs=Join-Path $folder 'logs_proceso_fallido';New-Item -ItemType Directory -Path $stubLogs|Out-Null
$stubRun=Invoke-DMTool $root $stub @{} $stubLogs
Assert ($stubRun.exitCode -eq 7 -and !$stubRun.path -and (Test-Path (Join-Path $stubLogs 'salida.txt'))) 'Proceso propio fallido conserva exit code y error sin EVIDENCIA'
$script:queue=New-Object 'System.Collections.Generic.Queue[string]'
foreach($answer in @('SI','CONFIRMAR REPORTES','CONFIRMAR CORTE','BLOQUEADO','OMITIR','CONFIRMAR COMPRAS','CONFIRMAR FACTURAS','CONFIRMAR CONFIGURACION')){$script:queue.Enqueue($answer)}
$script:calls=New-Object 'System.Collections.Generic.List[string]'
$reader={param($prompt) $script:queue.Dequeue()}
$capture={param($module,$log,$chosenPid,$chosenHandle)
    $script:calls.Add($module)
    if($module -eq 'CORTE'){throw 'Fallo ficticio del proceso'}
    $session=if($module -eq 'FACTURAS'){2}else{1}
    $dir=New-Fixture ('captura_'+$module) $module $session ($module -ne 'COMPRAS')
    [pscustomobject]@{path=$dir;exitCode=$(if($module -eq 'CONFIGURACION'){1}else{0})}
}
$routeFolder=Join-Path $folder 'ruta_ficticia';New-Item -ItemType Directory -Path $routeFolder|Out-Null
$steps=@(Invoke-DMRoute $root 123 456 $routeFolder $reader $capture)
Assert ($steps.Count -eq 7) 'Siete pasos registrados'
Assert (($steps.status -join ',') -eq 'TECNICO_OK,ERROR,BLOQUEADO,OMITIDO,TECNICO_OK,TECNICO_OK,ERROR') 'Fallo y omisiones no interrumpen recorrido'
Assert ($script:queue.Count -eq 0) 'Confirmacion inespecifica SI rechazada; se exige modulo exacto'
Assert (($script:calls -join ',') -eq 'REPORTES,CORTE,COMPRAS,FACTURAS,CONFIGURACION') 'No hay captura en BLOQUEADO u OMITIDO'
Assert (@($steps|Where-Object {$_.functionality -ne 'NO_PROBADA'}).Count -eq 0) 'Ninguna funcion comercial se marca verificada'
Assert ((Get-ChildItem $routeFolder -Filter registro.json -Recurse).Count -eq 7) 'Persistencia independiente de siete registros'
$compare={param($before,$after,$logs) Invoke-DMTool $root (Join-Path $PSScriptRoot 'Diagnostico\CompararCapturas.ps1') @{Before=$before;After=$after} $logs}
$compFolder=Join-Path $folder 'comparaciones';New-Item -ItemType Directory -Path $compFolder|Out-Null
$diffs=@(Invoke-DMComparisons $root $steps $compFolder $compare)
Assert ($diffs.Count -eq 2 -and $diffs[0].status -eq 'COMPARADO' -and $diffs[1].status -eq 'NO_COMPARABLE') 'Comparacion real sobre fixtures; sesion distinta no comparable'
Assert ($diffs[0].count -eq 1 -and $diffs[0].hidden -eq 1) 'Un cambio visible a oculto calculado'
$failedFolder=Join-Path $folder 'comparador_fallido';New-Item -ItemType Directory -Path $failedFolder|Out-Null
$failed=@(Invoke-DMComparisons $root @($steps[0],$steps[4]) $failedFolder {param($a,$b,$c) [pscustomobject]@{exitCode=1;path=$null}})
Assert ($failed[0].status -eq 'ERROR' -and (Test-Path (Join-Path $failedFolder 'comparacion_01\error.txt'))) 'Error de comparador conservado'
$reportFolder=Join-Path $folder 'informes_ficticios'
New-DMReports $root $steps $diffs $reportFolder 'PRUEBA_FICTICIA_NO_ELEVENTA'
Assert ((Get-ChildItem $reportFolder -File).Count -eq 4) 'Cuatro informes generados'
Reject {New-DMReports $root $steps $diffs $reportFolder 'NO_SOBRESCRIBIR'} 'Informes existentes no sobrescritos'
$text=Get-Content (Join-Path $reportFolder 'INVENTARIO_CONTROLES.md') -Raw -Encoding UTF8
Assert ($text.Contains($steps[0].native) -and $text.Contains('Boton (clase)')) 'Inventario con ruta exacta y tipo tecnico'
Reject {Write-DMNew (Join-Path $reportFolder 'RESULTADOS_RECORRIDO.md') 'otra cosa'} 'CreateNew protege archivos anteriores'
$script:queue.Clear();$script:queue.Enqueue('SALIR')
$stopFolder=Join-Path $folder 'salida_ficticia';New-Item -ItemType Directory -Path $stopFolder|Out-Null
$stopped=@(Invoke-DMRoute $root 123 456 $stopFolder $reader {throw 'No debe capturar'})
Assert ($stopped.Count -eq 7 -and @($stopped|Where-Object {$_.confirmed}).Count -eq 0 -and @($stopped|Where-Object {$_.status -ne 'NO_VERIFICADO'}).Count -eq 0) 'SALIR deja todos pendientes sin capturar'
Write-DMJson (Join-Path $folder 'resultado_pruebas.json') ([pscustomobject]@{assertions=$script:assertions;status='PASS';inspectorInvoked=$false;comparator='Ejecutado solo contra fixtures ficticios';timestamp=(Get-Date -Format o)})
Write-Output "PASS TOTAL $script:assertions"
Write-Output "EVIDENCIA_PRUEBAS=$folder"
