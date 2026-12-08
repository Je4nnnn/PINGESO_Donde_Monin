param([ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$Perfil='Laboratorio')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output|Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
$profile=Join-Path $root ('Alfa01\Perfiles\'+$Perfil)
& (Join-Path $build 'DondeMonin.Alfa01.exe') $profile
if($LASTEXITCODE -ne 0){throw 'Alfa termino con error; conservar perfil'}
