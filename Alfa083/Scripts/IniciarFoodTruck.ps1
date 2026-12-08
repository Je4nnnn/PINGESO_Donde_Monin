param([Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,80}$')][string]$Laboratorio,[ValidateSet('FoodTruck01','FoodTruck02','FoodTruck03')][string]$Local='FoodTruck01')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$exe=Join-Path $root 'Alfa083\Entrega\0.8.3-laboratorio\DondeMonin.Alfa083.exe'
& $exe --laboratorio-sync $Laboratorio $Local
