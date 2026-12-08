param([string]$Build='')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if(!$Build){$Build=Join-Path $root 'Alfa087\Entrega\0.8.7-laboratorio'}
$run=Join-Path $root ('Alfa087\Laboratorios\M_'+[guid]::NewGuid().ToString('N'))
$log=Join-Path $root ('Evidencias\A087M_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $log|Out-Null
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=(Get-Command python -ErrorAction Stop).Source
$info.Arguments='-B "'+(Join-Path $root 'Alfa087\Integracion\test_monthly.py')+'" "'+$run+'" "'+(Join-Path $Build 'VatFixture.exe')+'"'
$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=[Diagnostics.Process]::Start($info);$stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
if(!$p.WaitForExit(120000)){$p.Kill();$p.WaitForExit();$code=-999}else{$code=$p.ExitCode}
$stdout.Result|Set-Content -Encoding UTF8 (Join-Path $log 'salida.txt')
$stderr.Result|Set-Content -Encoding UTF8 (Join-Path $log 'error.txt')
[pscustomobject]@{exitCode=$code;build=$Build;laboratorio=$run;utc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -Encoding UTF8 (Join-Path $log 'resultado.json')
Get-Content (Join-Path $log 'salida.txt')
if($code -ne 0){Get-Content (Join-Path $log 'error.txt');throw "FAIL IVA mensual; evidencia=$log"}
Write-Output "LABORATORIO=$run"
Write-Output "EVIDENCIA=$log"
