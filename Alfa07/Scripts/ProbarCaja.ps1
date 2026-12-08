param([Parameter(Mandatory=$true)][string]$Build,[ValidateSet('CashTests','CashUiTests','StockTests','StockUiTests','AdminTests','AdminUiTests')][string]$Test='CashTests')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=Join-Path $root ('Evidencias\Admin07_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $folder | Out-Null
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=Join-Path ([IO.Path]::GetFullPath($Build)) ($Test+'.exe');$info.Arguments='"'+(Join-Path $folder 'Datos')+'"'
$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=[Diagnostics.Process]::Start($info);$stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
if(!$p.WaitForExit(90000)){$p.Kill();$p.WaitForExit();$code=-999}else{$code=$p.ExitCode}
$stdout.Result | Set-Content (Join-Path $folder 'stdout.txt') -Encoding UTF8
$stderr.Result | Set-Content (Join-Path $folder 'stderr.txt') -Encoding UTF8
[pscustomobject]@{test=$Test;exitCode=$code;build=$Build;pid=$p.Id} | ConvertTo-Json | Set-Content (Join-Path $folder 'resultado.json') -Encoding UTF8
Get-Content (Join-Path $folder 'stdout.txt') -Tail 8
Get-Content (Join-Path $folder 'stderr.txt')
Write-Output "EVIDENCIA=$folder"
if($code -ne 0){throw 'Prueba critica de caja no verificada; no avanzar fase'}
