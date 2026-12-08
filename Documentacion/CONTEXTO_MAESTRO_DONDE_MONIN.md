# Contexto maestro DONDE MONIN

Don Marco ya utiliza Eleventa para vender en ferias y eventos. A describe un carrito y dos foodtrucks, sin demostrar operación simultánea permanente. El problema prioritario es anticipar cuánto dinero reservar para IVA y compartir reportes sin rehacerlos en Excel. Inventario y packs agregan trabajo manual. No se parte de ausencia de POS.

## Contexto académico y cronología

B y el encargo dicen PINGESO 1-2026; A describe PINGESO 2-2026. Confirmar denominación antes de una entrega institucional. A sitúa demo y planificación el 22/10, actualización visual el 05/11 y presentación prevista el 06/11. No hay prueba de presentación realizada o aceptación. Los hitos del 13/11 y 16/11 son calendario documentado, no cumplimiento. La LPS exige distinguir capacidades comunes y variaciones; no obliga a compartir datos entre clientes.

## Dos desarrollos que deben conservarse

1. Lenovo: C# WinForms x86, Framework existente, dominio en memoria y dos pestañas. Compila y sus pruebas pasan ahora en el PC destino. No tiene SQLite, inventario, caja, usuarios ni sincronización.
2. Histórico A2: Go, HTML/CSS/JavaScript ES modules y SQLite, varios procesos con gateway; documenta catálogo/packs, ventas con estados, anulación, reportes/CSV y permisos de demo. Se revisaron sus documentos, no su implementación completa. No se ejecutó ni se mezcló con el WinForms. Depende de otro componente excluido del análisis; no dar por resuelta su reutilización.

Ambos contienen ideas aprovechables, pero no constituyen una única implementación ni certifican producción. A2 redondea IVA por línea; C por venta. Resolver esa diferencia con casos acordados, sin alterar el historial.

## Dirección y alcance

Conservar navegación horizontal compacta, ticket central, teclado y formularios sencillos; implementación y recursos originales. A1 indica retirar Clientes de la propuesta y dejar fuera Compras/Facturas operativas. Créditos/promociones/mayoreo/vales permanecen pendientes. El encargo solicita estudiarlos en Eleventa: estudiarlos no implica incorporarlos al producto.

U fija tres POS locales independientes con operación sin internet, sincronización diferida por conexión celular y panel web consultable desde Mac. Es una condición del proyecto actual; A no acredita todavía que Marco haya validado todos sus detalles. SQLite/API HTTPS/PostgreSQL es arquitectura propuesta, sin conexiones reales.

## IVA y valor

Separar IVA contenido en ventas, estimación administrativa mensual y referencia para reservar. Ninguno equivale por sí solo al impuesto final a pagar. La demo usa 19/119 sobre bruto afecto, redondeo por venta y ejemplos ficticios. No trasladar esa regla a producción sin validar fuente, fechas, ajustes, exenciones y responsable. Reportes deben contrastarse con una muestra anonimizada y destinatario.

## Estado actual y continuidad

Eleventa destino: registro 5.50.05.2517, archivo 5.50.5.25. Lenovo: registro histórico 5.00.29.1881, archivo histórico 5.0.29.18. No se volvió al Lenovo a medirlo. En destino UIA solo entrega Window y TitleBar; ningún módulo comercial verificado en vivo. No se consultaron bases comerciales.

Pruebas actuales: compilación y 19 aserciones de dominio PASS; tres botones propios y raíz UIA con dos hijos PASS, procesos con salida 0. Ver ESTADO_PROTOTIPO y diagnóstico. Requisitos y pantallas son borradores verificables; faltan cliente, reglas y pruebas de campo. Leer FUENTES_Y_EVIDENCIAS, MATRIZ_DECISIONES y CONTINUIDAD_CODEX para continuar.

## Decision vigente ALFA 0.1 — 11/11/2026

Instruccion expresa U: Go queda definitivamente descartado, sin reutilizacion; se conserva solo el historial. La prioridad es confiabilidad durante atencion, desarrollo alfa incremental con datos ficticios y sin reemplazar el POS comercial. WinForms es opcion provisional, no obligacion. Esta instruccion supera menciones anteriores que lo trataban como base fija o dejaban Go como candidato.

Se audito Core/Program/tests. No reutilizar Register.Sell como confirmacion; solo invariantes/conceptos originales de validacion y totales. Se documentaron decision y aceptacion antes de implementar y se verifico SQLite x86 del sistema con transaccion real ficticia. ALFA 0.1 aislada en Alfa01: dominio/aplicacion/SQLite/logs/recuperacion/UI, UUID durable, idempotencia, commit antes de confirmar y backup/restore a perfil nuevo. Sin red, sincronizacion ni modulos adicionales.

Runtime observado Release 533325 corresponde a Framework 4.8.1, aunque el campo Version sea 4.8.09037 y documentos historicos dijeran 4.8. Los scripts/config de alfa exigen 4.8.1 presente; no se instalo nada ni se certifico 4.8 limpio. SQLite 3.43.2 del SO verificado tecnicamente, sin certificar seguridad o distribucion actualizada.

Leer Documentacion/ALFA01_DECISION_TECNOLOGICA.md, ALFA01_CONFIABILIDAD_Y_ACEPTACION.md y ALFA01_RESULTADOS.md; instrucciones en Alfa01/README.md. Suite definitiva: 83 PASS y salida 0 en Evidencias/Alfa01_Pruebas_20261111_185856_0abf671e63294e6cbf346cd4e467eb72. Medicion separada de 1000 ventas ficticias y restauracion CLI en Evidencias/Alfa01_Cierre_20261111_185448_c6e55dc0051c42278d7a7c0e72952c32. Las pruebas originales 19 pasaron con binario nuevo, Prototipo intacto.

Lenovo C225 no medido con alfa. Ejecutar manualmente sonda/suite/MedirHardware desde su raiz copiada, sin instalar/elevacion y sin datos reales. Falta validacion visual/teclado/DPI, estabilidad prolongada, energia/almacenamiento fisico, SO/parches/ESU comercial aplicable y politica de distribucion/proveedor. Resultados Intel no certifican Lenovo ni uso comercial. No reemplazar Eleventa. Siguiente incremento segun retroalimentacion de Marco; no implementar sincronizacion o funciones no validadas por inercia.