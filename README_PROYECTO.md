# DONDE MONIN — PINGESO 1-2026

Base tecnica y documental original para POS de tres food trucks. Se genero un prototipo WinForms con datos ficticios, compilado y probado; Eleventa se mantuvo separado. No se instalaron programas/extensiones, no se consultaron bases comerciales, no se ejecutaron ventas reales ni se conectaron servicios externos.

Comenzar por [diagnostico](00_DIAGNOSTICO_ENTORNO.md), [estado](ESTADO_DESARROLLO.md) y [guia de ejecucion](11_GUIA_EJECUCION_VSCODE.md). Los informes 00 a 11 cubren entorno, VS Code, instalacion Eleventa, accesibilidad, requisitos, arquitectura y pruebas. [Siguientes pasos](SIGUIENTES_PASOS.md) indica pendientes.

```powershell
Set-Location 'C:\Users\Punto\DondeMonin_Analisis'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Scripts\Ejecutar.ps1
```

Sin VS Code tambien se puede abrir `Prototipo\bin\DondeMonin.exe`. Framework instalado y csc existente permitieron evitar nuevas dependencias. Los datos se pierden al cerrar. IVA contenido estimado de demostracion, no declaracion tributaria.

Codigo: `Prototipo/src/Core.cs` (dominio en memoria), `Program.cs` (interfaz); pruebas en `Prototipo/tests`; herramientas y resultados en `Herramientas/InspectorUI` y `Evidencias`. UIA de Eleventa sigue bloqueada por falta de ventana accesible. Arquitectura SQLite/API/PostgreSQL es propuesta sin implementar.
