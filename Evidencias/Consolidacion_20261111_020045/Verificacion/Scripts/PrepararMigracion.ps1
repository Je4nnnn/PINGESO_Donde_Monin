$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent))
$auditFolder=Join-Path $root 'Evidencias\Continuidad_20261111'
$migration=Join-Path $root 'Migracion'
$stage=Join-Path $migration 'Paquete_20261111'
$zip=Join-Path $migration 'DondeMonin_Desarrollo_20261111.zip'
$auditFile=Join-Path $auditFolder 'auditoria_final.json'
if((Test-Path $stage) -or (Test-Path $zip) -or (Test-Path $auditFile)){throw 'Ya existe paquete/auditoria de esta revision. Crear una revision nueva, no sobrescribir.'}
$files=@(Get-ChildItem -LiteralPath $root -Recurse -Force -File | Where-Object {$_.FullName -notlike ($migration+'\*')})
if(Get-ChildItem -LiteralPath $root -Recurse -Force | Where-Object {$_.Attributes -band [IO.FileAttributes]::ReparsePoint}){throw 'Hay reparse points: revisar alcance antes de empaquetar'}
$secretPattern='(?im)(?:api[_-]?key|client[_-]?secret|password|passwd|access[_-]?token)\s*["'']?\s*[:=]\s*["''][A-Za-z0-9_+/=-]{16,}["'']'
$rows=@(foreach($file in $files){
 $relative=$file.FullName.Substring($root.Length+1)
 $selected=$false;$kind='Evidencia tecnica local; no seleccionada'
 if($relative -notlike '*\*' -and $file.Extension -eq '.md'){$selected=$true;$kind='Documento; copia con marcadores'}
 elseif($relative -like '.vscode\*.json'){$selected=$true;$kind='Configuracion portable'}
 elseif($relative -match '^(Scripts|Herramientas|Prototipo)\\' -and $file.Extension -in '.ps1','.cs','.md'){$selected=$true;$kind='Fuente original portable'}
 elseif($file.Extension -eq '.exe'){$kind='Binario propio regenerable; excluido'}
 elseif($relative -in 'Evidencias\pruebas.txt','Evidencias\gui.txt','Evidencias\gui-exit.txt','Evidencias\Continuidad_20261111\pruebas_dominio.txt'){$selected=$true;$kind='Prueba ficticia seleccionada'}
 $matches=0
 if($file.Extension -in '.md','.cs','.ps1','.json','.txt'){$text=[IO.File]::ReadAllText($file.FullName);$matches=[regex]::Matches($text,$secretPattern).Count}
 [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash;category=$kind;selected=$selected;secretPatternCandidates=$matches}
})
if($rows | Where-Object {$_.selected -and $_.secretPatternCandidates -gt 0}){throw 'Hay candidatos de secreto en archivos seleccionados. Revisar localmente sin imprimir valores.'}
$prior=Get-Content -LiteralPath (Join-Path $auditFolder 'base_previa.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$differences=@(foreach($entry in $prior){$path=Join-Path $root $entry.path;if(!(Test-Path -LiteralPath $path)){$entry.path+' (falta)'}elseif((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.sha256){$entry.path+' (cambio)'}})
if($differences.Count -ne 0){throw ('Archivos previos cambiados: '+($differences -join ', '))}
$utf8=New-Object Text.UTF8Encoding($false)
New-Item -ItemType Directory -Path $stage -Force | Out-Null
foreach($entry in $rows | Where-Object selected){
 $from=Join-Path $root $entry.path;$to=Join-Path $stage $entry.path
 New-Item -ItemType Directory -Path (Split-Path $to -Parent) -Force | Out-Null
 if([IO.Path]::GetExtension($from) -eq '.md'){
  $text=[IO.File]::ReadAllText($from)
  $text=$text.Replace($root,'<RAIZ_PROYECTO>').Replace($root.Replace('\','/'),'<RAIZ_PROYECTO>')
  $text=[regex]::Replace($text,'(?i)C:[\\/]+Users[\\/]+[^\\/\s"`<>]+','<PERFIL_LOCAL>')
  $text=[regex]::Replace($text,'\bDon\s+[A-Z][a-z]+\b','el cliente')
  [IO.File]::WriteAllText($to,$text,$utf8)
 }else{Copy-Item -LiteralPath $from -Destination $to}
}
@'
# Nota del paquete de desarrollo

Copia seleccionada para continuar el desarrollo original. No contiene Eleventa, bases comerciales, licencias, ejecutables o diagnosticos crudos del computador. La evidencia elegida solo contiene pruebas ficticias.

Los Markdown son copias derivadas: rutas del perfil/raiz anteriores se sustituyeron por marcadores y referencias nominativas al cliente se hicieron genericas. Los originales se preservan en el equipo de origen. Ninguna modificacion de estas copias es una nueva comprobacion de las observaciones historicas. Fuentes y scripts se copiaron sin transformacion; sus hashes deben corresponder al manifiesto.

Leer AGENTS.md, CONTEXTO_COMPLETO_PROYECTO.md y GUIA_MIGRACION_PC.md. Recompilar en Windows con Framework compatible. Compatibilidad del destino y captura UIA interactiva de Eleventa siguen pendientes. Los PID/handles de documentos historicos son ejemplos efimeros y no configuracion.

MANIFIESTO_PAQUETE.json registra hashes de todos los demas archivos seleccionados; se excluye a si mismo. El hash del ZIP se entrega fuera del archivo. No hubo subida ni transferencia externa automatica.
'@ | ForEach-Object {[IO.File]::WriteAllText((Join-Path $stage 'NOTA_PAQUETE.md'),$_,$utf8)}
$packageManifest=@(Get-ChildItem -LiteralPath $stage -Recurse -File | Sort-Object FullName | ForEach-Object {[pscustomobject]@{path=$_.FullName.Substring($stage.Length+1);bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}})
$packageManifest | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 (Join-Path $stage 'MANIFIESTO_PAQUETE.json')
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$zipHash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
[IO.File]::WriteAllText(($zip+'.sha256'),($zipHash+'  '+[IO.Path]::GetFileName($zip)+[Environment]::NewLine),$utf8)
[pscustomobject]@{timestampUtc=[DateTime]::UtcNow.ToString('o');originalFilesChecked=$prior.Count;originalFilesChanged=$differences.Count;auditedFiles=$rows.Count;auditedBytes=($rows | Measure-Object bytes -Sum).Sum;selectedFiles=@($rows | Where-Object selected).Count;packageManifestEntries=$packageManifest.Count;zipBytes=(Get-Item $zip).Length;zipSha256=$zipHash;files=$rows} | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 $auditFile
Write-Output "Conservacion: $($prior.Count) archivos anteriores, 0 cambios"
Write-Output "Archivos seleccionados: $(@($rows | Where-Object selected).Count)"
Write-Output "ZIP SHA256: $zipHash"
