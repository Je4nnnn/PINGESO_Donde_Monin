param([ValidatePattern('^[A-Za-z0-9_-]{1,40}$')][string]$Perfil='Ficticio')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$exe=Join-Path $root 'Alfa092\Entrega\0.9.2-laboratorio\DondeMonin.Alfa092.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Entrega ausente; compilar y verificar antes de preparar otra entrega'}
& $exe $Perfil
