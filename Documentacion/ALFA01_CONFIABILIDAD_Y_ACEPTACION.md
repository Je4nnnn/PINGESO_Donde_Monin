# ALFA 0.1 — plan de confiabilidad y criterios previos

Definido antes de implementar. Todos los escenarios usan exclusivamente catalogo y bases ficticias dentro del proyecto. No ejecutar contra Eleventa. Version alfa experimental, no apta para ventas reales. Criterios propuestos de laboratorio, distintos de aceptacion comercial por Don Marco.

## Criterios y pruebas automatizadas necesarias

| ID | Criterio de aceptacion de laboratorio / prueba |
|---|---|
| A01 | Sonda x86 carga SQLite real del SO, transacciona, cierra/reabre y recupera; compila con herramientas existentes sin instalacion |
| A02 | Precios/cantidades/lineas validos, total entero checked; vacio, fuera de limites y desbordamiento rechazados sin efectos |
| A03 | Encabezado y lineas se confirman juntos; excepcion entre insertos revierte todo y deja solicitud pendiente |
| A04 | Confirmacion solo posterior a commit; error de almacenamiento/bloqueo/solo lectura no produce recibo ni vacia solicitud |
| A05 | Repetir misma solicitud mantiene una venta y mismas lineas; UUID igual con payload distinto falla explicitamente |
| A06 | Dos escritores de prueba con mismo UUID no duplican; timeout de lock es acotado y visible |
| A07 | Cerrar y reabrir proceso recupera venta, lineas, precios y total historicos, sin depender del catalogo actual |
| A08 | Terminar exclusivamente un proceso propio de prueba antes de commit: ninguna venta parcial; tras commit y antes de respuesta: una sola venta recuperable con el mismo UUID |
| A09 | Solicitud pendiente durable sobrevive reinicio; se reconcilia antes de habilitar otro intento; no auto-registra al arrancar |
| A10 | Base corrupta o version/esquema ajenos se rechazan preservando bytes; no crear una base vacia sobre la averiada |
| A11 | Backup consistente con API SQLite, integridad y conciliacion; restauracion a destino nuevo conserva IDs, lineas y totales; no sobrescribir activo |
| A12 | Error del log no se convierte en exito de almacenamiento ni pierde una venta confirmada; logs sin secretos y fuera del dominio |
| A13 | UI compacta con teclado; boton de confirmar bloqueado durante tarea y edicion bloqueada en pendiente; sin SQL en hilo UI durante confirmacion |
| A14 | Fallo de disco lleno se simula en SQLite mediante limite de paginas en base ficticia, sin llenar el disco real; cero confirmaciones falsas |
| A15 | Prueba de estabilidad con ventas ficticias y repetidos reinicios; PRAGMA integrity_check/foreign_key_check y conciliacion de sumas |

No eliminar o alterar journals SQLite para forzar fallos. Terminaciones abruptas son solo de ejecutables propios de prueba identificados, sobre perfiles nuevos. Matar un proceso no simula corte electrico, caida del SO, controlador defectuoso ni fsync mentiroso; esas condiciones quedan pendientes de laboratorio especifico autorizado, sin apagados destructivos del PC actual. No prometer perdida cero ante cualquier averia.

## Puerta de hardware / Lenovo C225

Medir en el Lenovo real con su runtime y SQLite verificados, nunca trasladar tiempos del Intel actual. Propuesta inicial a validar: arranque hasta ventana lista p95 <=5s en 10 arranques; 1000 ventas ficticias sin error/duplicados, confirmacion p95 <=1s y max <=3s sin carga ajena; memoria de trabajo estable <=150MiB tras calentamiento; respuesta de teclado visible <=100ms durante guardado y ventana util a 1024x768. Son metas, no mediciones ni compromiso comercial aprobado. Registrar SO/parches, bitness, disco disponible, cantidad de datos y carga. No afirmar rendimiento a partir de un formulario invisible.

Probar reinicios y recuperacion, verificacion/restore, uso prolongado y error de almacenamiento en el dispositivo. Sin resultado real Lenovo, compatibilidad y eleccion final de UI quedan PENDIENTES. Si WinForms no cumple medir otro candidato antes de migrar, sin instalar por iniciativa propia.

## Puerta comercial posterior

Para sustituir el POS: Marco valida tareas, alcance, reglas y reportes; politica tributaria/fuentes por responsable competente; permisos, respaldos externos y restauracion, soporte, perifericos, SO/runtime/dependencias soportados, piloto separado y plan de retorno. Alfa que compila o supera tests no satisface esa puerta. No implementar sincronizacion, servicios, caja, facturas, stock, descuentos o modulos no validados en 0.1.

## Reversion

Mantener Prototipo intacto. Alfa01 sera una carpeta aislada de fuentes y scripts propios, builds/logs/perfiles con nombres unicos. Volver al estado previo consiste en dejar de ejecutar alfa; no migrar base comercial ni cambiar tareas existentes. No abrir una base de esquema nuevo con binario antiguo. Conservar datos y evidencias de cada revision; restaurar solo a perfil nuevo verificado.
