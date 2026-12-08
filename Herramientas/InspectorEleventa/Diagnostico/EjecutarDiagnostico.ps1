param([Parameter(Mandatory=$true)][int]$TargetProcessId,[long]$WindowHandle=0,[ValidateSet('windows','native','raw','control','content','msaa','anchors','all')][string]$Mode='all',[ValidateSet('SIN_CONTEXTO','F1_VENTAS','F3_PRODUCTOS','F2_CREDITOS','CLIENTES','F4_INVENTARIO','COMPRAS','CONFIGURACION','FACTURAS','CORTE','REPORTES')][string]$Screen='SIN_CONTEXTO')
$ErrorActionPreference='Stop'
if($WindowHandle -eq 0){$Mode='windows'}
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$folder=Join-Path $root ('Evidencias\Automatizacion_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[Guid]::NewGuid().ToString('N').Substring(0,6))
New-Item -ItemType Directory -Path $folder | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$gac=Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$names=@('UIAutomationClient','UIAutomationTypes','WindowsBase','Accessibility')
$refs=@(foreach($name in $names){Get-ChildItem "$gac\$name\*\$name.dll" | Select-Object -First 1 -ExpandProperty FullName})
if($refs.Count -ne 4){throw 'Bibliotecas Framework faltantes; no instalar automaticamente'}
# Binario distinto por compilacion, conserva todas las salidas anteriores.
$exe=Join-Path $PSScriptRoot ('Inspector-'+[Guid]::NewGuid().ToString('N').Substring(0,8)+'.exe')
$refArgs=@($refs | Where-Object {[IO.Path]::GetFileName($_) -ne 'Accessibility.dll'} | ForEach-Object {"/reference:$_"})
& $compiler /nologo /target:exe /platform:x86 /main:InspectorAvanzado "/out:$exe" /reference:System.Web.Extensions.dll $refArgs (Join-Path $PSScriptRoot 'InspectorAvanzado.cs') (Join-Path $PSScriptRoot '..\Continuidad\ConsultaWindows.cs') *> (Join-Path $folder 'compilacion.txt')
if($LASTEXITCODE -ne 0){throw "Fallo compilacion: $folder"}
$modes=if($Mode -eq 'all'){@('native','raw','control','content','msaa','anchors')}else{@($Mode)}
$results=@(foreach($probe in $modes){
 $out=Join-Path $folder ($probe+'.json')
 $watch=[Diagnostics.Stopwatch]::StartNew()
 $p=Start-Process -FilePath $exe -ArgumentList @($TargetProcessId,$WindowHandle,$probe,('"'+$out+'"')) -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $folder ($probe+'.out.txt')) -RedirectStandardError (Join-Path $folder ($probe+'.err.txt'))
 $null=$p.Handle
 $timeout=!$p.WaitForExit(12000)
 if($timeout){$p.Kill();$p.WaitForExit()}
 [pscustomobject]@{mode=$probe;exitCode=$p.ExitCode;timeout=$timeout;elapsedMs=$watch.ElapsedMilliseconds;jsonPresent=(Test-Path -LiteralPath $out)}
})
[pscustomobject]@{timestamp=(Get-Date -Format o);screenDeclaredByOperator=$Screen;targetPid=$TargetProcessId;selectedHandle=$WindowHandle;results=$results} | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $folder 'resumen.json')
$results | Format-Table -AutoSize
Write-Output "EVIDENCIA=$folder"
if($results | Where-Object {$_.timeout -or $_.exitCode -ne 0}){exit 1}
