# Eleventa: evidencia tecnica

Observado el 2026-11-11 mediante registro de desinstalacion y VersionInfo publico de archivos. Instalacion: `C:\Program Files (x86)\AbarrotesPDV\`. Registro: `eleventa® Punto de Venta MonoCaja 5.00.29.1881`, DisplayVersion 5.00.29.1881. Ejecutable Abarrotes.exe: FileVersion 5.0.29.18, ProductName eleventa punto de venta MonoCaja, longitud 45.732.880 bytes. Son campos distintos; no se igualaron artificialmente las versiones.

Se identificaron archivos cliente Firebird, utilidades y bibliotecas OpenSSL por metadatos; esto sugiere dependencias distribuidas, no demuestra cuales se cargan ni acceso a una base. No se consultaron archivos de bases, configuraciones, licencias, credenciales ni datos del negocio. No hubo descompilacion ni ejecucion de utilidades de soporte.

La consulta especifica posterior encontro un proceso denominado Abarrotes (PID 7756) ya ejecutandose. Muestra de lectura en `Evidencias/eleventa_recursos.json`: WorkingSet 45.363.200 bytes (43,3 MiB), delta de CPU 0 segundos durante 1,382 segundos observados (0% en esa muestra; no representa carga comercial). CPU acumulada anterior 49,766 segundos, que no es porcentaje. Path no disponible y MainWindowHandle=0: no se pudo corroborar la ruta del proceso ni acceder a su ventana principal. Su asociacion con la instalacion es una inferencia por nombre; el inspector lo rechazo sin eludir la validacion. Consulta de servicios por nombres firebird/eleventa/abarrot sin coincidencias; no demuestra ausencia de servicios con otro nombre. No se inicio, detuvo ni interactuo con Eleventa.

## Referencias oficiales consultadas

- [Requisitos actuales](https://eleventa.com/aprender/requerimientos-de-computadora): 1 GHz, 8 GB RAM para Windows 10, 2 GB libres; no prueban requisitos historicos de la version instalada. El Lenovo tiene menos RAM que esa recomendacion actual.
- [Manual oficial](https://descargas.eleventa.com/manual-eleventa-punto-de-venta.pdf): disponible como referencia; no se realizo lectura exhaustiva ni se presume correspondencia exacta con 5.00.
- [Exportacion de productos e inventario](https://eleventa.com/aprender/exportar-productos-a-excel): catalogo desde F3 Productos/Catalogo/Exportar; inventario desde reporte de inventario con modulo activo. Documentado publicamente, NO ejecutado localmente.
- [Movimientos de inventario](https://eleventa.com/aprender/movimientos-de-inventario): exportacion a Excel y opciones de reporte documentadas.
- [Reporte de ventas](https://eleventa.com/aprender/reporte-de-ventas): periodos y resumen; no confirma por si solo exportacion general.
- [Reporte por cliente](https://eleventa.com/aprender/reporte-ventas-por-cliente): documenta exportacion Excel. No se accedio a informacion de clientes y no se recomienda exportarla para este analisis.

Las guias actuales pueden diferir de la version local. Toda exportacion comercial queda pendiente de una solicitud especifica del cliente, alcance y destino; no se genero ninguna.
