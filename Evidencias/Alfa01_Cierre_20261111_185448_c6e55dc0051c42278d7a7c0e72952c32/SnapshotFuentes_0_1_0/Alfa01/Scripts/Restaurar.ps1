param([Parameter(Mandatory=$true)][string]$Backup,[Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$PerfilDestino)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$destination=Join-Path $root ('Alfa01\Perfiles\'+$PerfilDestino)
if(Test-Path -LiteralPath $destination){throw 'Perfil destino existente; no reemplazar'}
$source=(Resolve-Path -LiteralPath $Backup).Path
$output=@(& (Join-Path $PSScriptRoot 'Compilar.ps1'))
$line=@($output|Where-Object {$_ -like 'BUILD=*'})
if($line.Count -ne 1){throw 'Build no identificado'}
$build=$line[0].Substring(6)
& (Join-Path $build 'Maintenance.exe') restore $source $destination
if($LASTEXITCODE -ne 0){throw 'Restauracion no confirmada; conservar perfil parcial sin usarlo'}
