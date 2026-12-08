$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$uia=Get-ChildItem "$framework\UIAutomationClient\*\UIAutomationClient.dll" | Select-Object -First 1 -ExpandProperty FullName
$types=Get-ChildItem "$framework\UIAutomationTypes\*\UIAutomationTypes.dll" | Select-Object -First 1 -ExpandProperty FullName
$base=Get-ChildItem "$framework\WindowsBase\*\WindowsBase.dll" | Select-Object -First 1 -ExpandProperty FullName
& $compiler /nologo /target:exe /platform:x86 /main:GuiSmoke "/out:$root\Prototipo\bin\GuiSmoke.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/reference:$uia" "/reference:$types" "/reference:$base" "$root\Prototipo\src\Core.cs" "$root\Prototipo\src\Program.cs" "$root\Prototipo\tests\GuiSmoke.cs"
if($LASTEXITCODE -ne 0){throw 'Compilacion GUI fallida'}
$p=Start-Process -FilePath "$root\Prototipo\bin\GuiSmoke.exe" -WindowStyle Hidden -PassThru -RedirectStandardOutput "$root\Evidencias\gui.txt" -RedirectStandardError "$root\Evidencias\gui-error.txt"
$null=$p.Handle
if(!$p.WaitForExit(20000)){$p.Kill();throw 'TIMEOUT GUI 20s: solo se termino prueba propia'}
$p.ExitCode | Set-Content "$root\Evidencias\gui-exit.txt"
if($p.ExitCode -ne 0){throw 'Prueba GUI fallida; ver Evidencias/gui.txt'}
Get-Content "$root\Evidencias\gui.txt"
