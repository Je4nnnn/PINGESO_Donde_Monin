$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'Falta compilador .NET Framework v4. No se instala automaticamente.'}
$bin=Join-Path $root 'Prototipo\bin'
New-Item -ItemType Directory -Force $bin | Out-Null
& $compiler /nologo /target:winexe /platform:x86 /optimize+ "/out:$bin\DondeMonin.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "$root\Prototipo\src\Core.cs" "$root\Prototipo\src\Program.cs"
if($LASTEXITCODE -ne 0){throw 'Compilacion del prototipo fallida'}
& $compiler /nologo /target:exe /platform:x86 "/out:$bin\Tests.exe" "$root\Prototipo\src\Core.cs" "$root\Prototipo\tests\Tests.cs"
if($LASTEXITCODE -ne 0){throw 'Compilacion de pruebas fallida'}
