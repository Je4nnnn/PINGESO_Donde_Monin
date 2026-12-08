param([Parameter(Mandatory=$true)][string]$Respaldo,[Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$PerfilNuevo)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output | Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
$destination=Join-Path $root ('Alfa02\Perfiles\'+$PerfilNuevo)
& (Join-Path $build 'Maintenance.exe') restore ([IO.Path]::GetFullPath($Respaldo)) $destination
if($LASTEXITCODE -ne 0){throw 'Restauracion no confirmada; conservar evidencia'}
