# ALFA 0.4.1 → ALFA 0.4.2 — comparación de interfaz

14/11/2026. Capturas de nuestro software y datos ficticios; ninguna imagen o recurso comercial fue incorporado al producto.

La imagen solicitada `ReferenciasUI/DondeMonin_Referencia_Eleventa_Clasico.png` no existía en el proyecto ni se encontró por nombre en el escritorio. Se solicitó su ubicación. **El cotejo con esa referencia obligatoria queda pendiente**; no se presenta este documento como comparación con ella. La nueva apariencia aplica la descripción textual de Don Marco transmitida por el usuario y los antecedentes estructurales del proyecto.

| Elemento | ALFA 0.4.1 | ALFA 0.4.2 |
|---|---|---|
| Identidad | Cabecera verde petróleo de una línea | DONDE MONIN / PUNTO DE VENTA en dos líneas, fondo claro y acento violeta |
| Navegación | Cuatro botones integrados | Siete posiciones horizontales con íconos propios; cuatro módulos operativos y tres pendientes deshabilitados |
| Módulos | Título grande sobre fondo claro | Barra de sección azul oscuro |
| Acciones | Botones planos | Botones rectangulares grises con relieve estándar Windows |
| Ticket/tablas | Tonos verdes y filas altas | Encabezados grises, bordes finos, selección azul y filas compactas |
| Total y cobro | Panel de total con botón verde | Total azul oscuro, botón F12 destacado en azul claro; visibles con 30 líneas a 800×600 |
| Productos pequeño | Columnas adicionales con desplazamiento horizontal | Catálogo ajustado y ficha con desplazamiento vertical para metadatos históricos |
| Reportes | Tarjetas y tablas en estilo verde | Resumen con borde, barra azul y tablas clásicas; mismas consultas y exportador |
| IVA | Siete indicadores y detalles secundarios | Indicadores clásicos compactos, misma separación tributaria y advertencias |
| Estado | Etiqueta inferior plana | Barra inferior gris con borde discreto |
| Persistencia/cálculo | SQLite y servicios existentes | Fuentes de servicios idénticas; ningún cambio de esquema o fórmula |

## Reportes a 1366×768

Antes:

![Reportes ALFA 0.4.1](../Evidencias/Alfa041_Pruebas_20261114_150852_6fb8deda94cc406c8c281eb5e9d4065f/ReportsUiTests_DatosFicticios/Reportes_1366.png)

Después:

![Reportes ALFA 0.4.2](../Evidencias/Alfa042_Pruebas_20261114_171139_6b144f3b891d4cf4b1132755df32f5b0/ReportsUiTests_DatosFicticios/Reportes_1366.png)

## IVA a 800×600

Antes:

![IVA ALFA 0.4.1](../Evidencias/Alfa041_Pruebas_20261114_150852_6fb8deda94cc406c8c281eb5e9d4065f/ReportsUiTests_DatosFicticios/IVA_800.png)

Después:

![IVA ALFA 0.4.2](../Evidencias/Alfa042_Pruebas_20261114_171139_6b144f3b891d4cf4b1132755df32f5b0/ReportsUiTests_DatosFicticios/IVA_800.png)

## Ticket con muchas líneas y ficha histórica

![Ventas con 30 líneas, 800×600](../Evidencias/Alfa042_Pruebas_20261114_171139_6b144f3b891d4cf4b1132755df32f5b0/ReportsUiTests_DatosFicticios/Ventas_30lineas_800.png)

![Ficha histórica desplazada, 800×600](../Evidencias/Alfa042_Pruebas_20261114_171139_6b144f3b891d4cf4b1132755df32f5b0/ReportsUiTests_DatosFicticios/Productos_historia_800.png)

Los conjuntos de prueba se crean de nuevo en cada ejecución: UUID y fechas cambian, y ALFA 0.4.2 añade 30 productos ficticios para probar un ticket extenso. Las diferencias de filas no son una migración ni modificación de los 82 productos históricos. Las capturas comparan distribución y apariencia, no bases comerciales ni exactitud de una implementación de Eleventa. El inventario estructural no certifica colores, etiquetas, funciones ni atajos de sus botones.
