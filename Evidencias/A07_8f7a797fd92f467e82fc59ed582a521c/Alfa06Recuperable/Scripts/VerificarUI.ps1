param([Parameter(Mandatory=$true)][string]$Build)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=Join-Path $root ('Evidencias\A042_UI_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $folder | Out-Null
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=Join-Path $Build 'ReportsUiTests.exe';$info.Arguments='"'+(Join-Path $folder 'Datos')+'"'
$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$process=[Diagnostics.Process]::Start($info);$stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
if(!$process.WaitForExit(90000)){$process.Kill();$process.WaitForExit();$code=-999}else{$code=$process.ExitCode}
$stdout.Result | Set-Content (Join-Path $folder 'stdout.txt') -Encoding UTF8
$stderr.Result | Set-Content (Join-Path $folder 'stderr.txt') -Encoding UTF8
[pscustomobject]@{exitCode=$code;build=$Build;pid=$process.Id} | ConvertTo-Json | Set-Content (Join-Path $folder 'resultado.json') -Encoding UTF8
Get-Content (Join-Path $folder 'stdout.txt') -Tail 8
Get-Content (Join-Path $folder 'stderr.txt')
Write-Output "EVIDENCIA=$folder"
if($code -ne 0){throw 'UI no verificada; conservar evidencia'}
