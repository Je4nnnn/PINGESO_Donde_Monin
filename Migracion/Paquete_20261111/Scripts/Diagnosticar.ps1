$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$report=[ordered]@{timestamp=(Get-Date -Format o);powershell=$PSVersionTable.PSVersion.ToString();os64=[Environment]::Is64BitOperatingSystem;logicalProcessors=[Environment]::ProcessorCount}
$report.os=Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' | Select-Object ProductName,DisplayVersion,CurrentBuild,UBR
$report.cpu=Get-ItemProperty 'HKLM:\HARDWARE\DESCRIPTION\System\CentralProcessor\0' | Select-Object ProcessorNameString
$report.framework=Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' | Select-Object Release,Version
$report.drives=@([IO.DriveInfo]::GetDrives() | Where-Object IsReady | Select-Object Name,DriveType,TotalSize,AvailableFreeSpace)
$report.commands=@(Get-Command code,codex,git,dotnet,csc,sqlite3,pwsh -ErrorAction SilentlyContinue | Select-Object Name,Source)
$report.compilers=@(Get-ChildItem "$env:WINDIR\Microsoft.NET\Framework*\v4.0.30319\csc.exe" | Select-Object FullName)
$report.eleventa=Get-ItemProperty 'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*' | Where-Object {$_.DisplayName -match '^eleventa'} | Select-Object DisplayName,DisplayVersion,InstallLocation
$report.eleventaBinary=Get-Item 'C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe' | Select-Object Name,Length,@{n='FileVersion';e={$_.VersionInfo.FileVersion}},@{n='ProductName';e={$_.VersionInfo.ProductName}}
$report.eleventaProcesses=@(Get-Process Abarrotes,fbserver,fbguard -ErrorAction SilentlyContinue | Select-Object Id,ProcessName,WorkingSet64,CPU,MainWindowHandle)
$report.services=@(Get-Service | Where-Object {$_.Name -match 'firebird|eleventa|abarrot'} | Select-Object Name,Status)
$report.extensions=@(Get-ChildItem "$env:USERPROFILE\.vscode\extensions" -Directory -ErrorAction SilentlyContinue | Select-Object Name)
$report.cim='Consultas de la sesion inicial denegadas HRESULT 0x80041003; no se elevo'
$report | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 "$root\Evidencias\diagnostico.json"
