# Casos de prueba Eleventa

No ejecutar EL10–EL18 en la instalación actual. Catálogo real declarado por usuario. Uso no comercial no acreditado, sin entorno separado ni respaldo restaurado. No se creó entorno comercial copiando bases o instalando por iniciativa propia. Preparación pendiente: operador aporta entorno autorizado del proveedor con datos exclusivamente ficticios, ubicación separada y restauración comprobada; sin detener/modificar instalación actual. Si no se garantizan condiciones, continuar solo lectura segura.

PASS técnico certifica la consulta, nunca una venta. Para escenarios amplios, desglosar cada operación en ejecución individual antes de probar, con ID derivado, hora, build y evidencia revisada.

## EL01 — Identificar proceso y build

- Objetivo: Identificar proceso y build.
- Precondiciones: Eleventa ya abierto; consulta limitada, sin títulos.
- Datos ficticios: N/A.
- Procedimiento previsto: Leer registro/VersionInfo y verificar ruta nativa.
- Criterio esperado (no observación): Identidad coincidente.
- Estado actual: PASS técnico.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL02 — Consultar árbol UIA seleccionado

- Objetivo: Consultar árbol UIA seleccionado.
- Precondiciones: PID/ruta/handle actual verificados; supervisor.
- Datos ficticios: N/A.
- Procedimiento previsto: Leer ControlView sin patrones de valores/acciones.
- Criterio esperado (no observación): Registrar cobertura sin inferir módulos.
- Estado actual: PASS consulta; cobertura comercial NO VERIFICADA.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL03 — Reconocer módulos y campos

- Objetivo: Reconocer módulos y campos.
- Precondiciones: Operador presenta pantalla segura, etiquetas anónimas.
- Datos ficticios: N/A.
- Procedimiento previsto: Captura limitada y ruta declarada, sin navegación automática.
- Criterio esperado (no observación): Relacionar controles con módulo.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL10 — Ticket, cantidades, descuento y cancelación

- Objetivo: Ticket, cantidades, descuento y cancelación.
- Precondiciones: Entorno ficticio separado y respaldo restaurado.
- Datos ficticios: TEST-A 1190; 2 unidades; descuento solo si habilitado.
- Procedimiento previsto: Agregar → variar cantidad → revisar total → retirar/cancelar sin finalizar.
- Criterio esperado (no observación): Capturar comportamiento/mensajes reales, no resultado supuesto.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL11 — Venta ficticia y pago insuficiente

- Objetivo: Venta ficticia y pago insuficiente.
- Precondiciones: Mismas condiciones; sin terminal ni tributación.
- Datos ficticios: TEST-A; recibido 1000 y luego 2380.
- Procedimiento previsto: Ensayar insuficiencia y confirmación exclusivamente en entorno separado.
- Criterio esperado (no observación): Resultado y efectos comprobados.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL12 — Alta/modificación y búsqueda

- Objetivo: Alta/modificación y búsqueda.
- Precondiciones: Entorno separado.
- Datos ficticios: SKU TEST-P, precio 2500.
- Procedimiento previsto: Crear → buscar → modificar → revisar; probar duplicado.
- Criterio esperado (no observación): Campos/reglas observables con evidencia.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL13 — Departamentos/promociones/importar/exportar

- Objetivo: Departamentos/promociones/importar/exportar.
- Precondiciones: Entorno separado, archivo ficticio y destino proyecto.
- Datos ficticios: TEST-DEP y filas ficticias válidas/inválidas.
- Procedimiento previsto: Configurar de prueba → importar → revisar errores → exportar ficticio.
- Criterio esperado (no observación): Sin tocar catálogo real; columnas/error registrados.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL14 — Inventario/movimientos/mínimos/máximos

- Objetivo: Inventario/movimientos/mínimos/máximos.
- Precondiciones: Entorno separado; verificar si máximo existe.
- Datos ficticios: TEST-P saldo 10; ajuste -2.
- Procedimiento previsto: Registrar → consultar kardex → revisar alertas.
- Criterio esperado (no observación): Efecto único y estados observados; no asumir campo máximo.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL15 — Packs y falta de componente

- Objetivo: Packs y falta de componente.
- Precondiciones: Entorno separado.
- Datos ficticios: TEST-K con TEST-C controlado y TEST-N sin control.
- Procedimiento previsto: Armar composición → vender/insuficiencia → consultar movimiento.
- Criterio esperado (no observación): Contrastar bloqueo/negativo sin extrapolar.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL16 — Caja/corte/compra/crédito

- Objetivo: Caja/corte/compra/crédito.
- Precondiciones: Entorno separado, roles/turno ficticios.
- Datos ficticios: Fondo TEST 10000; operaciones ficticias.
- Procedimiento previsto: Ejecutar cada subcaso por separado y registrar efectos.
- Criterio esperado (no observación): Cierre, recepción/abono y reportes conciliados.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL17 — Usuarios/permisos/configuración

- Objetivo: Usuarios/permisos/configuración.
- Precondiciones: Entorno separado; sin credenciales reales.
- Datos ficticios: Administrador/vendedor ficticios.
- Procedimiento previsto: Intentar acción denegada y autorizada; revisar registro.
- Criterio esperado (no observación): Sin acceso indebido; política observada.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.

## EL18 — Reportes por período

- Objetivo: Reportes por período.
- Precondiciones: Entorno separado con ventas ficticias conocidas.
- Datos ficticios: Dos fechas y anulación de prueba.
- Procedimiento previsto: Consultar filtros/exportación ficticia → conciliar.
- Criterio esperado (no observación): Totales/estados/columnas registrados.
- Estado actual: NO VERIFICADO.
- Resultado/evidencia: ver RESULTADOS.md; para no ejecutados, sin evidencia funcional.
