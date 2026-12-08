param([ValidateSet('Principal','PrincipalObservado','HarnessCorregido','HarnessAntiguo')][string]$Caso='Principal')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=Join-Path $root ('Evidencias\UI3_'+[guid]::NewGuid().ToString('N'))
if($folder.Length+150 -ge 260){throw 'Ruta de laboratorio demasiado larga para archivos auxiliares Framework; usar una copia del proyecto con raiz mas corta, sin cambiar politicas de Windows'}
New-Item -ItemType Directory -Path $folder | Out-Null
$release=Join-Path $root 'Alfa03\Entrega\0.3.0-laboratorio'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $compiler)){throw 'Compilador existente ausente; no instalar'}
Copy-Item -LiteralPath (Join-Path $release 'Maintenance.exe') -Destination $folder
$gac=Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$uia=Get-ChildItem "$gac\UIAutomationClient\*\UIAutomationClient.dll" | Select-Object -First 1 -ExpandProperty FullName
$types=Get-ChildItem "$gac\UIAutomationTypes\*\UIAutomationTypes.dll" | Select-Object -First 1 -ExpandProperty FullName
$base=Get-ChildItem "$gac\WindowsBase\*\WindowsBase.dll" | Select-Object -First 1 -ExpandProperty FullName
foreach($item in @(@{src='ManagedObservation';output='ManagedObservation_r3';refs=@('/reference:System.Windows.Forms.dll')},@{src='LabDataTools';output='LabDataTools_r2';refs=@("/reference:$folder\Maintenance.exe")},@{src='PrincipalDriver';output='PrincipalDriver_r4';refs=@("/reference:$uia","/reference:$types","/reference:$base")})){
    & $compiler /nologo /target:exe /platform:x86 /warnaserror+ "/out:$folder\$($item.output).exe" $item.refs (Join-Path $PSScriptRoot ($item.src+'.cs')) *> (Join-Path $folder ($item.output+'_compilacion.txt'))
    if($LASTEXITCODE -ne 0){throw "Fallo compilando diagnostico: $folder"}
    Copy-Item -LiteralPath (Join-Path $root 'Alfa03\App.config') -Destination (Join-Path $folder ($item.output+'.exe.config'))
}
if($Caso -eq 'Principal' -or $Caso -eq 'PrincipalObservado'){
    $target=Join-Path $folder 'PrincipalDriver_r4.exe'
    $mode=if($Caso -eq 'Principal'){'normal'}else{'observed'}
    $arguments=$mode+' "'+(Join-Path $release 'DondeMonin.Alfa03.exe')+'" "'+(Join-Path $folder 'Caso')+'"'
    $limit=120000
}else{
    $target=Join-Path $folder 'ManagedObservation_r3.exe'
    $mode=if($Caso -eq 'HarnessAntiguo'){'original'}else{'corrected'}
    $assembly=if($Caso -eq 'HarnessAntiguo'){Join-Path $root 'Alfa02\Builds\20261114_011004_9a65651521554aeabf7a3627f35d7b57\SalesUiTests.exe'}else{Join-Path $root 'Alfa03\Builds\20261114_022628_0026b3f815164e67ba2ee1f1facdb130\SalesUiTests.exe'}
    if(!(Test-Path $assembly)){throw 'Binario historico ausente; no sustituirlo silenciosamente por otra version'}
    $arguments=$mode+' "'+$assembly+'" "'+(Join-Path $folder 'Observador')+'" "'+(Join-Path $folder 'DatosFicticios')+'"'
    $limit=25000
}
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=$target;$info.Arguments=$arguments;$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$process=[Diagnostics.Process]::Start($info)
$stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
$timeout=!$process.WaitForExit($limit)
if($timeout){$process.Kill();$process.WaitForExit()}
$stdout.Result | Set-Content -Encoding UTF8 (Join-Path $folder 'stdout.txt')
$stderr.Result | Set-Content -Encoding UTF8 (Join-Path $folder 'stderr.txt')
[pscustomobject]@{case=$Caso;pid=$process.Id;exitCode=$process.ExitCode;timeout=$timeout;timestamp=(Get-Date -Format o);data='FICTICIA';commercialUse='NO_APTO'} | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $folder 'resultado.json')
Write-Output "EVIDENCIA=$folder"
Get-Content (Join-Path $folder 'stdout.txt') -Tail 8
if($timeout -or $process.ExitCode -ne 0){throw 'Escenario detenido. Conservar registros; el harness antiguo puede reproducir un fallo esperado, no se marca PASS.'}
