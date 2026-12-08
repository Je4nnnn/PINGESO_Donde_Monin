param([Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,80}$')][string]$Laboratorio,[ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$')][string]$Local='FoodTruck01')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$exe=Join-Path $root 'Alfa084\Entrega\0.8.4-laboratorio\DondeMonin.Alfa084.exe'
& $exe --laboratorio-sync $Laboratorio $Local
