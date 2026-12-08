$ErrorActionPreference='Stop'
& "$PSScriptRoot\Compilar.ps1"
Start-Process -FilePath "$PSScriptRoot\..\Prototipo\bin\DondeMonin.exe"
