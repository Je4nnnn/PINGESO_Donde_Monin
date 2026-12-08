$ErrorActionPreference='Stop'
& "$PSScriptRoot\Compilar.ps1"
& "$PSScriptRoot\..\Prototipo\bin\Tests.exe"
if($LASTEXITCODE -ne 0){throw 'Pruebas fallidas'}
