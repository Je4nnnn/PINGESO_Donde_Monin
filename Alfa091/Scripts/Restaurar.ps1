param([Parameter(Mandatory=$true)][string]$Respaldo,[Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$PerfilNuevo)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$tool=Join-Path $root 'Alfa091\Entrega\0.9.1-laboratorio\Maintenance.exe'
$destination=Join-Path $root ('Alfa091\Perfiles\'+$PerfilNuevo)
& $tool restore ([IO.Path]::GetFullPath($Respaldo)) $destination
if($LASTEXITCODE -ne 0){throw 'Restauracion no confirmada; no se reemplaza ningun perfil existente'}
