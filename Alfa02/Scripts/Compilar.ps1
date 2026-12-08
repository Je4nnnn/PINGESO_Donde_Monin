$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $compiler)){throw 'Compilador existente no disponible; no instalar'}
$release=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full').Release
if($release -lt 533320){throw 'Se requiere runtime Framework 4.8.1 ya presente; no instalar automaticamente'}
$build=Join-Path $root ('Alfa02\Builds\'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $build | Out-Null
$sources=@(Get-ChildItem (Join-Path $root 'Alfa02\src') -Recurse -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$fixture=Join-Path $root 'Alfa02\tests\Fixtures\Alfa01Program.cs'
$targets=@(
    @{name='DondeMonin.Alfa02';main='DondeMonin.Alfa02.UI.Program';kind='winexe';extra=@()},
    @{name='ReliabilityTests';main='ReliabilityTests';kind='exe';extra=@($fixture,(Join-Path $root 'Alfa02\tests\ReliabilityTests.cs'))},
    @{name='AuditRecoveryTests';main='AuditRecoveryTests';kind='exe';extra=@((Join-Path $root 'Alfa02\tests\AuditRecoveryTests.cs'))},
    @{name='SalesUiTests';main='SalesUiTests';kind='exe';extra=@((Join-Path $root 'Alfa02\tests\SalesUiTests.cs'))},
    @{name='Maintenance';main='Maintenance';kind='exe';extra=@((Join-Path $root 'Alfa02\tools\Maintenance.cs'))}
)
foreach($target in $targets){
    $allSources=@($sources)+@($target.extra)
    & $compiler /nologo "/target:$($target.kind)" /platform:x86 /optimize+ /warnaserror+ "/main:$($target.main)" "/out:$build\$($target.name).exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll $allSources *> (Join-Path $build ('compilacion_'+$target.name+'.txt'))
    if($LASTEXITCODE -ne 0){throw "Compilacion fallida; evidencia: $build"}
    Copy-Item -LiteralPath (Join-Path $root 'Alfa02\App.config') -Destination (Join-Path $build ($target.name+'.exe.config'))
}
$inputs=@($sources)+@((Get-ChildItem (Join-Path $root 'Alfa02\tests') -Recurse -Filter '*.cs').FullName)+@((Join-Path $root 'Alfa02\tools\Maintenance.cs'))
Get-FileHash -LiteralPath $inputs -Algorithm SHA256 | ConvertTo-Json -Depth 3 | Set-Content -Encoding UTF8 (Join-Path $build 'fuentes.json')
Write-Output "BUILD=$build"
