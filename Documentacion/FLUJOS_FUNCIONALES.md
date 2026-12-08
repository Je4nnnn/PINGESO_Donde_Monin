# Flujos funcionales de referencia

Todos son documentales o reconstruidos de A3; no ejecutados en Eleventa destino. Validaciones y mensajes exactos NO VERIFICADOS. No utilizar estas secuencias como instrucciones de prueba sobre la instalación comercial.

| ID | Flujo normal documental | Alternativas y dependencias pendientes |
|---|---|---|
| FE01 | Ventas → código/búsqueda → cantidad → revisar ticket → F12 → pago → recibido/cambio → confirmar con/sin impresión | Código desconocido, cantidad inválida, stock/kit insuficiente, descuento, pago insuficiente, cancelación; necesita catálogo, permisos y caja. |
| FE02 | Productos → alta/modificar → código/descripcion/precio/tipo → guardar | Duplicado, baja de producto usado, componentes de kit, importación con filas inválidas y promoción; sin prueba de guardado. |
| FE03 | Inventario → buscar → consultar saldo/movimientos → ajuste/agregado → confirmar | Motivo, permisos, negativos, componente sin control, mínimo/máximo y conciliación física; sin ajuste ejecutado. |
| FE04 | Ventas previas → seleccionar → devolución/anulación → motivo/autorización | Efectos en stock, pagos, IVA y corte dependen de reglas/build; no ejecutado. |
| FE05 | Caja → fondo → entradas/salidas → corte de cajero/día → consultar historial | Apertura/cierre son escritura; cruce de medianoche, diferencias, reimpresión y permisos pendientes. |
| FE06 | Reportes → tipo/período → consulta → exportación oficial si existe | A3 no acredita exportación; columnas/destinatario y exclusión de anuladas por validar. |
| FE07 | Créditos → cuenta → abono/liquidación → consulta | Datos personales y escritura excluidos; reglas de saldo/reversión pendientes. |
| FE08 | Compras → proveedor → orden → recepción | Efecto en stock/costos y parcialidades no verificados; no usado según A. |
| FE09 | Configuración → usuarios/permisos o respaldo | Sin guardar configuración, revelar credenciales, generar copia comercial o restaurar en instalación actual. |

Para documentar mensajes se necesita texto genérico revisado sin datos, estado anterior/posterior y evidencia del resultado. Ningún texto de error fue inventado a partir de validaciones de nuestro prototipo. Ver [flujo oficial de cobro](https://eleventa.com/aprender/cobrando-una-venta); describe producto, no prueba ejecución local.
