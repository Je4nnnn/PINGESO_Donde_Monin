# DONDE MONIN — ESTILO CLÁSICO — ALFA 0.4.2

Solo laboratorio. No apto para ventas reales, pagos ni documentos tributarios.

Inicio: `IniciarLaboratorio.cmd`. Binario: `Entrega/0.4.2-laboratorio/DondeMonin.Alfa042.exe`, assembly 0.4.2.0. Mantener dentro del proyecto completo. Perfil independiente `Alfa042/Perfiles/Ficticio`: tres productos demostrativos; no se copian bases anteriores ni el catálogo comercial.

F1 Ventas, F6 Productos, F7 Reportes, F9 IVA. Inventario, Corte y Configuración están deshabilitados e identificados como pendientes. F1 regresa al ticket desde las vistas administrativas. F2/Enter agrega, F3 busca, F4 modifica cantidad, Supr quita y F12 confirma el cobro simulado. Los atajos y los mecanismos de pendientes, recuperación y respaldo se conservan.

Reportes e IVA: Hoy/Mes o Desde/Hasta y Consultar rango. Cambiar fechas no actualiza por sí solo: vuelva a consultar después de vender. Exportar CSV conserva el resultado consultado completo; las tablas muestran hasta 500 filas. Detalle histórico conserva el UUID completo y los precios de la venta. Los detalles del cálculo incluyen UTC, zona, redondeo y supuestos.

IVA es una estimación administrativa: desconocido no equivale a exento. Impuesto definitivo NO DETERMINADO. Solo TEST-A y TEST-B del perfil nuevo tienen clasificación tributaria demostrativa; no asignar esa clasificación a productos reales.

En pantallas pequeñas la ficha de Productos permite desplazamiento vertical para ver identidad y existencias históricas. Estas últimas no representan stock operativo. Seleccionar un producto carga su formulario para modificarlo; no se añadió una operación comercial nueva llamada Modificar.

Framework 4.8.1, WinForms y winsqlite3 x86 existentes. Sin dependencias nuevas, instalaciones ni internet. Ejecutar desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa042\Scripts\Ejecutar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa042\Scripts\Probar.ps1
```

La suite crea builds y perfiles ficticios únicos, sin sustituir esta entrega. Restaurar.ps1 conserva la restauración exclusivamente a un perfil nuevo. No reemplazar bases ni borrar journals.

Referencia visual pendiente: `ReferenciasUI/DondeMonin_Referencia_Eleventa_Clasico.png` no estaba disponible al desarrollar esta revisión. El estilo responde a la descripción del usuario y los antecedentes estructurales; no se declara cotejo con esa imagen. Ver informe y continuidad ALFA042 en Documentacion.
