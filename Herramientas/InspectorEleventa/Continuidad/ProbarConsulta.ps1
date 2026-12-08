$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$folder=Join-Path $root ('Evidencias\Continuidad_20261111\prueba-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
$exe=Join-Path $PSScriptRoot 'ConsultaWindows.exe'
if(!(Test-Path $exe)){throw 'Compilar primero con EjecutarConsulta.ps1'}
$checks=New-Object System.Collections.Generic.List[string]
function Reject([string]$name,[string]$arguments){
 $p=Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $folder ($name+'.out.txt')) -RedirectStandardError (Join-Path $folder ($name+'.err.txt'))
 $null=$p.Handle
 if(!$p.WaitForExit(20000)){$p.Kill();throw "TIMEOUT $name"}
 if($p.ExitCode -ne 1){throw "FAIL $name, exit=$($p.ExitCode)"}
 $checks.Add("PASS rechazo $name")
}
$sentinel=Join-Path $folder 'no-sobrescribir.json'
'{"test":"sentinel"}' | Set-Content -Encoding UTF8 $sentinel
$hash=(Get-FileHash $sentinel).Hash
Reject 'sobrescritura' ('--out "'+$sentinel+'"')
if((Get-FileHash $sentinel).Hash -ne $hash){throw 'FAIL modifico evidencia existente'}
$checks.Add('PASS conserva hash de evidencia existente')
$forbidden=Join-Path $root ('destino-no-permitido-'+[Guid]::NewGuid().ToString('N')+'.json')
Reject 'destino' ('--out "'+$forbidden+'"')
if(Test-Path $forbidden){throw 'FAIL creo destino fuera de Evidencias'}
$checks.Add('PASS no crea archivo fuera de Evidencias')
Reject 'ventana-ajena' ('--pid '+$PID+' --window 1 --out "'+(Join-Path $folder 'ventana-ajena.json')+'"')
$checks | Set-Content -Encoding UTF8 (Join-Path $folder 'resultados.txt')
$checks
