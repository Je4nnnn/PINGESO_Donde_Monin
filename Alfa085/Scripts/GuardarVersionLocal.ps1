$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$repo=Join-Path $root 'Alfa085\Versionado'
New-Item -ItemType Directory -Force -Path $repo | Out-Null
$empty=Join-Path $repo '_hooks_vacios'
New-Item -ItemType Directory -Force -Path $empty | Out-Null
if(!(Test-Path -LiteralPath (Join-Path $repo '.git'))){
    & git -c init.defaultBranch=main init ('--template='+$empty) $repo
    if($LASTEXITCODE -ne 0){throw 'Git local no disponible; no instalar ni elevar'}
}
$remote=@(& git -C $repo remote)
if($remote.Count -ne 0){throw 'Se requiere repositorio sin remotos; revisar manualmente'}
# Lista cerrada de fuentes; nunca recorrer Perfiles, Laboratorios, Evidencias ni Entrega.
$files=@()
foreach($part in @('src','tests','tools','Scripts','Integracion','Diagnostico')){
    $files+=Get-ChildItem (Join-Path $root ('Alfa085\'+$part)) -Recurse -File | Where-Object {$_.Extension -in @('.cs','.ps1','.py','.html','.js')}
}
$files+=Get-Item (Join-Path $root 'Alfa085\README.md'),(Join-Path $root 'Alfa085\App.config'),(Join-Path $root 'Alfa085\IniciarLaboratorio.cmd')
$files+=Get-ChildItem (Join-Path $root 'Documentacion') -File | Where-Object {$_.Name -like 'ALFA085_*.md' -or $_.Name -eq 'CONTINUIDAD_ALFA085.md'}
$manifest=@()
foreach($file in $files){
    if(($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Fuente redirigida no admitida'}
    $relative=$file.FullName.Substring($root.Length+1)
    $dest=Join-Path $repo $relative
    New-Item -ItemType Directory -Force -Path (Split-Path $dest -Parent) | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $dest
    $manifest+=((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash+'  '+$relative)
}
$manifest | Set-Content -Encoding UTF8 (Join-Path $repo 'snapshot.sha256')
@'
*
!.gitignore
!.gitattributes
!snapshot.sha256
!Alfa085/
!Alfa085/**/
!Alfa085/**/*.cs
!Alfa085/**/*.ps1
!Alfa085/**/*.py
!Alfa085/**/*.html
!Alfa085/**/*.js
!Alfa085/README.md
!Alfa085/App.config
!Alfa085/IniciarLaboratorio.cmd
!Documentacion/
!Documentacion/ALFA085_*.md
!Documentacion/CONTINUIDAD_ALFA085.md
'@ | Set-Content -Encoding UTF8 (Join-Path $repo '.gitignore')
"* -text" | Set-Content -Encoding ASCII (Join-Path $repo '.gitattributes')
& git -C $repo -c core.hooksPath=$empty add --renormalize -- .
if($LASTEXITCODE -ne 0){throw 'Fallo preservacion de bytes Git'}
& git -C $repo -c core.hooksPath=$empty add -- .
if($LASTEXITCODE -ne 0){throw 'Fallo stage local'}
$staged=@(& git -C $repo diff --cached --name-only)
if(@($staged | Where-Object {$_ -notmatch '\.(cs|ps1|py|html|js|md|config|cmd|sha256)$' -and $_ -notin @('.gitignore','.gitattributes')}).Count -ne 0){throw 'Archivo no permitido en stage'}
& git -C $repo -c core.hooksPath=$empty -c user.name='DondeMonin Local' -c user.email='local@invalid' -c commit.gpgsign=false commit -m 'ALFA 0.8.5 laboratorio: compras persistentes, importacion controlada e integracion IVA sin datos reales'
if($LASTEXITCODE -ne 0){throw 'Commit no creado; revisar si no habia cambios'}
& git -C $repo log -1 --format='%H'
& git -C $repo status --short
