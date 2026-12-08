$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$repo=Join-Path $root 'Alfa084\Versionado'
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
    $files+=Get-ChildItem (Join-Path $root ('Alfa084\'+$part)) -Recurse -File | Where-Object {$_.Extension -in @('.cs','.ps1','.py','.html','.js')}
}
$files+=Get-Item (Join-Path $root 'Alfa084\README.md'),(Join-Path $root 'Alfa084\App.config'),(Join-Path $root 'Alfa084\IniciarLaboratorio.cmd')
$files+=Get-ChildItem (Join-Path $root 'Documentacion') -File | Where-Object {$_.Name -like 'ALFA084_*.md' -or $_.Name -eq 'CONTINUIDAD_ALFA084.md'}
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
!Alfa084/
!Alfa084/**/
!Alfa084/**/*.cs
!Alfa084/**/*.ps1
!Alfa084/**/*.py
!Alfa084/**/*.html
!Alfa084/**/*.js
!Alfa084/README.md
!Alfa084/App.config
!Alfa084/IniciarLaboratorio.cmd
!Documentacion/
!Documentacion/ALFA084_*.md
!Documentacion/CONTINUIDAD_ALFA084.md
'@ | Set-Content -Encoding UTF8 (Join-Path $repo '.gitignore')
"* -text" | Set-Content -Encoding ASCII (Join-Path $repo '.gitattributes')
& git -C $repo -c core.hooksPath=$empty add --renormalize -- .
if($LASTEXITCODE -ne 0){throw 'Fallo preservacion de bytes Git'}
& git -C $repo -c core.hooksPath=$empty add -- .
if($LASTEXITCODE -ne 0){throw 'Fallo stage local'}
$staged=@(& git -C $repo diff --cached --name-only)
if(@($staged | Where-Object {$_ -notmatch '\.(cs|ps1|py|html|js|md|config|cmd|sha256)$' -and $_ -notin @('.gitignore','.gitattributes')}).Count -ne 0){throw 'Archivo no permitido en stage'}
& git -C $repo -c core.hooksPath=$empty -c user.name='DondeMonin Local' -c user.email='local@invalid' -c commit.gpgsign=false commit -m 'ALFA 0.8.4 laboratorio: cardinalidad variable de locales sin datos ni secretos operativos'
if($LASTEXITCODE -ne 0){throw 'Commit no creado; revisar si no habia cambios'}
& git -C $repo log -1 --format='%H'
& git -C $repo status --short
