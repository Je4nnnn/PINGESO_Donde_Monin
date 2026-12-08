# Resultados del recorrido

Revision: 2026-11-11T03:16:26.7882572-03:00. Origen: SOLO_INFORMES_HISTORICOS; siete modulos restantes NO EJECUTADOS. Solo estructura; Screen es declaracion. Funcionalidades NO PROBADAS. El nombre completo expresa el objetivo; cobertura incompleta.

| Modulo declarado | Fecha | PID / HWND | Resultado | Estructura | Funcion | Resumen/carpeta exacta |
|---|---|---|---|---|---|---|
| F1_VENTAS | 2026-11-11T02:45:45.2701157-03:00 | 20648 / 1378186 | TECNICO_OK | ESTRUCTURA_REGISTRADA | NO_PROBADA | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024544_5b98a9 |
| F3_PRODUCTOS | 2026-11-11T02:46:02.6188800-03:00 | 20648 / 1378186 | TECNICO_OK | ESTRUCTURA_REGISTRADA | NO_PROBADA | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024602_0c9c38 |
| F4_INVENTARIO | 2026-11-11T03:01:47.0136077-03:00 | 20648 / 1378186 | TECNICO_OK | ESTRUCTURA_REGISTRADA | NO_PROBADA | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_030146_973966 |
| REPORTES |  |  /  | NO_EJECUTADO | NO_VERIFICADO | NO_PROBADA |  |
| CORTE |  |  /  | NO_EJECUTADO | NO_VERIFICADO | NO_PROBADA |  |
| F2_CREDITOS |  |  /  | NO_EJECUTADO | NO_VERIFICADO | NO_PROBADA |  |
| CLIENTES |  |  /  | NO_EJECUTADO | NO_VERIFICADO | NO_PROBADA |  |
| COMPRAS |  |  /  | NO_EJECUTADO | NO_VERIFICADO | NO_PROBADA |  |
| FACTURAS |  |  /  | NO_EJECUTADO | NO_VERIFICADO | NO_PROBADA |  |
| CONFIGURACION |  |  /  | NO_EJECUTADO | NO_VERIFICADO | NO_PROBADA |  |

## Comparaciones entre capturas tecnicamente validas consecutivas

Se salta sobre modulos omitidos/fallidos; no significa adyacencia de pantallas. Metadatos iguales no certifican instancia sin reinicio. Si cambia principal/proceso/sesion no se fuerza comparacion.

| Antes exacto | Despues exacto | Estado | Total | Altas | Bajas | Visibles | Ocultos | Enabled | Bounds | Parent | Clase | Comparacion exacta |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024544_5b98a9\native.json | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024602_0c9c38\native.json | COMPARADO | 82 | 0 | 0 | 47 | 33 | 2 | 0 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_031625_777374.json |
| C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_024602_0c9c38\native.json | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_030146_973966\native.json | COMPARADO | 73 | 21 | 0 | 0 | 47 | 2 | 3 | 0 | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_cambio_20261111_031626_26bcb2.json |

Confirmacion del operador no verifica modulo. TECNICO_OK exige resumen/trabajador/JSON, PID/ruta/handle y estructura coherentes. ESTRUCTURA_REGISTRADA no prueba etiquetas, foco, acciones, permisos o persistencia. Errores completos y registros por paso en su logFolder del manifiesto. limited=false no cubre controles sin HWND. No se capturan valores, filas o titulos. Los informes no reproducen textos de errores para evitar incorporar nombres libres.
## Anexo de preparacion del recorrido — 11/11/2026

Este informe inicial se genero exclusivamente desde F1/F3/F4 historicos. Los siete modulos restantes no se capturaron. Instrucciones de ejecucion en Herramientas/InspectorEleventa/README_RECORRIDO.md; pruebas y rutas de validacion en Documentacion/VALIDACION_RECORRIDO.md. ProbarRecorrido completo 43 aserciones PASS con salida 0, sin invocar el inspector. SoloInformes tambien termino con salida 0; una segunda ejecucion genero una revision independiente y conservo los informes iniciales. La prueba interactiva real desde PowerShell normal sigue pendiente.