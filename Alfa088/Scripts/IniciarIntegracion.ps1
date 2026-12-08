param([Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9_-]{1,80}$')][string]$Laboratorio,[ValidateRange(1024,65535)][int]$Puerto=18080)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=Join-Path $root ('Alfa088\Laboratorios\'+$Laboratorio)
if(!(Test-Path -LiteralPath (Join-Path $folder 'central.sqlite'))){throw 'Laboratorio inexistente: ejecutar ProbarSincronizacion o ProbarLocalesVariables primero'}
& python -B (Join-Path $root 'Alfa088\Integracion\lab.py') session $folder --port $Puerto
if($LASTEXITCODE -ne 0){throw 'Sesion finalizada con error; conservar laboratorio'}
