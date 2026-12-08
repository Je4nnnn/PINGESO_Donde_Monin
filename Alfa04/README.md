# DONDE MONIN ALFA 0.4 — laboratorio

Abrir `IniciarLaboratorio.cmd`. Ejecutable: `Entrega/0.4.0-laboratorio/DondeMonin.Alfa04.exe`.

Datos independientes en `Alfa04/Perfiles/Ficticio`. La entrega inicial contiene tres productos ficticios y cero ventas. TEST-A: afecto **demostrativo**, TEST-B: exento **demostrativo**, TEST-C: sin clasificar. Estas asignaciones no describen productos reales ni obligaciones tributarias.

Ventas F1, Productos F6, botones Reportes e IVA. Las ventanas administrativas son independientes y permiten volver a Ventas sin cerrarlas. Hoy/Mes/Consultar refrescan el período; CSV exporta el resultado consultado dentro del proyecto. El resumen incluye todo el resultado; cada tabla muestra hasta 500 filas para acotar trabajo en el hilo UI.

Instrucciones y casos con resultados esperados: `Documentacion/ALFA04_GUIA_EJECUCION.md` desde la raíz. Cálculos: `Documentacion/ALFA04_CALCULOS_Y_SUPUESTOS.md`. Evidencia y limitaciones: `Documentacion/ALFA04_PRUEBAS.md`.

Mantener el ejecutable dentro del proyecto. Requiere el Framework 4.8.1 y winsqlite3 x86 del entorno existente; no se instaló software. Sin internet, pagos, documentos tributarios, inventario operativo ni sincronización. **No apto para producción.**

Desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\Ejecutar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa04\Scripts\ProbarPrincipal.ps1 -Modo observed
```

Compilar genera otro build y no sustituye automáticamente la entrega verificada. Las suites crean bases ficticias nuevas. No usar perfiles anteriores, Excel comercial ni Eleventa para ensayos automatizados.
