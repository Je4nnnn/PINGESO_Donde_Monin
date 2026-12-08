# DONDE MONIN ALFA 0.4.1 — laboratorio

Abrir `IniciarLaboratorio.cmd`. Ejecutable: `Entrega/0.4.1-laboratorio/DondeMonin.Alfa041.exe`, versión 0.4.1.0. Mantener la carpeta dentro del proyecto completo. No requiere internet; usa Framework 4.8.1 y winsqlite3 x86 existentes. No instalar componentes por iniciativa propia.

Navegación común: Ventas F1, Productos F6, Reportes F7, IVA F9. F1 vuelve a Ventas desde cualquier módulo; Esc desde Reportes/IVA vuelve conservando la consulta. Las cuatro secciones comparten la ventana principal. La importación y la confirmación de acciones conservan sus diálogos existentes.

Reportes: Hoy, Mes o fechas Desde/Hasta y Consultar rango. Total vendido y operaciones confirmadas arriba; operaciones, productos por precio y detalle histórico en pestañas. El identificador abreviado tiene ocho caracteres: no garantiza unicidad; el UUID completo está en Detalle histórico y CSV. Las tablas muestran hasta 500 filas; los resúmenes y el CSV incluyen el resultado completo validado. Hay que volver a consultar tras vender. Cambiar fechas sin consultar no actualiza el resultado.

IVA: siete indicadores administrativos e impuesto definitivo NO DETERMINADO. Los supuestos, fechas UTC, zona y redondeo están en Detalles del cálculo. Los importes sin clasificación siguen separados de los exentos; una estimación con importes desconocidos es incompleta. No es impuesto a pagar ni documento tributario.

Datos propios en `Alfa041/Perfiles/Ficticio`, inicialmente tres productos y cero ventas. TEST-A afecto y TEST-B exento son asignaciones ficticias demostrativas; TEST-C no está clasificado. No se copian ventas ni perfiles anteriores. No usar productos comerciales para pruebas.

Desde la raíz del proyecto:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa041\Scripts\Ejecutar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa041\Scripts\Probar.ps1
```

Probar crea otro build y evidencia con nombres únicos; no sustituye la entrega. Restaurar.ps1 restaura únicamente a un perfil nuevo. No borrar journals ni reemplazar bases anteriores.

Resultados, límites y decisiones pendientes: `Documentacion/ALFA041_ENTREGA_Y_PRUEBAS.md` desde la raíz. Continuidad: `Documentacion/CONTINUIDAD_ALFA041.md`.

**Solo evaluación de laboratorio. No apto para producción, pagos reales ni documentos tributarios.**
