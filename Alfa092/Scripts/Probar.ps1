$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output | Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
$folder=Join-Path $root ('Evidencias\A092P_'+(Get-Date -Format yyyyMMdd_HHmmss)+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
foreach($test in @('ReliabilityTests','SalesUiTests','CatalogTests','CatalogUiTests','AuditRecoveryTests','ReportsTests','ReportsUiTests','CashTests','CashUiTests','StockTests','StockUiTests','AdminTests','AdminUiTests','SyncIntegrityTests','CashOpenRecoveryTests','SimpleVatTests','SimpleVatUiTests','PurchaseTests','PurchaseUiTests','SaleVoidWasteTests','SaleVoidWasteUiTests','AdminSyncAuditTests','TransversalTests','PurchaseSyncTests','PrinterUiTests','VatControlTests')){
    $arguments='"'+(Join-Path $folder ($test+'_DatosFicticios'))+'"'
    if($test -eq 'AuditRecoveryTests'){$arguments+=' "'+(Join-Path $build 'ReliabilityTests.exe')+'"'}
    $info=New-Object Diagnostics.ProcessStartInfo
    $info.FileName=Join-Path $build ($test+'.exe');$info.Arguments=$arguments
    $info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
    $process=[Diagnostics.Process]::Start($info)
    $stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
    if(!$process.WaitForExit(90000)){$process.Kill();$process.WaitForExit();$code=-999}else{$code=$process.ExitCode}
    $stdout.Result | Set-Content -Encoding UTF8 (Join-Path $folder ($test+'.txt'))
    $stderr.Result | Set-Content -Encoding UTF8 (Join-Path $folder ($test+'_error.txt'))
    [pscustomobject]@{test=$test;exitCode=$code;pid=$process.Id;build=$build;timestamp=(Get-Date -Format o)} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $folder ($test+'_resultado.json'))
    Get-Content (Join-Path $folder ($test+'.txt')) -Tail 4
    if($code -ne 0){Get-Content (Join-Path $folder ($test+'_error.txt'));throw "Fallo critico: $test; detener funciones. Evidencia=$folder"}
}
[pscustomobject]@{exitCode=0;build=$build;evidence=$folder;timestamp=(Get-Date -Format o);commercialUse='NO_APTO'} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $folder 'resultado.json')
Write-Output "EVIDENCIA=$folder"
Write-Output "BUILD=$build"
