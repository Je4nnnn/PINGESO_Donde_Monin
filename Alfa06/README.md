# DONDE MONIN ALFA 0.6 — laboratorio

Abrir IniciarLaboratorio.cmd. Binario Entrega/0.6.0-laboratorio/DondeMonin.Alfa06.exe. Mantener dentro del proyecto completo; Framework 4.8.1 y winsqlite3 x86 existentes, sin instalaciones ni red.

En Inventario: indicar etiqueta del food truck y motivo, Vincular local una sola vez. El UUID de origen se genera y conserva. Cada perfil representa un solo local; no mezclar bases de carros.

Ingresar código, cantidad inicial, mínimo, seguimiento y política de laboratorio; Carga inicial requiere confirmación y nunca usa existencias históricas del Excel. Un producto sin inicializar no equivale a cero. Los productos sin seguimiento no se descuentan al vender. Política Rechazar impide descuentos insuficientes; Permitir negativo es una opción explícita de laboratorio pendiente de validación comercial.

Entradas/salidas usan cantidad positiva; Ajuste usa delta con signo. Motivo obligatorio. Guardar reglas modifica mínimo/seguimiento/política, conservando movimientos. Consultar aplica búsqueda y filtros bajo mínimo/sin existencias. Kardex conserva UUID, origen, fecha, snapshot histórico, cantidad, saldo y referencia; CSV incluye hasta 5000 movimientos recientes y no sobrescribe archivos.

Venta local, líneas, impuesto, pagos y movimientos se confirman en una sola transacción. Pendiente de venta conserva origen; F12 reintenta la misma operación. Ante insuficiencia se permite entrada explícita de reposición mientras la venta esté pendiente; no registrar entradas ficticias para ocultar discrepancias reales. Otros cambios de reglas requieren reconciliar la venta.

Un comando manual incierto se conserva en stock-pendiente.json: Reintentar usa el mismo UUID. Cancelar no aplicado verifica transaccionalmente que el comando no se haya confirmado y registra la cancelación; si ya tuvo efecto, únicamente reconciliar mediante reintento. No borrar journals.

Jornada ficticia: vincular/inicializar Inventario → abrir Corte usando la misma etiqueta local → Ventas/F12/pago → consultar stock/Reportes/IVA → cerrar Corte. Venta sin origen antes de vincular permanece legada y nunca se descuenta retroactivamente.

Pruebas desde raíz: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa06\Scripts\Probar.ps1`. Nuevos builds/perfiles aislados, sin reemplazar entrega. Backup API y restauración a perfil nuevo conservan inventario; no escribir una base 0.6 con binarios anteriores.

720 comprobaciones principales PASS/exit 0 en la suite de entrega. Informe: Documentacion/ALFA06_ENTREGA_Y_PRUEBAS.md. Solo laboratorio, no apto para producción ni ventas reales. Configuración corresponde a ALFA 0.7, no a este incremento.
