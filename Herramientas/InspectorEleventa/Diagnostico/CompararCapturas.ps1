param([Parameter(Mandatory=$true)][string]$Before,[Parameter(Mandatory=$true)][string]$After)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$evidence=(Join-Path $root 'Evidencias')+'\'
foreach($path in @($Before,$After)){if(![IO.Path]::GetFullPath($path).StartsWith($evidence,[StringComparison]::OrdinalIgnoreCase)){throw 'Solo capturas dentro de Evidencias'}}
$a=Get-Content -LiteralPath $Before -Raw -Encoding UTF8 | ConvertFrom-Json
$b=Get-Content -LiteralPath $After -Raw -Encoding UTF8 | ConvertFrom-Json
if($a.mode -ne 'native' -or $b.mode -ne 'native'){throw 'Se requieren dos native.json'}
if($a.target.pid -ne $b.target.pid -or $a.selectedWindow.handle -ne $b.selectedWindow.handle){throw 'Comparar solo mismo PID y HWND; reinicio requiere correlacion manual'}
$first=@{};foreach($row in $a.children){$first[[string]$row.handle]=$row}
$second=@{};foreach($row in $b.children){$second[[string]$row.handle]=$row}
$changes=@(foreach($key in $first.Keys){if(!$second.ContainsKey($key)){[pscustomobject]@{handle=$key;change='removed';class=$first[$key].class}}else{$x=$first[$key];$y=$second[$key];$fields=@(foreach($field in 'parent','class','visible','enabled','bounds'){if(($x.$field | ConvertTo-Json -Compress) -ne ($y.$field | ConvertTo-Json -Compress)){$field}});if($fields.Count){[pscustomobject]@{handle=$key;change='changed';class=$y.class;fields=$fields}}}};foreach($key in $second.Keys){if(!$first.ContainsKey($key)){[pscustomobject]@{handle=$key;change='added';class=$second[$key].class}}})
$dest=Join-Path $evidence ('Automatizacion_cambio_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[Guid]::NewGuid().ToString('N').Substring(0,6)+'.json')
if(Test-Path -LiteralPath $dest){throw 'Salida existente; no sobrescribir'}
[pscustomobject]@{timestamp=(Get-Date -Format o);before=$Before;after=$After;selectedStateBefore=$a.selectedWindow;selectedStateAfter=$b.selectedWindow;changes=$changes;scope='Geometria y estructura; no detecta texto/pixeles. Handles reutilizables; comparar sesiones continuas.'} | ConvertTo-Json -Depth 7 | Set-Content -Encoding UTF8 -LiteralPath $dest
Write-Output "EVIDENCIA=$dest"
Write-Output "CAMBIOS=$($changes.Count)"
