param(
    [Parameter(Mandatory=$true)][ValidateSet('bootstrap','enrolar','sincronizar','vigilar')][string]$Accion,
    [string]$Url='',
    [string]$Perfil='',
    [string]$NombreVisible='',
    [ValidateRange(5,300)][int]$IntervaloSeg=15
)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$script=Join-Path $root 'Alfa092\Integracion\sync_cloud.py'
$py=(Get-Command python -ErrorAction Stop).Source

if($Accion -eq 'bootstrap'){
    if(!$Url){throw 'Indique -Url https://...'}
    & $py -B $script bootstrap --url $Url
}elseif($Accion -eq 'enrolar'){
    if(!$Url -or !$Perfil){throw 'Indique -Url https://... y -Perfil <carpeta>'}
    $argsList=@('-B',$script,'enrolar','--url',$Url,'--profile',$Perfil)
    if($NombreVisible){$argsList+=@('--display-name',$NombreVisible)}
    & $py @argsList
}elseif($Accion -eq 'sincronizar'){
    if(!$Perfil){throw 'Indique -Perfil <carpeta>'}
    & $py -B $script sincronizar --profile $Perfil
}elseif($Accion -eq 'vigilar'){
    if(!$Perfil){throw 'Indique -Perfil <carpeta>'}
    & $py -B $script vigilar --profile $Perfil --interval $IntervaloSeg
}
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
