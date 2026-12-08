param([ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$Perfil='Laboratorio')
$ErrorActionPreference='Stop'
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output | Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
# El ejecutable acepta solo nombre, nunca ruta a una base o perfil anterior.
$process=Start-Process -FilePath (Join-Path $build 'DondeMonin.Alfa02.exe') -ArgumentList $Perfil -PassThru -Wait
if($process.ExitCode -ne 0){throw 'ALFA 0.2 termino con error; conservar perfil y logs'}
