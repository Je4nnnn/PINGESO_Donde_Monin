param([ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$Perfil='Ficticio')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$exe=Join-Path $root 'Alfa089\Entrega\0.8.9-laboratorio\DondeMonin.Alfa089.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Entrega ausente; compilar y verificar antes de preparar otra entrega'}
& $exe $Perfil
