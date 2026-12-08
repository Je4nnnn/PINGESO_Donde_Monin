$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=Join-Path $root ('Evidencias\Alfa01_Entorno_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder|Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'Compilador ausente; no instalar'}
$release=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full').Release
if($release -lt 533320){throw 'Se requiere runtime 4.8.1 ya presente para esta alfa verificada; no instalar'}
$before=@(Get-ChildItem (Join-Path $root 'Prototipo'),(Join-Path $root 'Documentacion'),(Join-Path $root 'Herramientas/InspectorEleventa') -File -Recurse|Get-FileHash -Algorithm SHA256)
$before|ConvertTo-Json -Depth 3|Set-Content -Encoding UTF8 (Join-Path $folder 'hashes_previos.json')
[pscustomobject]@{timestamp=(Get-Date -Format o);os=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'|Select-Object ProductName,DisplayVersion,CurrentBuildNumber,UBR,EditionID);framework=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full'|Select-Object Release,Version);processor=$env:PROCESSOR_IDENTIFIER;sqlite=(Get-Item (Join-Path $env:WINDIR 'SysWOW64\winsqlite3.dll')|Select-Object FullName,Length,@{n='Version';e={$_.VersionInfo.FileVersion}})}|ConvertTo-Json -Depth 5|Set-Content -Encoding UTF8 (Join-Path $folder 'entorno.json')
& $compiler /nologo /target:exe /platform:x86 /optimize+ /warnaserror+ "/out:$folder\Probe.exe" "$root\Alfa01\src\Persistence\Sqlite.cs" "$root\Alfa01\tests\Probe.cs" *> (Join-Path $folder 'compilacion_sonda.txt')
if($LASTEXITCODE -ne 0){throw "Sonda no compila: $folder"}
Copy-Item -LiteralPath (Join-Path $root 'Alfa01\App.config') -Destination (Join-Path $folder 'Probe.exe.config')
& (Join-Path $folder 'Probe.exe') $folder *> (Join-Path $folder 'sonda.txt')
$code=$LASTEXITCODE
Get-Content (Join-Path $folder 'sonda.txt')
if($code -ne 0){throw 'Sonda fallida; no habilitar persistencia alfa'}
# Baseline original: binarios/logs nuevos, sin renovar Prototipo/bin.
& $compiler /nologo /target:exe /platform:x86 "/out:$folder\TestsOriginales.exe" "$root\Prototipo\src\Core.cs" "$root\Prototipo\tests\Tests.cs" *> (Join-Path $folder 'compilacion_original.txt')
if($LASTEXITCODE -ne 0){throw 'Baseline no compila'}
& (Join-Path $folder 'TestsOriginales.exe') *> (Join-Path $folder 'dominio_original.txt')
if($LASTEXITCODE -ne 0){throw 'Baseline falla'}
foreach($h in $before){if((Get-FileHash -LiteralPath $h.Path).Hash -ne $h.Hash){throw 'Archivo anterior alterado'}}
[pscustomobject]@{probeExitCode=$code;originalTestsExitCode=0;unchangedFiles=$before.Count;status='DEPENDENCIAS_MINIMAS_VERIFICADAS_SOLO_LABORATORIO';Lenovo='NO_MEDIDO';distributionSecurity='NO_CERTIFICADA'}|ConvertTo-Json|Set-Content -Encoding UTF8 (Join-Path $folder 'resultado.json')
Write-Output "EVIDENCIA=$folder"
