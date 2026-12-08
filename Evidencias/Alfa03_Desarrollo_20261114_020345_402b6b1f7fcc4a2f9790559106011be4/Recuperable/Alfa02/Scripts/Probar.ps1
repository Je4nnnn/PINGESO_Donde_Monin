$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output | Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
$folder=Join-Path $root ('Evidencias\Alfa02_Pruebas_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
foreach($test in @('ReliabilityTests','SalesUiTests','AuditRecoveryTests')){
    $arguments=@((Join-Path $folder ($test+'_DatosFicticios')))
    if($test -eq 'AuditRecoveryTests'){$arguments+=Join-Path $build 'ReliabilityTests.exe'}
    try {
        $ErrorActionPreference='Continue'
        & (Join-Path $build ($test+'.exe')) @arguments *> (Join-Path $folder ($test+'.txt'))
        $code=$LASTEXITCODE
    } finally {$ErrorActionPreference='Stop'}
    [pscustomobject]@{test=$test;exitCode=$code;build=$build;timestamp=(Get-Date -Format o)} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $folder ($test+'_resultado.json'))
    Get-Content (Join-Path $folder ($test+'.txt'))
    if($code -ne 0){throw "Fallo: $test. Se detiene la incorporacion de funciones. Evidencia: $folder"}
}
[pscustomobject]@{exitCode=0;build=$build;evidence=$folder;timestamp=(Get-Date -Format o);commercialUse='NO_APTO';powerLoss='NO_VERIFICADO'} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $folder 'resultado.json')
Write-Output "EVIDENCIA=$folder"
Write-Output "BUILD=$build"
