param([ValidateRange(0,2147483647)][int]$TargetProcessId=0,[ValidateRange(0,9223372036854775807)][long]$WindowHandle=0)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'No se encontro csc de Framework. No se instala ninguna dependencia.'}
$gac=Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$refs=@('UIAutomationClient','UIAutomationTypes','WindowsBase') | ForEach-Object {Get-ChildItem "$gac\$_\*\$_.dll" | Select-Object -First 1 -ExpandProperty FullName}
if($refs.Count -ne 3){throw 'Faltan referencias UIA Framework'}
$refArgs=@($refs | ForEach-Object {"/reference:$_"})
$exe=Join-Path $PSScriptRoot 'ConsultaWindows.exe'
& $compiler /nologo /platform:anycpu /target:exe "/out:$exe" /reference:System.Web.Extensions.dll $refArgs "$PSScriptRoot\ConsultaWindows.cs"
if($LASTEXITCODE -ne 0){throw 'Error de compilacion de la consulta'}
$destination=Join-Path $root ('Evidencias\Continuidad_20261111\consulta-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8)+'.json')
$arguments=@('--pid',"$TargetProcessId",'--out',('"'+$destination+'"'))
if($WindowHandle -gt 0){$arguments+=@('--window',"$WindowHandle")}
$p=Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru
$null=$p.Handle
if(!$p.WaitForExit(20000)){$p.Kill();throw 'TIMEOUT 20s. Solo se detuvo la herramienta propia; no usar evidencia parcial.'}
Write-Output "Resultado: $destination"
if($p.ExitCode -ne 0){throw 'Consulta incompleta o rechazada. Revisar JSON sin suponer exito de UIA.'}
Get-Content -Raw -Encoding UTF8 $destination
