param([Parameter(Mandatory=$true)][int]$TargetProcessId,[ValidateRange(1,6)][int]$Depth=4,[ValidateRange(1,300)][int]$MaxNodes=150,[switch]$Prototipo,[switch]$Worker)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$out=Join-Path $root 'Evidencias\uia.json'
$p=Get-Process -Id $TargetProcessId -ErrorAction Stop
$allowed='C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe'
if($Prototipo){$allowed=Join-Path $root 'Prototipo\bin\DondeMonin.exe'}
if(!$p.Path){throw 'No se puede verificar la ruta del proceso en esta sesion; se rechaza la inspeccion'}
if(![string]::Equals($p.Path,$allowed,[StringComparison]::OrdinalIgnoreCase)){throw 'El proceso no corresponde al ejecutable permitido'}
if($p.MainWindowHandle -eq 0){throw 'No hay ventana principal accesible en esta sesion'}
if(!$Worker){
 $args=@('-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+$PSCommandPath+'"'),'-Worker','-TargetProcessId',$TargetProcessId,'-Depth',$Depth,'-MaxNodes',$MaxNodes)
 if($Prototipo){$args+='-Prototipo'}
 $workerProcess=Start-Process powershell.exe -ArgumentList $args -WindowStyle Hidden -PassThru
 $null=$workerProcess.Handle
 if(!$workerProcess.WaitForExit(15000)){$workerProcess.Kill();throw 'TIMEOUT 15s: se termino solo el inspector; el objetivo no fue alterado'}
 if($workerProcess.ExitCode -ne 0){throw 'Inspeccion fallida; no usar resultados anteriores'}
 return
}
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$window=[System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
if($window.Current.ProcessId -ne $TargetProcessId){throw 'Ventana fuera del proceso elegido'}
$walker=[System.Windows.Automation.TreeWalker]::ControlViewWalker
$queue=New-Object System.Collections.Queue
$queue.Enqueue(@($window,0,-1))
$rows=New-Object System.Collections.ArrayList
$watch=[Diagnostics.Stopwatch]::StartNew()
$safe=@('Ventas','Productos','Inventario','Reportes','Caja','Configuracion','Salir','Agregar','Quitar linea','Vaciar','Simular venta','Resumen del dia')
$errors=0
while($queue.Count -gt 0 -and $rows.Count -lt $MaxNodes -and $watch.Elapsed.TotalSeconds -lt 8){
 $item=$queue.Dequeue();$el=$item[0];$level=[int]$item[1];$parent=[int]$item[2]
 try{
  $cur=$el.Current
  if($cur.ProcessId -ne $TargetProcessId){continue}
  $type=$cur.ControlType.ProgrammaticName
  $name='[omitido]'
  # Nunca consultar Name de entradas, tablas, listas, texto ni ventanas.
  if($type -in @('ControlType.Button','ControlType.MenuItem','ControlType.TabItem')){if($safe -ccontains $cur.Name){$name=$cur.Name}}
  $id=$rows.Count
  [void]$rows.Add([pscustomobject]@{id=$id;parent=$parent;depth=$level;type=$type;name=$name;enabled=$cur.IsEnabled;offscreen=$cur.IsOffscreen})
  if($level -lt $Depth){$child=$walker.GetFirstChild($el);while($null -ne $child -and $queue.Count -lt $MaxNodes -and $watch.Elapsed.TotalSeconds -lt 8){$queue.Enqueue(@($child,($level+1),$id));$child=$walker.GetNextSibling($child)}}
 }catch{$errors++}
}
[pscustomobject]@{timestamp=(Get-Date -Format o);target=$(if($Prototipo){'prototipo'}else{'eleventa'});maxDepth=$Depth;maxNodes=$MaxNodes;elapsedMs=$watch.ElapsedMilliseconds;errors=$errors;partial=($queue.Count -gt 0 -or $errors -gt 0);nodes=@($rows.ToArray())} | ConvertTo-Json -Depth 8 | Set-Content -Encoding UTF8 -LiteralPath $out
