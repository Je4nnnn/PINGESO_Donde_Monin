# Migracion del proyecto al PC de desarrollo

Se traslada **nuestro proyecto**, no Eleventa ni sus datos. El traslado de fuentes/documentacion esta preparado; la compatibilidad del PC nuevo y el mapa completo de Eleventa no estan certificados.

## Que transferir

Paquete recomendado: `Migracion/DondeMonin_Desarrollo_20261111.zip`, con manifiesto SHA-256 y nota de contenido. Se prepara desde una lista permitida: documentos Markdown, configuracion local .vscode, fuentes C#, scripts y evidencia de pruebas seleccionada sin datos de perfil. Excluye ejecutables regenerables, consultas crudas del computador, perfiles de editor, bases/licencias y la propia carpeta Migracion.

Los historicos originales permanecen intactos en este equipo. En las copias de Markdown del paquete se sustituyen referencias al perfil/ruta originales por marcadores y el nombre del cliente por una referencia generica. Son copias derivadas de traslado, no reemplazos de los informes originales; `NOTA_PAQUETE.md` registra esta distincion. El contexto necesario para continuar esta en los cinco documentos nuevos y AGENTS.md.

Para un traslado interno que requiera las evidencias tecnicas crudas, revisarlas separadamente segun AUDITORIA_DIRECTORIO_MIGRACION.md. No publicarlas ni copiarlas automaticamente. No copiar la instalacion AbarrotesPDV, bases comerciales o registros del sistema.

## Verificar y abrir

1. Copiar ZIP y su archivo .sha256 por un medio local autorizado. No se subio nada a ningun servicio.
2. En el destino, comparar `Get-FileHash -Algorithm SHA256` del ZIP con el valor entregado. El hash detecta diferencias, no autentica por si solo el origen; usar el medio de confianza del equipo.
3. Extraer a una carpeta de trabajo propia, por ejemplo una ruta sin espacios innecesarios. En PowerShell, ubicarse en esa carpeta. Verificar archivos frente a MANIFIESTO_PAQUETE.json cuando se requiera integridad individual.
4. Abrir VS Code > Archivo > Abrir carpeta. Leer AGENTS.md y CONTEXTO_COMPLETO_PROYECTO.md antes de pedir a otra sesion que continue.
5. Usar rutas relativas desde la raiz; los marcadores `<RAIZ_PROYECTO>` y `<PERFIL_LOCAL>` de documentos historicos son referencias, no comandos listos para pegar.

Si `code` esta en PATH, `code .` abre la carpeta. Si no, usar Archivo > Abrir carpeta; no instalar VS Code ni modificar PATH automaticamente. Para mantener los datos nuevos del editor dentro de la carpeta, se puede ejecutar el code.cmd ya instalado con `--user-data-dir` y `--extensions-dir` apuntando a `.vscode-local` dentro del proyecto, como se explica en la guia 11. Esa apertura sigue pendiente de comprobar en el destino.

## Comprobar herramientas sin instalar

```powershell
$PSVersionTable.PSVersion
Get-Command code,git,dotnet,csc -ErrorAction SilentlyContinue
Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' |
    Select-Object Version,Release
Test-Path "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
```

Se requiere Windows para la interfaz WinForms y sus pruebas UIA. Un Mac puede conservar/editar fuentes y consultar en el futuro el panel web; no se promete ejecutar este WinForms nativamente en macOS. Framework compatible para ejecutar; compilador csc y referencias Framework para reconstruir. No basta instalar VS Code. Si falta una herramienta, documentar y solicitar autorizacion antes de agregarla; no hace falta Visual Studio completo para esta base.

## Reconstruir y probar en destino

El paquete omite binarios. Primero generar la carpeta de salida mediante Compilar o Probar:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\ProbarGUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Ejecutar.ps1
```

Resultados esperados de dominio: 19 PASS y exit code 0. GUI: tres operaciones de botones y UIA basica, exit 0. Si fallan, guardar salida nueva con fecha y contexto; no copiar el PASS del Lenovo como resultado del PC destino. La aparicion y legibilidad de la ventana requieren revision manual. Todos los datos de demo son ficticios y se pierden al cerrar.

El ejecutable no es autocontenido. La compilacion previa utilizo el runtime Framework disponible, sin targeting pack 4.8 separado: validar en destino antes de asegurar soporte exacto. No cambiar dependencias/plataforma solo para silenciar un error.

## Dependencias del computador original

- Ruta Eleventa permitida en ambos inspectores: especifica de esa instalacion. Solo se usa donde exista y este autorizada; no ampliar la lista a procesos arbitrarios.
- PID, SessionId, handles, escritorio e integridad cambian en cada ejecucion. Reconsultarlos, nunca pegarlos como valores permanentes.
- Registro, capacidad de disco, versiones y muestras de recursos son evidencia del Lenovo; no configuracion del PC nuevo.
- Inspector interactivo requiere el equipo/escritorio con Eleventa. No necesita que ese programa se instale en el PC de desarrollo.
- No hay dependencia de una base comercial, una clave de licencia, una cuenta de nube o un servidor real.

La inspeccion funcional pendiente puede completarse despues con resultados anonimizados en el Lenovo e incorporarse como revision nueva al proyecto del PC de desarrollo. No hace falta mover datos comerciales para continuar desarrollando el POS original.
