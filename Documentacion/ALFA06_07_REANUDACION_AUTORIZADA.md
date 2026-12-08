# Reanudación del plan acelerado — fases B y C

15/11/2026. La instrucción del usuario autoriza secuencialmente ALFA 0.5, 0.6 y 0.7, sin pedir confirmación entre fases que superen sus pruebas críticas. Esa autorización persiste. Esta ejecución deja como último incremento entregado ALFA 0.5; **ALFA 0.6 y 0.7 no están implementadas**. No hay una migración de inventario/configuración empezada ni una base parcialmente migrada hacia ellas.

## Paso inicial

Leer AGENTS, CONTINUIDAD_ALFA05 y documentos de entrega/esquema. Verificar hashes y ejecutar la regresión contra un build nuevo de ALFA05 si cambian código/entorno. Preservar fuentes/ejecutable y bases anteriores antes de crear Alfa06. No tocar el perfil Ficticio que pueda tener abierto el operador; pruebas en perfiles únicos. La referencia PNG pendiente de 0.4.2 no autoriza inspeccionar nuevamente Eleventa ni copiar recursos.

## ALFA 0.6 — secuencia recomendada

1. Diseño y migración aditiva transaccional propia con marcador inventario versión 1. No convertir import_rows o HistoricalStock en saldo actual.
2. Identidad de local durable y única por perfil; producto por identidad inmutable del catálogo. Existencias enteras para UNIDAD del modelo actual; no introducir cantidades fraccionarias sin validarlas.
3. Movimiento UUID, tipo, local, producto, delta, snapshot de código/descripción, motivo, instante UTC, referencia de venta/línea y revisión. UNIQUE de efecto por venta/línea/local; registros inmutables.
4. Procedimiento explícito de carga inicial con UUID de lote y confirmación; reintento idempotente, sin sobrescritura del historial. Saldo como agregado y/o materialización validada de movimientos, siempre dentro de una transacción.
5. Producto con seguimiento opcional y política de insuficiencia explícita de laboratorio. No activar seguimiento ni decidir rechazo/negativos para productos reales por defecto. Estado/desconocido no equivale a existencia cero importada.
6. Descuento de venta en el mismo SaleStore BEGIN IMMEDIATE que venta, líneas, impuestos y pagos. El reintento de una venta ya guardada retorna antes de crear movimientos nuevos. No descontar por borrar un borrador o abrir el formulario.
7. UI Inventario en el contenedor clásico: búsqueda, entradas/salidas, ajustes justificados, mínimo/alertas, sin existencias, movimientos y kardex por local. No mezclar carros.
8. Pruebas independientes: inicialización repetida, políticas de insuficiencia, no seguimiento, ventas simultáneas, reintento y respuesta perdida, interrupción antes/después de commit, backup/restore, snapshots tras editar producto, aislamiento entre dos locales y regresión completa de caja.

Solo tras esa puerta crítica crear entrega 0.6. Conservar 0.5 intacta. No avanzar a 0.7 ante pérdidas, duplicados, corrupción o cierres no controlados sin resolver.

## ALFA 0.7 — secuencia recomendada

Configuración versionada y auditada por perfil/local; campos de identidad, moneda CLP y zona explícita, sin cambiar reloj global. Preferencias que afecten nuevas operaciones deben conservar snapshots y no reinterpretar ventas/cortes/movimientos anteriores.

Operadores y permisos básicos necesitan un diseño de sesión/autenticación local verificable, sin contraseñas en texto plano ni rol administrativo elegido libremente en un combo. Definir derivación de claves con herramientas existentes, almacenamiento de sales/parámetros, recuperación administrativa y pruebas de bypass/permiso antes de habilitar restricciones. Etiqueta de operador 0.5 no equivale a autenticación.

Respaldos: conservar API SQLite consistente, ampliar selección de destino externo autorizado, validar ruta/permisos/espacio, snapshot íntegro, hash, manifiesto y registro de resultado. No usar copia simple de base activa ni sobrescribir base operativa al restaurar. Pruebas a perfil nuevo y reporte explícito si el sandbox impide escribir en un destino; no pedir elevación ni eludir controles. La instrucción del usuario permite diseñar y ofrecer ese destino externo, pero no inventar resultados en dispositivos ausentes.

Estado/logs en UI sin secretos ni contenido comercial innecesario. Dispositivos solo informativos hasta contar con hardware y pruebas autorizadas. Configuración de inventario/caja aplica a operaciones nuevas con trazabilidad. Ejecutar regresión 0.1–0.6, migraciones fallidas/satisfactorias, restricciones, restauración, reapertura y pruebas visuales antes de entregar 0.7.

## ALFA 0.8

Solo diseño en esta etapa: ver ALFA08_DISENO_SINCRONIZACION_DIFERIDA_R1.md. No contratar proveedor, instalar servidor, conectar API, enviar bases ni incluir secretos por inercia.
