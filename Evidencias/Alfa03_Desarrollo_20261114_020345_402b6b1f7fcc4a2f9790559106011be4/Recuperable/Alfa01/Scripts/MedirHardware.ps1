$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
# Ejecutar manualmente en el equipo que se quiere medir; no asume que sea Lenovo.
& (Join-Path $PSScriptRoot 'VerificarEntorno.ps1')
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output|Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
$folder=Join-Path $root ('Evidencias\Alfa01_Medicion_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder|Out-Null
[pscustomobject]@{timestamp=(Get-Date -Format o);processor=$env:PROCESSOR_IDENTIFIER;os=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'|Select-Object ProductName,DisplayVersion,CurrentBuildNumber,UBR);assembly=$build;method='1000 commits ficticios y diez procesos de inicio invisible; no rendimiento visual o teclado'}|ConvertTo-Json -Depth 4|Set-Content -Encoding UTF8 (Join-Path $folder 'equipo.json')
try {
    $ErrorActionPreference='Continue'
    & (Join-Path $build 'ReliabilityTests.exe') benchmark (Join-Path $folder 'DatosFicticios') *> (Join-Path $folder 'medicion.txt')
    $code=$LASTEXITCODE
} finally {$ErrorActionPreference='Stop'}
Get-Content (Join-Path $folder 'medicion.txt')
[pscustomobject]@{exitCode=$code;timestamp=(Get-Date -Format o);commercialAcceptance='PENDIENTE';hardwareName='Identificar con equipo.json; no inferir Lenovo'}|ConvertTo-Json|Set-Content -Encoding UTF8 (Join-Path $folder 'resultado.json')
Write-Output "EVIDENCIA=$folder"
if($code -ne 0){throw 'Medicion fallida; revisar evidencia'}
