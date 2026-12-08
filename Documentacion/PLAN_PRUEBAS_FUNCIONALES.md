# Plan de pruebas funcionales de Eleventa — NO EJECUTADO

Este plan complementa PruebasEleventa/CASOS_PRUEBA.md (EL10–EL18); no cambia sus resultados ni autoriza ejecutarlos. Todas las pruebas estan NO EJECUTADAS / NO VERIFICADAS. No modificar la instalacion comercial, su configuracion, bases, productos, stock o caja. No crear otro inspector.

## Condiciones previas obligatorias

1. Obtener autorizacion expresa para preparar y usar un entorno independiente de prueba suministrado o permitido por el proveedor/licencia, en equipo/VM dedicado autorizado. No instalar, clonar, activar, conectar o configurar por iniciativa propia. No copiar bases, catalogo, clientes, credenciales, licencias, DLL o ejecutables de la instalacion real para construir el entorno.
2. Verificar con el operador que la instalacion/almacenamiento de laboratorio es independiente y contiene solo datos ficticios. Registrar identidad del entorno y build mediante mecanismos permitidos. La ruta comercial permitida del inspector actual no se modifica para apuntar a laboratorio; si no es compatible, documentar el limite y usar observacion manual segura, sin otro inspector o bypass.
3. El entorno debe estar preparado para no emitir documentos tributarios, cobrar en terminales/bancos, enviar correos o sincronizar con servicios/cuentas reales. Si no se puede garantizar previamente sin tocar la instalacion real, BLOQUEADO. No desactivar firewall, UAC, antivirus o politicas para lograrlo.
4. Tener un punto inicial ficticio y procedimiento de restauracion propio del laboratorio, autorizado y previamente comprobado; no respaldar/restaurar la instalacion comercial. No probar perdida de energia, corrupcion, ataques, datos masivos o acciones destructivas. No se prepara ni ejecuta restauracion en esta fase.
5. Operador humano ejecutara cada caso individual autorizado; el inspector existente sigue siendo solo lectura, sin automatizar clics/teclas/valores. Elegir antes un caso y su resultado esperado, registrar datos/efectos y comparar despues. Parar ante indicios de entorno real o solicitud de conexion/licencia/tributacion.

## Datos ficticios propuestos

SKU TEST-A: precio bruto de laboratorio 1190, stock inicial 10; TEST-B: precio bruto 2380, stock inicial 8; TEST-K: pack hipotetico de 1 TEST-A + 1 TEST-C, composicion por validar. TEST-C: componente ficticio con control opcional. Departamento TEST-DEP. Usuarios vendedor/administrador de laboratorio sin credenciales reales. Fondo simulado 10000; entrada 1000 y salida 500, solo en laboratorio autorizado.

Estos datos no son catalogo inicial de Marco ni configuracion observada de Eleventa. Impuestos, moneda, unidades y redondeo se anotan tal como esten autorizados en el entorno, sin cambiar la configuracion comercial. Los numeros siguientes son oraculos aritmeticos de caso, no reglas tributarias ni resultados PASS de Eleventa.

## Casos a ejecutar posteriormente y por separado

| ID / antecedente | Precondicion y acciones humanas previstas solo en laboratorio | Resultado esperado propuesto / evidencia necesaria | Estado |
|---|---|---|---|
| PF01 / EL12 Alta | Crear TEST-A con codigo unico y campos ficticios en laboratorio autorizado | Registro visible tras guardar y reabrir; campos/obligatorios y stock inicial coherentes; anotar nombres reales de controles sin inferirlos | NO EJECUTADO |
| PF02 / EL12 Modificacion | Cambiar precio ficticio de TEST-A a 1300, revisar y restaurar solo fixture autorizado antes del resto | Persistencia del cambio; ventas anteriores conservan su precio si esa es la regla observada. No darla por garantizada; registrar discrepancia | NO EJECUTADO |
| PF03 / EL12 Duplicado | Intentar segundo TEST-A y omitir un obligatorio identificado | Registrar si rechaza o como resuelve; texto exacto de mensaje en entorno ficticio, sin duplicacion/alteracion inesperada | NO EJECUTADO |
| PF04 / EL10 Totales | Ticket ficticio: 2 TEST-A a 1190 + 1 TEST-B a 2380 | Subtotal bruto aritmetico 4760, antes de descuentos/recargos segun escenario; verificar cantidad, precio, redondeo y total mostrado | NO EJECUTADO |
| PF05 / EL10 Cantidad/quitar | Cambiar cantidad y quitar una linea sin confirmar venta; caso independiente del PF04 | Total se recalcula segun lineas restantes; registrar si reservar ticket afecta existencias; no asumir atomicidad | NO EJECUTADO |
| PF06 / EL10 Descuento | Solo si el laboratorio tiene funcion autorizada, aplicar 10% al ticket de 4760; luego caso separado por linea | Si descuento global sobre ese bruto: 476 y total 4284. Registrar alcance real, redondeo, permisos y si la funcion no existe; no inventarla o activarla en real | NO EJECUTADO |
| PF07 / EL11 Registro de venta | Ticket ficticio PF04, pago manual simulado sin terminal; recibido 5000 | Total caso 4760 y vuelto aritmetico 240; venta interna registrada una vez y reflejada en historial/reportes/stock segun regla observada; no emitir documento tributario | NO EJECUTADO |
| PF08 / EL11 Insuficiente/cancelar | Pago simulado 4000 para total 4760; cancelar el dialogo y observar antes de nuevo intento | Registrar advertencia/rechazo o regla real; no considerar confirmada sin evidencia; no duplicar registro/efecto por reintento manual | NO EJECUTADO |
| PF09 / EL14 Movimiento | Inicial TEST-A=10; venta ficticia de 2; entrada +3; ajuste -1, cada subcaso identificado | Si todas las operaciones usan mismo producto/unidad y control activo: 10→8→11→10. Verificar movimiento, motivo, actor y saldo; no asumir negativos o signo de ajuste | NO EJECUTADO |
| PF10 / EL15 Pack | Fixture TEST-K y componentes; caso con stock suficiente y otro insuficiente separado | Registrar composicion consumida y si bloquea/permite negativo; contrastar control opcional, sin inventar maximos/minimos. Requiere definicion y autorizacion del caso | NO EJECUTADO |
| PF11 / EL18 Reportes | Solo operaciones ficticias identificadas; seleccionar periodo conocido y uno vacio sin cambiar reloj del equipo | Conciliar lineas/ventas vigentes por producto y pago; si fixture de una sola venta PF07, bruto caso 4760. Columnas/alcance reales registrados; exportar solo ficticio si autorizado por separado | NO EJECUTADO |
| PF12 / EL16 Caja simulada | Jornada de laboratorio: fondo 10000 + venta efectivo 4760 + entrada 1000 - salida 500, sin otras operaciones | Efectivo esperado del caso 15260; comparar fondo/ventas/movimientos/contado. Apertura/cierre simulado solo si autorizados en ese entorno; nunca caja real | NO EJECUTADO |
| PF13 / EL17 Permisos | Roles de laboratorio preparados previamente; intentar ajuste/descuento con vendedor y administrador | Contrastar autorizacion/denegacion y mensajes; no cambiar permisos de cuentas reales; sin lectura de secretos | NO EJECUTADO |
| PF14 / EL10–EL14 Errores | Casos separados de codigo inexistente, vacio, cantidad cero/negativa y decimal segun unidad | Observar limites y texto, sin inventar limites o exigir una regla no acordada. Sin cargas masivas o entradas destructivas. Anotar si acepta y efecto de cada caso | NO EJECUTADO |
| PF15 / EL18 Redondeo/impuestos | Solo si fixture/moneda/reglas de laboratorio conocidas, comparar cantidades y descuentos con distinta precision | Distinguir bruto/neto/impuesto y nivel de redondeo observado; no trasladar impuesto mexicano a Chile ni deducir reserva/impuesto final | NO EJECUTADO |

Cada fila amplia se divide en subcasos PFxx-a/b con fixture independiente antes de ejecutar. Un caso no comparte datos contaminados por PF02/PF09 u otra prueba salvo cadena explicitamente planificada. No cambiar fecha/hora de Windows para simular periodos: usar fixtures historicos suministrados por el entorno o documentar el limite.

## Registro y criterios de salida

Por subcaso: ID, autorizacion/entorno/build, fecha y operador, preestado ficticio, entradas, pasos manuales, esperado calculado antes, resultado observado, mensaje literal solo ficticio, efecto en venta/stock/caja/reporte y evidencia local revisada. Registrar PASS/FAIL/BLOQUEADO/NO_EJECUTADO solo despues de comprobar el resultado, sin atribuir PASS por exit code del inspector. Mantener archivos nuevos por ejecucion, sin sobrescribir los actuales.

Cerrar la etapa funcional prioritaria cuando una venta ficticia completa concilie ticket/total/stock/caja/reporte, reglas de descuento/errores esten descritas y Marco valide el comportamiento que quiere conservar/modificar. No hace falta aprobar Clientes/Compras/Facturas si estan fuera del incremento. La prueba de Eleventa describe referencia; la aceptacion del producto propio necesita sus propios criterios y pruebas.

## Pruebas propias futuras de DONDE MONIN, separadas de Eleventa

Conservar tres clientes locales independientes y datos ficticios por punto. Planificar posteriormente perdida/recuperacion de conectividad sin afectar servicios reales, UUID e idempotencia, reintentos y conflictos, ultima sincronizacion visible, reportes Mac con antiguedad y restauracion local independiente. Todavia no implementados ni autorizados para ejecucion aqui.

Para IVA diario propio: la demo usa tasa estimada 19% y 19/119 sobre bruto afecto con redondeo por venta; con bruto 4760 el contenido aritmetico seria 760 si todo fuese afecto a esa tasa. Es solo un caso de demo, no expectativa de Eleventa ni impuesto a pagar. Validar tasa/reglas/fuentes con responsable competente antes de produccion; no se establece criterio legal nuevo en este plan.

La siguiente decision es de alcance y entorno: confirmar Q01–Q12, criterios de reporte y reserva, packs/negativos/permisos y primer incremento. No instalar ni preparar el laboratorio automaticamente, no ejecutar estos casos y no empezar el POS definitivo en esta fase.