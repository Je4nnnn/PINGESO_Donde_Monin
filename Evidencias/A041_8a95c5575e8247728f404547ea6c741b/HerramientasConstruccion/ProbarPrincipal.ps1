param([ValidateSet('normal','observed')][string]$Modo='normal')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=Join-Path $root ('Evidencias\UI4_'+[guid]::NewGuid().ToString('N'))
if($folder.Length+150 -ge 260){throw 'Raiz demasiado larga; usar copia completa del proyecto en ruta mas corta'}
New-Item -ItemType Directory $folder | Out-Null
$release=Join-Path $root 'Alfa041\Entrega\0.4.1-laboratorio'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
Copy-Item (Join-Path $release 'Maintenance.exe') $folder
$gac=Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$uia=Get-ChildItem "$gac\UIAutomationClient\*\UIAutomationClient.dll" | Select-Object -First 1 -ExpandProperty FullName
$types=Get-ChildItem "$gac\UIAutomationTypes\*\UIAutomationTypes.dll" | Select-Object -First 1 -ExpandProperty FullName
$base=Get-ChildItem "$gac\WindowsBase\*\WindowsBase.dll" | Select-Object -First 1 -ExpandProperty FullName
foreach($item in @(@{src='ManagedObservation';output='ManagedObservation_r3';refs=@('/reference:System.Windows.Forms.dll')},@{src='LabDataTools';output='LabDataTools_r2';refs=@("/reference:$folder\Maintenance.exe")},@{src='PrincipalDriver';output='PrincipalDriver';refs=@("/reference:$uia","/reference:$types","/reference:$base")})){
    & $compiler /nologo /target:exe /platform:x86 /warnaserror+ "/out:$folder\$($item.output).exe" $item.refs (Join-Path $root ('Alfa041\tools\Diagnostico\'+$item.src+'.cs')) *> (Join-Path $folder ($item.src+'_compilacion.txt'))
    if($LASTEXITCODE -ne 0){throw "Compilacion diagnostico fallida: $folder"}
    Copy-Item (Join-Path $root 'Alfa041\App.config') (Join-Path $folder ($item.output+'.exe.config'))
}
$info=New-Object Diagnostics.ProcessStartInfo
$info.FileName=Join-Path $folder 'PrincipalDriver.exe';$info.Arguments=$Modo+' "'+(Join-Path $release 'DondeMonin.Alfa041.exe')+'" "'+(Join-Path $folder 'Caso')+'"'
$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$process=[Diagnostics.Process]::Start($info);$stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync()
$watch=[Diagnostics.Stopwatch]::StartNew();while(!$process.WaitForExit(1000) -and $watch.ElapsedMilliseconds -lt 120000){}
$timeout=!$process.HasExited
if($timeout){$process.Kill();$process.WaitForExit()}
$stdout.Result | Set-Content (Join-Path $folder 'stdout.txt') -Encoding UTF8
$stderr.Result | Set-Content (Join-Path $folder 'stderr.txt') -Encoding UTF8
[pscustomobject]@{mode=$Modo;exitCode=$process.ExitCode;timeout=$timeout;pid=$process.Id;exe=(Join-Path $release 'DondeMonin.Alfa041.exe')} | ConvertTo-Json | Set-Content (Join-Path $folder 'resultado.json') -Encoding UTF8
Write-Output "EVIDENCIA=$folder"
Get-Content (Join-Path $folder 'stdout.txt') -Tail 12
if($timeout -or $process.ExitCode -ne 0){throw 'Escenario detenido; conservar evidencia y no continuar funciones'}
