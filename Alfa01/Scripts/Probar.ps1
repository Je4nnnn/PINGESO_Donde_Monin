$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output|Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
$folder=Join-Path $root ('Evidencias\Alfa01_Pruebas_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder|Out-Null
$data=Join-Path $folder 'DatosFicticios'
try {
    $ErrorActionPreference='Continue'
    & (Join-Path $build 'ReliabilityTests.exe') $data *> (Join-Path $folder 'pruebas.txt')
    $code=$LASTEXITCODE
} finally {$ErrorActionPreference='Stop'}
Get-Content (Join-Path $folder 'pruebas.txt')
[pscustomobject]@{exitCode=$code;timestamp=(Get-Date -Format o);build=$build;data=$data;Lenovo='NO_MEDIDO';powerLoss='NO_PROBADO';commercialUse='NO_APTO'}|ConvertTo-Json|Set-Content -Encoding UTF8 (Join-Path $folder 'resultado.json')
Write-Output "EVIDENCIA=$folder"
if($code -ne 0){throw 'Pruebas alfa fallidas; revisar evidencia, no renovar perfiles anteriores'}
