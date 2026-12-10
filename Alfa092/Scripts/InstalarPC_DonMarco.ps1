param(
    [Parameter(Mandatory = $true)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$')][string]$Local,
    [string]$NombreVisible = '',
    [string]$Url = 'https://donde-monin-panel.donde-monin-lab.workers.dev',
    [string]$Laboratorio = 'Operacion',
    [int]$IntervaloSeg = 15,
    [switch]$SinTareaInicio
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if (!$NombreVisible) { $NombreVisible = $Local }

$posExe = Join-Path $root 'Alfa092\Entrega\0.9.2-laboratorio\DondeMonin.Alfa092.exe'
$syncLabExe = Join-Path $root 'Alfa092\Entrega\0.9.2-laboratorio\SyncLab.exe'
$syncPy = Join-Path $root 'Alfa092\Integracion\sync_cloud.py'
if (!(Test-Path -LiteralPath $posExe) -or !(Test-Path -LiteralPath $syncLabExe)) {
    throw 'Faltan binarios compilados en Alfa092\Entrega\0.9.2-laboratorio'
}

$pyExe = (Get-Command python.exe -ErrorAction Stop).Source
$pywCmd = Get-Command pythonw.exe -ErrorAction SilentlyContinue
$pywExe = if ($pywCmd) { $pywCmd.Source } else { $pyExe }

$labDir = Join-Path $root ("Alfa092\Laboratorios\$Laboratorio")
$profileDir = Join-Path $labDir $Local
New-Item -ItemType Directory -Force -Path $labDir | Out-Null

$dbPath = Join-Path $profileDir 'alfa01.sqlite'
if (!(Test-Path -LiteralPath $dbPath)) {
    Write-Output "Inicializando base local para '$Local'..."
    & $syncLabExe --init-local $profileDir $Local 0
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo inicializar base local del punto de venta' }
} else {
    Write-Output "Base local existente conservada: $profileDir"
}

$dpapiFile = Join-Path $profileDir 'cloud_sync.dpapi.json'
if (!(Test-Path -LiteralPath $dpapiFile)) {
    Write-Output "Enrolando '$Local' ($NombreVisible) en $Url..."
    & $pyExe -B $syncPy enrolar --url $Url --profile $profileDir --display-name $NombreVisible
    if ($LASTEXITCODE -ne 0) { throw 'Error enrolando punto de venta en Cloudflare' }
} else {
    Write-Output "Credencial cifrada DPAPI ya presente en $dpapiFile"
}

# Guardar configuracion no sensible de arranque diario para este PC
$cfgPath = Join-Path $PSScriptRoot 'punto_de_venta.json'
[pscustomobject]@{
    laboratorio = $Laboratorio
    local = $Local
    nombreVisible = $NombreVisible
    url = $Url
    actualizadoUtc = [DateTime]::UtcNow.ToString('o')
} | ConvertTo-Json | Set-Content -Encoding UTF8 $cfgPath

# Crear accesos directos limpios en el Escritorio para Don Marco
$desktop = [Environment]::GetFolderPath('Desktop')
$vbsPath = Join-Path $PSScriptRoot 'EjecutarOculto.vbs'
$wsh = New-Object -ComObject WScript.Shell

$posLink = $wsh.CreateShortcut((Join-Path $desktop 'DONDE MONIN - Abrir Caja.lnk'))
$posLink.TargetPath = Join-Path $env:WINDIR 'System32\wscript.exe'
$posLink.Arguments = "`"$vbsPath`""
$posLink.WorkingDirectory = $root
$posLink.Description = "Abrir Punto de Venta Donde Monin ($NombreVisible)"
$posLink.IconLocation = "$posExe,0"
$posLink.Save()

$panelUrlFile = Join-Path $desktop 'DONDE MONIN - Panel Web.url'
"[InternetShortcut]`r`nURL=$Url/`r`n" | Set-Content -Encoding ASCII $panelUrlFile

# Registrar sincronizacion automatica silenciosa al iniciar sesion en Windows (sin requerir Admin)
if (!$SinTareaInicio) {
    $taskName = "DondeMonin_Sync_$Local"
    $taskArgs = "-B `"$syncPy`" vigilar --profile `"$profileDir`" --interval $IntervaloSeg"
    try {
        $action = New-ScheduledTaskAction -Execute $pywExe -Argument $taskArgs -WorkingDirectory $root
        $trigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME
        $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -ExecutionTimeLimit ([TimeSpan]::Zero)
        Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Description "Sincronizacion automatica offline->nube para Donde Monin ($Local)" -Force | Out-Null
        Start-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
        Write-Output "Tarea programada automatica creada e iniciada: $taskName"
    } catch {
        Write-Warning "No se pudo registrar tarea programada ($($_.Exception.Message)). El vigilante igual arrancara al abrir el acceso directo del Escritorio."
    }
}

Write-Output "INSTALACION COMPLETA PARA: $NombreVisible ($Local)"
Write-Output "Acceso directo creado en Escritorio: DONDE MONIN - Abrir Caja"
