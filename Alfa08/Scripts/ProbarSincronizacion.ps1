param([string]$Build='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if(!$Build){$Build=Join-Path $root 'Alfa08\Entrega\0.8.0-laboratorio'}
$driver=Join-Path $Build 'SyncLab.exe'
if(!(Test-Path -LiteralPath $driver)){throw 'Falta SyncLab verificado; no instalar herramientas'}
$run=Join-Path $root ('Alfa08\Laboratorios\I_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
$log=Join-Path $root ('Evidencias\Alfa08_Sync_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $log | Out-Null
& python -B (Join-Path $root 'Alfa08\Integracion\test_lab.py') $run $driver *> (Join-Path $log 'salida.txt')
$code=$LASTEXITCODE
[pscustomobject]@{exitCode=$code;laboratorio=$run;build=$Build;utc=[DateTime]::UtcNow.ToString('o');uso='FICTICIO_NO_COMERCIAL'} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $log 'resultado.json')
Get-Content (Join-Path $log 'salida.txt')
if($code -ne 0){throw "FAIL: detener avance; evidencia=$log"}
Write-Output "LABORATORIO=$run"
Write-Output "EVIDENCIA=$log"
