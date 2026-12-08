param([string]$Build='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if(!$Build){$Build=Join-Path $root 'Alfa081\Entrega\0.8.1-laboratorio'}
$driver=Join-Path $Build 'SyncLab.exe'
if(!(Test-Path -LiteralPath $driver)){throw 'Falta SyncLab verificado; no instalar herramientas'}
$run=Join-Path $root ('Alfa081\Laboratorios\I_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
$log=Join-Path $root ('Evidencias\Alfa081_Sync_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $log | Out-Null
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=(Get-Command python -ErrorAction Stop).Source
$info.Arguments='-B "'+(Join-Path $root 'Alfa081\Integracion\test_sync081.py')+'" "'+$run+'" "'+$driver+'"'
$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$process=[Diagnostics.Process]::Start($info)
$stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
if(!$process.WaitForExit(180000)){$process.Kill();$process.WaitForExit();$code=-999}else{$code=$process.ExitCode}
$stdout.Result | Set-Content -Encoding UTF8 (Join-Path $log 'salida.txt')
$stderr.Result | Set-Content -Encoding UTF8 (Join-Path $log 'error.txt')
[pscustomobject]@{exitCode=$code;laboratorio=$run;build=$Build;utc=[DateTime]::UtcNow.ToString('o');uso='FICTICIO_NO_COMERCIAL'} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $log 'resultado.json')
Get-Content (Join-Path $log 'salida.txt')
if($code -ne 0){Get-Content (Join-Path $log 'error.txt');throw "FAIL: detener avance; evidencia=$log"}
Write-Output "LABORATORIO=$run"
Write-Output "EVIDENCIA=$log"
