$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$release=Join-Path $root 'Alfa092\Entrega\0.9.2-laboratorio'
$folder=Join-Path $root ('Alfa092\Laboratorios\U_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $folder|Out-Null
function Run-Owned([string]$exe,[string]$arguments,[string]$prefix){
    $info=New-Object Diagnostics.ProcessStartInfo
    $info.FileName=$exe;$info.Arguments=$arguments;$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
    $p=[Diagnostics.Process]::Start($info);$stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
    if(!$p.WaitForExit(120000)){$p.Kill();$p.WaitForExit();$code=-999}else{$code=$p.ExitCode}
    $stdout.Result|Set-Content -Encoding UTF8 (Join-Path $folder ($prefix+'.txt'))
    $stderr.Result|Set-Content -Encoding UTF8 (Join-Path $folder ($prefix+'_error.txt'))
    [pscustomobject]@{exitCode=$code;pid=$p.Id;exe=$exe;utc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -Encoding UTF8 (Join-Path $folder ($prefix+'_resultado.json'))
    Get-Content (Join-Path $folder ($prefix+'.txt')) -Tail 4
    if($code -ne 0){throw "Recorrido no verificado; conservar $folder"}
}
Run-Owned (Join-Path $release 'SyncLab.exe') ('"'+$folder+'"') 'fixture'
Run-Owned (Join-Path $release 'CashOpenPath.exe') ('"'+$folder+'" fixed') 'interfaz'
$python=(Get-Command python).Source
Run-Owned $python ('-B "'+(Join-Path $root 'Alfa092\Integracion\test_caja_sync.py')+'" "'+$folder+'"') 'sync_ui'
Write-Output ('LABORATORIO='+$folder)
