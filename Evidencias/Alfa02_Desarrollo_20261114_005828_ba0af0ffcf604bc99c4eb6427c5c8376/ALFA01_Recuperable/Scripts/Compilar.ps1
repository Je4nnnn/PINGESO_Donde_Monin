$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'Compilador ausente; no instalar automaticamente'}
$release=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full').Release
if($release -lt 533320){throw 'Alfa verificada con Framework 4.8.1 o posterior; no instalar ni asumir compatibilidad con 4.8 limpio'}
$build=Join-Path $root ('Alfa01\Builds\'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $build|Out-Null
$sources=@(Get-ChildItem (Join-Path $root 'Alfa01\src') -Filter '*.cs' -Recurse|Select-Object -ExpandProperty FullName)
& $compiler /nologo /target:winexe /platform:x86 /optimize+ /warnaserror+ /main:DondeMonin.Alfa01.UI.Program "/out:$build\DondeMonin.Alfa01.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll $sources *> (Join-Path $build 'compilacion_ui.txt')
if($LASTEXITCODE -ne 0){throw "UI no compila: $build"}
& $compiler /nologo /target:exe /platform:x86 /optimize+ /warnaserror+ /main:ReliabilityTests "/out:$build\ReliabilityTests.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll $sources "$root\Alfa01\tests\ReliabilityTests.cs" *> (Join-Path $build 'compilacion_tests.txt')
if($LASTEXITCODE -ne 0){throw "Pruebas no compilan: $build"}
& $compiler /nologo /target:exe /platform:x86 /optimize+ /warnaserror+ /main:Maintenance "/out:$build\Maintenance.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll $sources "$root\Alfa01\tools\Maintenance.cs" *> (Join-Path $build 'compilacion_mantenimiento.txt')
if($LASTEXITCODE -ne 0){throw "Herramienta de restauracion no compila: $build"}
foreach($name in @('DondeMonin.Alfa01.exe','ReliabilityTests.exe','Maintenance.exe')){
    Copy-Item -LiteralPath (Join-Path $root 'Alfa01\App.config') -Destination (Join-Path $build ($name+'.config'))
}
Get-FileHash $sources -Algorithm SHA256|ConvertTo-Json -Depth 3|Set-Content -Encoding UTF8 (Join-Path $build 'fuentes.json')
Write-Output "BUILD=$build"
