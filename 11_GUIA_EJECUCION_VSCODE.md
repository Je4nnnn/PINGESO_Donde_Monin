# Abrir y ejecutar

En PowerShell:

```powershell
Set-Location 'C:\Users\Punto\DondeMonin_Analisis'
```

Abrir VS Code manualmente con Archivo > Abrir carpeta y seleccionar esa ruta. La apertura GUI esta pendiente de comprobacion; no se confunde editor con compilador. Si `code` no esta en PATH, una apertura con todos sus nuevos datos de usuario dentro del proyecto puede hacerse asi:

```powershell
& "$env:LOCALAPPDATA\Programs\Microsoft VS Code\bin\code.cmd" --user-data-dir "$PWD\.vscode-local\user" --extensions-dir "$PWD\.vscode-local\extensions" "$PWD"
```

Esta variante crea un perfil local separado sin cambiar el global y no instala extensiones; no fue ejecutada durante esta sesion. No copiar el perfil al trasladar el proyecto. Alternativamente usar `code .` solo si el comando esta disponible y el operador autoriza el uso normal de su perfil global.

Compilar, probar y ejecutar sin VS Code:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Compilar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\ProbarGUI.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Ejecutar.ps1
```

La opcion Bypass se limita al proceso; no modifica la politica persistente. Revisar los scripts antes de ejecutarlos. En VS Code: Terminal > Ejecutar tarea > Compilar/Probar/Ejecutar; Ctrl+Shift+B compila. La prueba GUI adicional se ejecuta desde terminal. No hay configuracion F5 porque no se detecto depurador compatible.

El ejecutable ya generado tambien abre con doble clic en `Prototipo\bin\DondeMonin.exe`, sin recompilar. Usa productos ficticios. Seleccionar producto, cantidad, Agregar; Quitar linea requiere seleccion. Simular venta registra solo memoria y muestra confirmacion. Resumen del dia suma ventas de esta sesion con fecha local. Cerrar pierde todo; no emite documentos tributarios.

Para trasladar: copiar el proyecto completo, abrir PowerShell en su nueva raiz y ejecutar Probar.ps1. Los scripts resuelven rutas desde PSScriptRoot; no dependen de la carpeta de trabajo para compilar. Requiere Windows y runtime .NET Framework compatible; para recompilar tambien csc en la ruta Framework v4. No instala nada si falta. Validar en .NET Framework 4.8 limpio; no es ejecutable autocontenido. Inspector Eleventa usa la ruta local autorizada exacta: revisar su lista permitida si se traslada la instalacion, sin ampliar a procesos arbitrarios.
