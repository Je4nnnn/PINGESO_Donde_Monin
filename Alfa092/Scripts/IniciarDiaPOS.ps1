param(
    [string]$Laboratorio = '',
    [string]$Local = ''
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$cfgFile = Join-Path $PSScriptRoot 'punto_de_venta.json'

if ((!$Laboratorio -or !$Local) -and (Test-Path -LiteralPath $cfgFile)) {
    $cfg = Get-Content -LiteralPath $cfgFile -Raw -Encoding UTF8 | ConvertFrom-Json
    if (!$Laboratorio) { $Laboratorio = [string]$cfg.laboratorio }
    if (!$Local) { $Local = [string]$cfg.local }
}
if (!$Laboratorio) { $Laboratorio = 'Operacion' }
if (!$Local) { throw 'No hay local configurado. Ejecute primero InstalarPC_DonMarco.ps1' }

$profileDir = Join-Path $root ("Alfa092\Laboratorios\$Laboratorio\$Local")
$exe = Join-Path $root 'Alfa092\Entrega\0.9.2-laboratorio\DondeMonin.Alfa092.exe'
$syncScript = Join-Path $root 'Alfa092\Integracion\sync_cloud.py'
if (!(Test-Path -LiteralPath $exe)) { throw "Falta ejecutable POS: $exe" }

# Buscar pythonw.exe para correr sincronizacion 100% oculta (sin ventana negra)
$pyCmd = Get-Command pythonw.exe -ErrorAction SilentlyContinue
if (!$pyCmd) { $pyCmd = Get-Command python.exe -ErrorAction SilentlyContinue }

$dpapiCfg = Join-Path $profileDir 'cloud_sync.dpapi.json'
if ($pyCmd -and (Test-Path -LiteralPath $dpapiCfg)) {
    # Inicia vigilante en segundo plano; sync_cloud.py usa Mutex para evitar duplicados si ya esta corriendo.
    Start-Process -FilePath $pyCmd.Source -ArgumentList @('-B', "`"$syncScript`"", 'vigilar', '--profile', "`"$profileDir`"", '--interval', '15') -WindowStyle Hidden
}

# Abrir el POS y esperar hasta que Don Marco cierre la jornada
$posProc = Start-Process -FilePath $exe -ArgumentList @('--laboratorio-sync', $Laboratorio, $Local) -PassThru
$posProc.WaitForExit()

# Al cerrar el POS, intentar un ultimo envio rapido por si hay internet disponible al cierre
if ($pyCmd -and (Test-Path -LiteralPath $dpapiCfg)) {
    Start-Process -FilePath $pyCmd.Source -ArgumentList @('-B', "`"$syncScript`"", 'sincronizar', '--profile', "`"$profileDir`"") -WindowStyle Hidden
}
