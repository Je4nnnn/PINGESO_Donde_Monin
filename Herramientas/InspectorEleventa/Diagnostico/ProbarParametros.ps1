# Prueba el enlace real de parametros extraidos del AST, sin ejecutar el inspector.
$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot 'EjecutarDiagnostico.ps1'
$tokens = $null
$errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($path, [ref]$tokens, [ref]$errors)
if ($errors.Count) { throw 'Errores de sintaxis en EjecutarDiagnostico.ps1' }
$probe = [scriptblock]::Create($ast.ParamBlock.Extent.Text + "`n" + '[pscustomobject]@{Screen=$Screen;Mode=$Mode;TargetProcessId=$TargetProcessId;WindowHandle=$WindowHandle}')
$valid = @('SIN_CONTEXTO','F1_VENTAS','F3_PRODUCTOS','F2_CREDITOS','CLIENTES','F4_INVENTARIO','COMPRAS','CONFIGURACION','FACTURAS','CORTE','REPORTES')
foreach ($screen in $valid) {
    $result = & $probe -TargetProcessId 123 -WindowHandle 456 -Screen $screen
    if ($result.Screen -cne $screen -or $result.Mode -ne 'all' -or $result.TargetProcessId -ne 123 -or $result.WindowHandle -ne 456) { throw "Enlace incorrecto: $screen" }
    Write-Output "PASS valido: $screen"
}
foreach ($screen in @('NO_EXISTE','F4_INVENTARIOS','', 'F4_INVENTARIO ')) {
    $rejected = $false
    try { $null = & $probe -TargetProcessId 123 -Screen $screen }
    catch [System.Management.Automation.ParameterBindingException] { if ($_.FullyQualifiedErrorId -notlike 'ParameterArgumentValidationError*') { throw }; $rejected = $true }
    if (!$rejected) { throw "Valor invalido aceptado: [$screen]" }
    Write-Output "PASS rechazado: [$screen]"
}
$default = & $probe -TargetProcessId 123
if ($default.Screen -ne 'SIN_CONTEXTO' -or $default.WindowHandle -ne 0) { throw 'Predeterminados alterados' }
Write-Output 'PASS valores predeterminados'
foreach ($mode in @('windows','native','raw','control','content','msaa','anchors','all')) {
    $result = & $probe -TargetProcessId 123 -Mode $mode -Screen F4_INVENTARIO
    if ($result.Mode -ne $mode) { throw "Modo incompatible: $mode" }
}
$rejected = $false
try { $null = & $probe -TargetProcessId 123 -Mode NO_EXISTE }
catch [System.Management.Automation.ParameterBindingException] { if ($_.FullyQualifiedErrorId -notlike 'ParameterArgumentValidationError*') { throw }; $rejected = $true }
if (!$rejected) { throw 'Modo invalido aceptado' }
Write-Output 'PASS ocho modos existentes y rechazo de modo invalido'
Write-Output 'PASS TOTAL: parametros solamente; sin consulta a procesos ni ventanas'
