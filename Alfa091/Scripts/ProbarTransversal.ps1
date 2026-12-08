param([string]$Build='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if(!$Build){$Build=Join-Path $root 'Alfa091\Entrega\0.9.1-laboratorio'}
$driver=Join-Path $Build 'SyncLab.exe'
$maint=Join-Path $Build 'Maintenance.exe'
if(!(Test-Path -LiteralPath $driver) -or !(Test-Path -LiteralPath $maint)){throw 'Faltan binarios verificados (SyncLab/Maintenance); no instalar herramientas'}
$run=Join-Path $root ('Alfa091\Laboratorios\T_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
$log=Join-Path $root ('Evidencias\A091T_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $log | Out-Null
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=(Get-Command python -ErrorAction Stop).Source
$info.Arguments='-B "'+(Join-Path $root 'Alfa091\Integracion\test_transversal.py')+'" "'+$run+'" "'+$driver+'" "'+$maint+'"'
$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=[Diagnostics.Process]::Start($info);$stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
if(!$p.WaitForExit(180000)){$p.Kill();$p.WaitForExit();$code=-999}else{$code=$p.ExitCode}
$stdout.Result | Set-Content -Encoding UTF8 (Join-Path $log 'salida.txt')
$stderr.Result | Set-Content -Encoding UTF8 (Join-Path $log 'error.txt')
[pscustomobject]@{exitCode=$code;build=$Build;laboratorio=$run;utc=[DateTime]::UtcNow.ToString('o');uso='FICTICIO_NO_COMERCIAL'} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $log 'resultado.json')
Get-Content (Join-Path $log 'salida.txt')
if($code -ne 0){Get-Content (Join-Path $log 'error.txt');throw "FAIL pruebas transversales; evidencia=$log"}
Write-Output "LABORATORIO=$run"
Write-Output "EVIDENCIA=$log"
