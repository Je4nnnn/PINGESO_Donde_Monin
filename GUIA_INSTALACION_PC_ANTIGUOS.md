# Guía de Dependencias e Instalación — Computadores Antiguos (DONDE MONIN ALFA 0.9.2)

> **Propósito de este documento:** Permitir que un desarrollador o un agente **Antigravity** instalado en cualquiera de los computadores antiguos de Don Marco verifique dependencias, instale lo mínimo faltante y deje el Punto de Venta (`POS`) + Sincronización Automática en la Nube funcionando con **doble clic**.

---

## 1. Arquitectura en cada computador de Don Marco

- Cada computador de punto de venta opera **100% offline** con SQLite local y un ejecutable precompilado (`Alfa092\Entrega\0.9.2-laboratorio\DondeMonin.Alfa092.exe`). **No requiere Visual Studio, ni Node.js, ni Wrangler, ni base de datos externa instalada.**
- La sincronización hacia Cloudflare (`https://donde-monin-panel.dondemonin10.workers.dev`) corre en segundo plano usando Python estándar + cifrado **Windows DPAPI** (`cloud_sync.dpapi.json`).
- Ruta recomendada de instalación en cada PC antiguo: **`C:\DM`** (ruta corta sin espacios; `Program.cs` bloquea rutas largas `>= 260` caracteres para archivos de respaldo/journal).

---

## 2. Dependencias exactas requeridas en el PC antiguo

| # | Dependencia | Requisito exacto | Por qué se necesita | Cómo verificar |
|---|---|---|---|---|
| 1 | **Sistema Operativo** | **Windows 10 (1803+) o Windows 11** (64 o 32 bits) | WinForms, `winsqlite3.dll`, DPAPI (`CryptProtectData`), zona horaria `Pacific SA Standard Time` | `systeminfo \| findstr /B /C:"OS"` |
| 2 | **.NET Framework** | **4.8.1** (`Release >= 533320`) | Exigido por `Alfa092\App.config` (`sku=".NETFramework,Version=v4.8.1"`) y los `.exe` en `Alfa092\Entrega\0.9.2-laboratorio\` | Ver script de diagnóstico en Sección 3 |
| 3 | **SQLite nativo de Windows** | **`winsqlite3.dll` (x86 / 32 bits)** en `C:\Windows\SysWOW64\` (en Win 64-bit) o `C:\Windows\System32\` (en Win 32-bit) | Los `.exe` compilan en `/platform:x86` y cargan `winsqlite3.dll` desde `System32` (`DllImportSearchPath.System32`). Viene incluido desde Windows 10 v1803+ | `Test-Path "$env:WINDIR\SysWOW64\winsqlite3.dll"` |
| 4 | **Python 3 (Windows)** | **Python 3.9+** (ideales 3.11–3.14) en `PATH`, con **`python.exe` y `pythonw.exe`** reales (no el alias vacío de Microsoft Store) | Ejecuta `Alfa092\Integracion\sync_cloud.py` (sincronización HTTPS + DPAPI + vigilante oculto). **Usa solo librería estándar: cero `pip install`.** | `python --version` y `(Get-Command pythonw.exe).Source` |
| 5 | **Git para Windows** *(opcional)* | Git >= 2.x con `core.longpaths=true` | Solo para clonar/actualizar el repositorio desde GitHub. Si el PC es muy antiguo o no tiene Git, se puede copiar `C:\DM` por pendrive | `git --version` |
| 6 | **Reloj y Zona Horaria** | Hora correcta + zona **`(UTC-04:00) Santiago`** (`Pacific SA Standard Time`) | Certificados HTTPS hacia Cloudflare y corte mensual exacto del IVA en hora Chile | `tzutil /g` y `(Get-Date)` |
| 7 | **Impresora Térmica** *(si ese carro imprime)* | **Xprinter XP-80U** (80 mm ESC/POS) + driver **XP80 V7.77** + rollo térmico 80 mm | Impresión automática de tickets al confirmar venta (`Alfa092\src\Printing\`) | Ver Sección 5 |

> **NO instalar en los PCs de Don Marco:** Node.js, npm, Wrangler, Docker, PostgreSQL, VS Code ni SDKs pesados. En computadores antiguos esto solo consume disco y RAM innecesariamente.

---

## 3. Script de Diagnóstico Rápido (ejecutar primero en PowerShell)

Si instalas Antigravity en el PC antiguo o entras a revisarlo, ejecuta este bloque en PowerShell para saber al instante qué falta:

```powershell
Write-Output "=== DIAGNOSTICO PC DONDE MONIN ==="
Write-Output ("OS: " + (Get-CimInstance Win32_OperatingSystem).Caption + " " + (Get-CimInstance Win32_OperatingSystem).Version + " (" + $env:PROCESSOR_ARCHITECTURE + ")")
$rel = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue).Release
Write-Output (".NET 4.8.1 (>=533320): " + ($(if($rel -ge 533320){"OK ($rel)"}else{"FALTA ($rel)"})))
$sqliteDll = if([Environment]::Is64BitOperatingSystem){"$env:WINDIR\SysWOW64\winsqlite3.dll"}else{"$env:WINDIR\System32\winsqlite3.dll"}
Write-Output ("winsqlite3.dll (x86): " + ($(if(Test-Path $sqliteDll){"OK ($sqliteDll)"}else{"FALTA ($sqliteDll)"})))
$py = Get-Command python.exe -ErrorAction SilentlyContinue
$pyw = Get-Command pythonw.exe -ErrorAction SilentlyContinue
Write-Output ("python.exe: " + ($(if($py -and $py.Source -notlike '*WindowsApps*'){"OK ($($py.Source))"}else{"FALTA o alias Microsoft Store"})))
Write-Output ("pythonw.exe: " + ($(if($pyw -and $pyw.Source -notlike '*WindowsApps*'){"OK ($($pyw.Source))"}else{"FALTA"})))
if($py -and $py.Source -notlike '*WindowsApps*'){ & $py.Source --version }
Write-Output ("Zona horaria: " + (tzutil /g) + " | Hora: " + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
try {
  $h = Invoke-RestMethod -Uri 'https://donde-monin-panel.dondemonin10.workers.dev/api/health' -TimeoutSec 8
  Write-Output ("Cloudflare HTTPS: OK (" + ($h | ConvertTo-Json -Compress) + ")")
} catch {
  Write-Output ("Cloudflare HTTPS: SIN CONEXION O BLOQUEO (" + $_.Exception.Message + ")")
}
```

---

## 4. Qué instalar si el diagnóstico marca "FALTA"

### A. Si falta `.NET Framework 4.8.1` (`Release < 533320`)
Ocurre frecuentemente en Windows 10 antiguos (versiones 1809, 1909, 20H2, 21H2) que solo traen .NET 4.7 o 4.8.0.
- Descargar e instalar **Microsoft .NET Framework 4.8.1 Runtime** (instalador offline oficial de Microsoft, `ndp481-x86-x64-allos-enu.exe`) y reiniciar Windows si lo solicita.
- *(Nota: si el equipo tuviera Windows 7 o Windows 10 anterior a 1803 donde tampoco exista `winsqlite3.dll`, actualizar Windows a Windows 10 22H2 antes de continuar).*

### B. Si falta `python.exe` / `pythonw.exe` (o apunta a `WindowsApps`)
1. Descargar **Python 3.11 o 3.12 (Windows installer 64-bit o 32-bit según el PC)** desde `https://www.python.org/downloads/windows/`.
2. **MUY IMPORTANTE al instalar:** Marcar la casilla inferior **`Add python.exe to PATH`** antes de pulsar *Install Now*.
3. Si Windows sigue abriendo la Microsoft Store al escribir `python`, ir a *Configuración de Windows → Aplicaciones → Alias de ejecución de aplicaciones* y desactivar los alias de `python.exe` y `pythonw.exe`.
4. Verificar cerrando y reabriendo PowerShell:
   ```powershell
   python --version
   where.exe pythonw
   ```

### C. Si falta Git (solo si vas a clonar desde GitHub)
- Instalar **Git for Windows** (`winget install --id Git.Git -e` o descargarlo desde `https://git-scm.com/download/win`), o simplemente copiar la carpeta del proyecto por pendrive a `C:\DM`.

---

## 5. Instalación del Sistema en Cada PC (Paso a Paso)

### Paso 1: Obtener el proyecto en `C:\DM`
En PowerShell:
```powershell
git clone -c core.longpaths=true https://github.com/Je4nnnn/PINGESO_Donde_Monin.git C:\DM
```
*(Si el computador se copió por pendrive, dejarlo exactamente en `C:\DM` asegurando que exista `C:\DM\Alfa092\Entrega\0.9.2-laboratorio\DondeMonin.Alfa092.exe`).*

### Paso 2: Ejecutar el instalador automático (1 sola vez por computador)
Ten a mano la **clave ADMIN del panel web** (20–128 caracteres creada en el `bootstrap` de `dondemonin10`).

- **En el Computador 1 (CARRO PRINCIPAL):**
  ```powershell
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\DM\Alfa092\Scripts\InstalarPC_DonMarco.ps1 -Local CarroPrincipal -NombreVisible "CARRO PRINCIPAL"
  ```

- **En el Computador 2 (CARRO SECUNDARIO):**
  ```powershell
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\DM\Alfa092\Scripts\InstalarPC_DonMarco.ps1 -Local CarroSecundario -NombreVisible "CARRO SECUNDARIO"
  ```

*(Si hubiera un tercer punto de venta en el futuro, usar `-Local Carro3 -NombreVisible "CARRO 3"`).*

*(Opcional recomendado contra borrado accidental por operarios: ejecutar `attrib +h C:\DM` para ocultar la carpeta del sistema en el Explorador; los accesos directos del Escritorio y la sincronización siguen funcionando igual).*

**Qué hace este script automáticamente:**
1. Inicializa el SQLite local en `C:\DM\Alfa092\Laboratorios\Operacion\<Local>\alfa01.sqlite` con sincronización habilitada.
2. Enrola el computador contra `https://donde-monin-panel.dondemonin10.workers.dev` y guarda la credencial cifrada por usuario de Windows en `cloud_sync.dpapi.json`.
3. Registra la tarea programada de usuario `DondeMonin_Sync_<Local>` para que al encender Windows sincronice en segundo plano cada 15 segundos sin ventanas negras.
4. Crea en el Escritorio de Windows dos accesos directos limpios:
   - **`DONDE MONIN - Abrir Caja`** (abre el POS sin mostrar consola).
   - **`DONDE MONIN - Panel Web`** (abre el resumen de ventas e IVA en el navegador).

---

## 6. Configuración de Impresora Térmica Xprinter XP-80U (si aplica en ese PC)

1. Colocar rollo de **papel térmico 80 mm** (si está vacío o mal cerrado, el LED `ERROR` rojo parpadea y pita).
2. Conectar cable de poder `24V` y cable **USB** directo al notebook (el puerto `CASH` RJ11/RJ12 queda desconectado si no hay gaveta eléctrica).
3. Instalar el driver **`XP80 Driver V7.77`** (acceso directo/archivo en la raíz del proyecto o instalador del proveedor) seleccionando impresora `XP-80` en puerto `USB001` (o el USB detectado).
4. Abrir el POS (**`DONDE MONIN - Abrir Caja`**) → pestaña **Configuración** → subpestaña **Impresora térmica (XP-80U)** → seleccionar la impresora instalada (`XP-80` / `XP-80 (copy 2)`), activar impresión automática y presionar **Imprimir ticket de prueba**.

---

## 7. Pruebas de Verificación Obligatorias Antes de Entregar a Don Marco

1. **Prueba offline → online:**
   - Desconectar el Wi-Fi del PC.
   - Abrir **`DONDE MONIN - Abrir Caja`** desde el Escritorio (verificar que abre rápido, sin pantallas negras y sin errores).
   - Abrir turno (`F4`), hacer 1 venta ficticia (ej. `$1.000` en efectivo) y cerrar la ventana del POS.
   - Conectar Wi-Fi (o compartir internet desde el celular) y esperar **15–30 segundos**.
   - Abrir **`DONDE MONIN - Panel Web`**, iniciar sesión con la clave ADMIN y comprobar que apareció la venta de ese carro (`IVA $160` en el control mensual Pro Pyme General).
2. **Prueba de reinicio:**
   - Con el POS cerrado, hacer otra venta offline antes o verificar en `Logs\cloud_sync.log` tras reiniciar Windows que la tarea programada `DondeMonin_Sync_<Local>` arranca sola al iniciar sesión.
3. **Configuración de roles en el POS (si Don Marco usa cajeros):**
   - En POS → **Configuración** → crear administrador (`donmarco`) y operadores (`OPERATOR`) para que los cajeros no puedan entrar a `IVA (F9)`, compras ni anulación de ventas.
4. **Limpieza post-prueba:**
   - Si las ventas de prueba no deben quedar en producción antes de inaugurar, usar un `-Local` definitivo nuevo tras limpiar o iniciar el perfil definitivo antes del primer día real.

---

## 8. Problemas comunes en PCs antiguos y solución rápida

- **`El ejecutable no abre o pide .NET Framework 4.8.1`:** Falta actualizar .NET 4.8.1 Runtime (Sección 4.A).
- **`Almacenamiento / winsqlite3.dll`:** Windows 10 es anterior a la versión 1803; actualizar Windows o comprobar que exista `winsqlite3.dll` (x86) en `SysWOW64`/`System32`.
- **`Al hacer doble clic en el escritorio no pasa nada`:** Revisar que `pythonw.exe` esté en el `PATH` del usuario actual (no el alias de Windows Store) y probar ejecutar manualmente en PowerShell `.\Alfa092\Scripts\IniciarDiaPOS.ps1` para leer el mensaje exacto.
- **`Error SSL / TLS o ventas en fecha equivocada`:** Ajustar la fecha, hora y zona horaria (`Santiago`) del sistema operativo (en PCs muy antiguos con pila CMOS gastada, la fecha puede volver atrás al quedar sin batería).
- **`Sin permisos para crear Tarea Programada`:** `InstalarPC_DonMarco.ps1` avisa con advertencia y el POS igual sincroniza automáticamente mientras **`DONDE MONIN - Abrir Caja`** esté abierto y al cerrarse; revisar si una política local del equipo restringe `Task Scheduler`.
- **`Importar/Clonar desde otro usuario de Windows`:** Recordar que `cloud_sync.dpapi.json` está cifrado con **DPAPI por usuario de Windows**. Si creas un usuario nuevo de Windows para Don Marco en ese PC, instala/enrola directamente **desde la sesión de Windows que usará Don Marco**.
