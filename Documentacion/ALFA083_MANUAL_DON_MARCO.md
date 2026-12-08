# Consulta sencilla para Don Marco

Solo usar datos ficticios en esta versión. Abra el POS con el comando del README y pulse IVA (F9). La primera pantalla muestra el mes actual. Puede elegir Hoy, Mes actual, Mes anterior o indicar Desde/Hasta y Consultar rango.

- «Cuánto vendí» suma ventas confirmadas del período en este equipo.
- «IVA generado estimado» muestra el impuesto contenido conocido. Si faltan clasificaciones, es parcial o sin determinar.
- «IVA de compras acreditable» y «IVA aproximado a pagar» no están determinados: todavía no hay documentos de compras validados ni antecedentes tributarios suficientes.
- «Reserva sugerida» es orientativa, no el monto definitivo del SII.
- «Ventas pendientes de clasificar» indica el importe que falta revisar. Debajo aparece una hipótesis separada si todo ese importe fuera afecto al 19%. Nunca se suma al impuesto conocido.

«Ver detalle del cálculo» conserva información contable y snapshots históricos. «Antecedentes y clasificación futura» es administrativo: registre motivo y clasificación solo con antecedentes suficientes. No cambia ventas anteriores. El régimen declarado tampoco habilita un pago real.

Al volver desde Ventas, el resumen vuelve a consultar SQLite. Espere que termine la consulta antes de cerrar el POS. Exportar CSV genera un archivo nuevo en el perfil, con fecha, alcance y advertencias. No lo interprete como declaración tributaria.

El panel web local muestra solamente operaciones recibidas. Elija todos los locales o uno, período y Actualizar. Se actualiza cada 30 segundos mientras esté visible y autorizado; al cerrar sesión deja de consultar. Revise última recepción, pendientes conocidos y advertencias por cada equipo. Si un food truck no informa o informa tarde, el consolidado puede estar incompleto aunque otros estén al día. No es tiempo real. Los detalles de inventario/caja indican su propio alcance histórico.

## Recorrido manual pendiente con Don Marco

En un perfil NUEVO de 0.8.3: abrir turno, confirmar una venta ficticia de $15.000 SIN_CLASIFICAR, abrir F9 y comprobar $15.000, «Sin determinar» e hipótesis $2.395. Volver a vender y volver a IVA; confirmar nuevo total. Cerrar turno sin diferencia, reiniciar y comprobar Reportes e IVA. Exportar CSV y revisar sus advertencias. Probar las cuatro selecciones de fechas y un mes vacío. Clasificar explícitamente solo ventas futuras con antecedentes ficticios; comprobar que la primera venta no cambia.

En un laboratorio NUEVO de tres locales: abrir panel local en Brave, filtrar por local, detener el envío de uno, confirmar advertencia de alcance incompleto, enviar sus pendientes y actualizar. Revisar contraste, tamaño, scroll, teclado y lectura a la resolución habitual. Hacer prueba real en Mac antes de afirmar compatibilidad. No reutilizar los laboratorios de 0.8.2 ni registrar ventas reales.
