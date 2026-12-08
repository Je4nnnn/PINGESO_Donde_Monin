$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $compiler)){throw 'Compilador existente no disponible; no instalar'}
$release=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full').Release
if($release -lt 533320){throw 'Se requiere runtime Framework 4.8.1 ya presente; no instalar automaticamente'}
$build=Join-Path $root ('Alfa090\Builds\'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $build | Out-Null
$sources=@(Get-ChildItem (Join-Path $root 'Alfa090\src') -Recurse -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$fixture=Join-Path $root 'Alfa090\tests\Fixtures\Alfa01Program.cs'
$targets=@(
    @{name='VatFixture';main='VatFixture';kind='exe';extra=@((Join-Path $root 'Alfa090\tools\VatFixture.cs'))},
    @{name='SimpleVatTests';main='SimpleVatTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\SimpleVatTests.cs'))},
    @{name='SimpleVatUiTests';main='SimpleVatUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\SimpleVatUiTests.cs'))},
    @{name='PurchaseTests';main='PurchaseTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\PurchaseTests.cs'))},
    @{name='PurchaseUiTests';main='PurchaseUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\PurchaseUiTests.cs'))},
    @{name='SaleVoidWasteTests';main='SaleVoidWasteTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\SaleVoidWasteTests.cs'))},
    @{name='SaleVoidWasteUiTests';main='SaleVoidWasteUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\SaleVoidWasteUiTests.cs'))},
    @{name='AdminSyncAuditTests';main='AdminSyncAuditTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\AdminSyncAuditTests.cs'))},
    @{name='TransversalTests';main='TransversalTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\TransversalTests.cs'))},
    @{name='PurchaseSyncTests';main='PurchaseSyncTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\PurchaseSyncTests.cs'))},
    @{name='PrinterUiTests';main='PrinterUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\PrinterUiTests.cs'))},
    @{name='CashOpenRecoveryTests';main='CashOpenRecoveryTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\CashOpenRecoveryTests.cs'))},
    @{name='CashOpenPath';main='CashOpenPath';kind='exe';extra=@((Join-Path $root 'Alfa090\Diagnostico\CashOpenPath.cs'))},
    @{name='SyncIntegrityTests';main='SyncIntegrityTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\SyncIntegrityTests.cs'))},
    @{name='SyncLab';main='SyncLab';kind='exe';extra=@((Join-Path $root 'Alfa090\tools\SyncLab.cs'))},
    @{name='AdminTests';main='AdminTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\AdminTests.cs'))},
    @{name='AdminUiTests';main='AdminUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\AdminUiTests.cs'))},
    @{name='StockTests';main='StockTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\StockTests.cs'))},
    @{name='StockUiTests';main='StockUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\StockUiTests.cs'))},
    @{name='CashTests';main='CashTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\CashTests.cs'))},
    @{name='CashUiTests';main='CashUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\CashUiTests.cs'))},
    @{name='DondeMonin.Alfa090';main='DondeMonin.Alfa03.UI.Program';kind='winexe';extra=@()},
    @{name='ReliabilityTests';main='ReliabilityTests';kind='exe';extra=@($fixture,(Join-Path $root 'Alfa090\tests\ReliabilityTests.cs'))},
    @{name='AuditRecoveryTests';main='AuditRecoveryTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\AuditRecoveryTests.cs'))},
    @{name='SalesUiTests';main='LegacyUiEntry';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\SalesUiTests.cs'))},
    @{name='CatalogUiTests';main='CatalogUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\CatalogUiTests.cs'),(Join-Path $root 'Alfa090\tests\CatalogTests.cs'))},
    @{name='ReportsUiTests';main='ReportsUiTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\ReportsUiTests.cs'))},
    @{name='ReportsTests';main='ReportsTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\ReportsTests.cs'))},
    @{name='CatalogTests';main='CatalogTests';kind='exe';extra=@((Join-Path $root 'Alfa090\tests\CatalogTests.cs'))},
    @{name='CatalogTools';main='CatalogTools';kind='exe';extra=@((Join-Path $root 'Alfa090\tools\CatalogTools.cs'))},
    @{name='Maintenance';main='Maintenance';kind='exe';extra=@((Join-Path $root 'Alfa090\tools\Maintenance.cs'))}
)
foreach($target in $targets){
    $allSources=@($sources)+@($target.extra)
    if($target.name -eq 'SalesUiTests'){$allSources+=@((Join-Path $root 'Alfa090\tests\LegacyUiEntry.cs'),(Join-Path $root 'Alfa090\tests\Fixtures\Alfa02\Program.cs'),(Join-Path $root 'Alfa090\tests\Fixtures\Alfa02\ProductSearchForm.cs'))}
    & $compiler /nologo "/target:$($target.kind)" /platform:x86 /optimize+ /warnaserror+ "/main:$($target.main)" "/out:$build\$($target.name).exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll /reference:System.Xml.Linq.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll $allSources *> (Join-Path $build ('compilacion_'+$target.name+'.txt'))
    if($LASTEXITCODE -ne 0){throw "Compilacion fallida; evidencia: $build"}
    Copy-Item -LiteralPath (Join-Path $root 'Alfa090\App.config') -Destination (Join-Path $build ($target.name+'.exe.config'))
}
$inputs=@($sources)+@((Get-ChildItem (Join-Path $root 'Alfa090\tests') -Recurse -Filter '*.cs').FullName)+@((Get-ChildItem (Join-Path $root 'Alfa090\tools') -Recurse -Filter '*.cs').FullName)+@((Join-Path $root 'Alfa090\Diagnostico\CashOpenPath.cs'))
Get-FileHash -LiteralPath $inputs -Algorithm SHA256 | ConvertTo-Json -Depth 3 | Set-Content -Encoding UTF8 (Join-Path $build 'fuentes.json')
Write-Output "BUILD=$build"
