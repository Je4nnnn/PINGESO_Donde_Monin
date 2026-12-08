param([Parameter(Mandatory=$true)][string]$Carpeta)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$folder=[IO.Path]::GetFullPath($Carpeta)
if(!$folder.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Solo trazas propias dentro del proyecto'}
$stats=@(foreach($trace in Get-ChildItem $folder -Recurse -Filter managed_trace.txt){
    $lines=@(Get-Content $trace.FullName)
    $events=@($lines | Where-Object {$_ -match ' (ENABLED|ROWS_ADDED|ROWS_REMOVED|PAINT|DISPOSED|HANDLE_DESTROYED) control='})
    $disposed=@{};$after=0;$duplicateDispose=0
    foreach($line in $events){
        if($line -match ' (\w+) control=.*? instance=(\d+) '){
            $kind=$Matches[1];$id=$Matches[2]
            if($kind -eq 'DISPOSED'){
                if($disposed.ContainsKey($id)){$duplicateDispose++}
                if($line -match 'disposed=True'){$disposed[$id]=$true}
            }elseif($disposed.ContainsKey($id)){$after++}
        }
    }
    [pscustomobject]@{trace=$trace.FullName;lines=$lines.Count;uiEvents=$events.Count;crossThread=@($events | Where-Object {$_ -match 'invokeRequired=True'}).Count;nonDisposeEventsAfterDisposed=$after;repeatedDisposeNotifications=$duplicateDispose;nullReferences=@($lines | Where-Object {$_ -match 'FIRST_CHANCE.*NullReferenceException'}).Count;objectDisposed=@($lines | Where-Object {$_ -match 'FIRST_CHANCE.*ObjectDisposedException'}).Count;storageNotifications=@($lines | Where-Object {$_ -match 'FIRST_CHANCE.*StorageException'}).Count;unhandled=@($lines | Where-Object {$_ -match ' UNHANDLED '}).Count;returns=@($lines | Where-Object {$_ -match 'ENTRY_RETURN'});routineLimitReached=($lines.Count -ge 20000)}
})
$output=Join-Path $folder ('estadisticas_'+[guid]::NewGuid().ToString('N')+'.json')
$stats | ConvertTo-Json -Depth 5 | Set-Content $output -Encoding UTF8
$stats | Select-Object lines,uiEvents,crossThread,nonDisposeEventsAfterDisposed,nullReferences,objectDisposed,storageNotifications,unhandled | Format-Table
Write-Output "ESTADISTICAS=$output"
