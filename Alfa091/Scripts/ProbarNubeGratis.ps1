param([string]$Build='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if(!$Build){$Build=Join-Path $root 'Alfa091\Entrega\0.9.1-laboratorio'}
$driver=Join-Path $Build 'SyncLab.exe'
if(!(Test-Path -LiteralPath $driver)){throw 'Falta SyncLab verificado; no instalar herramientas'}
$run=Join-Path $root ('Alfa091\Laboratorios\N_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
$log=Join-Path $root ('Evidencias\A091N_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $log | Out-Null

# 1. Pruebas unitarias y de contrato del Cloudflare Worker + D1 (Node.js)
$wi=New-Object Diagnostics.ProcessStartInfo
$wi.FileName=(Get-Command node -ErrorAction Stop).Source
$wi.Arguments='--no-warnings "'+(Join-Path $root 'Alfa091\CloudflareWorker\test_cloudflare_worker.mjs')+'"'
$wi.UseShellExecute=$false;$wi.CreateNoWindow=$true;$wi.RedirectStandardOutput=$true;$wi.RedirectStandardError=$true
$wp=[Diagnostics.Process]::Start($wi);$wOut=$wp.StandardOutput.ReadToEndAsync();$wErr=$wp.StandardError.ReadToEndAsync()
if(!$wp.WaitForExit(60000)){$wp.Kill();$wp.WaitForExit();$wCode=-999}else{$wCode=$wp.ExitCode}
$wOut.Result | Set-Content -Encoding UTF8 (Join-Path $log 'worker_js.txt')
$wErr.Result | Set-Content -Encoding UTF8 (Join-Path $log 'worker_js_error.txt')
Get-Content (Join-Path $log 'worker_js.txt')
if($wCode -ne 0){Get-Content (Join-Path $log 'worker_js_error.txt');throw "FAIL pruebas Cloudflare Worker JS; evidencia=$log"}

# 2. Pruebas E2E C# POS -> sync_cloud.py (DPAPI) -> Cloudflare Worker + D1
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=(Get-Command python -ErrorAction Stop).Source
$info.Arguments='-B "'+(Join-Path $root 'Alfa091\Integracion\test_cloud_sync_e2e.py')+'" "'+$run+'" "'+$driver+'"'
$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=[Diagnostics.Process]::Start($info);$stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
if(!$p.WaitForExit(180000)){$p.Kill();$p.WaitForExit();$code=-999}else{$code=$p.ExitCode}
$stdout.Result | Set-Content -Encoding UTF8 (Join-Path $log 'salida.txt')
$stderr.Result | Set-Content -Encoding UTF8 (Join-Path $log 'error.txt')
[pscustomobject]@{exitCode=$code;workerExitCode=$wCode;build=$Build;laboratorio=$run;utc=[DateTime]::UtcNow.ToString('o');uso='FICTICIO_NO_COMERCIAL'} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $log 'resultado.json')
Get-Content (Join-Path $log 'salida.txt')
if($code -ne 0){Get-Content (Join-Path $log 'error.txt');throw "FAIL pruebas nube gratuita E2E; evidencia=$log"}
Write-Output "LABORATORIO=$run"
Write-Output "EVIDENCIA=$log"
