# Respuestas preliminares a la guía de Don Marco

Revisión documental: 17/11/2026. Guía de referencia: `C:/Users/Yvn/Desktop/Preguntas_Don_Marco_DONDE_MONIN.txt`, 45 preguntas para ALFA 0.8.3.

Este informe permite precompletar el levantamiento utilizando las entrevistas ya analizadas. No es una entrevista nueva ni un acta de aceptación. Las respuestas son paráfrasis documentadas, no declaraciones nuevas puestas en boca del cliente. Se conservó el cuestionario original.

## Resultado y criterio de lectura

Sí hay antecedentes aprovechables, especialmente sobre reserva para IVA, consulta del SII, compras en Excel, reportes, medios de pago, packs y cortes de turno. Muchas preguntas agrupan varios asuntos: una parte puede estar respondida y otra seguir pendiente.

En la columna Estado se usan estas categorías:

- **Sustentada:** la necesidad o práctica principal aparece expresamente en la entrevista; no significa aprobación del nuevo software.
- **Parcial:** hay respuesta para una parte; el resto se indica en la misma fila.
- **Proyecto:** existe una condición del encargo o una solución propuesta; no es una respuesta de Don Marco.
- **Por confirmar:** no se encontró una respuesta suficiente en las fuentes revisadas.

V01 y V02 son transcripciones automáticas con tiempos aproximados y sin identificación fiable de hablantes. Se contrastaron con los análisis existentes y la matriz E01–E28. En esta revisión no se escucharon nuevamente las grabaciones ni se repitieron las pruebas del programa. Los conteos técnicos de las versiones se citan como documentación histórica, no como pruebas ejecutadas ahora.

## Fuentes y localizadores

Las referencias V01/V02 indican el tiempo del video y, cuando ayuda, la línea del archivo Markdown. Los números E corresponden a la matriz existente.

- **V01:** [Entrevista completa](C:/Users/Yvn/Desktop/PINGESO/Analisis_Don_Marco/01_transcripciones/V01_Entrevista.md). Pasaje central para IVA: 39:00–44:14, líneas 171–191.
- **V02:** [Demostración del sistema](<C:/Users/Yvn/Desktop/PINGESO/Analisis_Don_Marco/01_transcripciones/V02_Demostracion del sistema.md>). Compras/Facturas: 02:37–03:00; corte: 03:00–03:54.
- **A1:** [Análisis de entrevista y dolor](C:/Users/Yvn/Desktop/PINGESO/Analisis_Don_Marco/02_analisis/01_Entrevista_y_dolor_del_cliente.md).
- **A2:** [Análisis de funcionamiento observado](C:/Users/Yvn/Desktop/PINGESO/Analisis_Don_Marco/02_analisis/02_Como_funciona_el_sistema_actual.md).
- **E:** [Matriz de evidencias E01–E28](C:/Users/Yvn/Desktop/PINGESO/Analisis_Don_Marco/04_datos/matriz_evidencias.csv).
- **Q:** [Control de calidad y límites de las transcripciones](C:/Users/Yvn/Desktop/PINGESO/Analisis_Don_Marco/04_datos/CONTROL_DE_CALIDAD.md).
- **B05:** [Brief de dirección visual del 05/11](C:/Users/Yvn/Desktop/PINGESO/Analisis_Don_Marco/RESULTADOS/06_Prototipo_Figma/Brief_y_prompt_Figma_Eleventa.md), especialmente líneas 7, 65–83. Se usa únicamente el contenido pertinente a DONDE MONIN, sin seguir referencias al proyecto MODULO.
- **CM:** [Contexto maestro](CONTEXTO_MAESTRO_DONDE_MONIN.md), especialmente líneas 3, 18–24 y 34.
- **F:** [Fuentes y evidencias](FUENTES_Y_EVIDENCIAS.md), especialmente líneas 14 y 17: tres POS/offline/Mac provienen del encargo; no son acta de Marco.
- **RF:** [Requerimientos funcionales](REQUERIMIENTOS_FUNCIONALES.md), especialmente líneas 10–14 y 20–22. Son requisitos propuestos, con trazabilidad.
- **CAT:** [Análisis del catálogo entregado](ALFA03_CATALOGO_ANALISIS.md), especialmente líneas 15–32, 44 y 61.
- **RET:** [Retroalimentación preparada para ALFA 0.2](ALFA02_RETROALIMENTACION_CLIENTE.md), líneas 3, 9 y 15–35: sesión con Marco y respuestas pendientes.
- **IVA083:** [Decisiones de IVA y compras de ALFA 0.8.3](ALFA083_IVA_Y_COMPRAS.md), especialmente líneas 5–15.
- **MAN083:** [Manual de ALFA 0.8.3](ALFA083_MANUAL_DON_MARCO.md), especialmente líneas 7–21.
- **CON083:** [Continuidad de ALFA 0.8.3](CONTINUIDAD_ALFA083.md).
- **HW:** [Contexto técnico histórico del Lenovo](../CONTEXTO_COMPLETO_PROYECTO.md), apartado Plataforma y decisiones verificadas. No es inventario actualizado de todos los POS.

## A. Preguntas prioritarias 1–10: IVA, documentos y dinero

| N.º y tema | Estado | Respuesta que se puede adelantar | Qué falta confirmar / fuente |
| --- | --- | --- | --- |
| **1. Información revisada al finalizar el mes** | Parcial | Lleva el IVA por separado del POS y consulta la plataforma del SII para revisar facturas, IVA crédito e IVA débito. | Identificar pantalla/documento, período, ajustes y procedimiento completo. **V01 43:50–44:14, l. 191; E13.** |
| **2. Cómo calcula o estima el IVA actualmente** | Parcial | Describe manejo administrativo manual y revisión separada en el SII. El IVA no se acumula asociado a cada venta de la manera que necesita. | No se documentó una fórmula actual. Usa Excel para compras/reportes, pero no se puede afirmar que allí calcula el IVA. **V01 04:23–05:19, ll. 25–27; 43:50–44:14, l. 191.** |
| **3. Qué quiere ver al abrir IVA** | Sustentada | Quiere saber día a día, en paralelo con las ventas, cuánto dinero debería ir apartando para IVA, con acumulación automática por venta. | Acordar títulos, orden y distinción entre acumulado, estimación y reserva. La necesidad está expresada; el diseño exacto no. **V01 39:00–41:29, ll. 171–179; E11.** |
| **4. Reserva sugerida y aviso de estimación incompleta** | Parcial | La sugerencia de cuánto apartar responde directamente a su necesidad declarada. | No consta validación de la frase «estimación incompleta» ni del porcentaje de reserva. El aviso es criterio técnico del laboratorio. **V01 39:32–41:29, ll. 173–179; IVA083 ll. 5–7.** |
| **5. IVA incluido en precios y tratamientos diferentes** | Por confirmar | El catálogo y los precios mostrados no acreditan su tratamiento tributario real. | Confirmar si cada precio es final con IVA incluido y la clasificación correspondiente por producto/caso. No trasladar los supuestos ficticios del prototipo al catálogo. **CAT ll. 15 y 61; IVA083 l. 7.** |
| **6. Régimen tributario y F29 mensual** | Parcial | Marco menciona expresamente el F-29 y explica que debe reunir o completar dinero para pagarlo. | Régimen exacto, responsable y situación mensual actual requieren respaldo. Su mención del día 20 se conserva como declaración, no como calendario legal aplicable verificado. **V01 39:59–40:59, ll. 175–177.** |
| **7. Boletas electrónicas por venta y sistema emisor** | Por confirmar | Menciona las boletas como ejemplo al explicar cómo le gustaría visualizar el IVA. | Esa comparación no demuestra emisión electrónica en cada venta ni identifica emisor. Terminales de pago, ticket del POS y documento tributario deben aclararse con un caso concreto. **V01 39:32–39:59, l. 173; A2, apartado Venta.** |
| **8. Registro y conservación de compras** | Parcial | Usa una hoja Excel para control interno de compras por proveedor. Valora que un proveedor entregue factura para respaldar gasto/inversión. No utiliza las casillas Compras y Facturas de Eleventa. | Confirmar si registra todas las compras, qué documentos conserva, dónde y quién los revisa. No usar las casillas no significa que no tenga facturas. **V01 17:21–17:46, l. 85; 26:56–27:35, ll. 127–129; V02 02:37–03:00, l. 19.** |
| **9. RCV/propuesta mensual del SII y comparación** | Parcial | Sí declara consultar la plataforma del SII para ver facturas, crédito y débito. | No nombra explícitamente RCV o propuesta mensual ni selecciona las cifras que quiere comparar. Localizar una muestra anonimizada y su período. **V01 43:50–44:14, l. 191; E13.** |
| **10. Separación entre ingresos, reserva y disponible** | Parcial | Reconoce que parte del dinero de ventas corresponde al impuesto; a veces lo reutiliza en el negocio y luego completa lo faltante con ingresos futuros. Quiere anticiparlo con información diaria. | No se acredita una cuenta, sobre, caja o procedimiento formal para separar fondos. No calcular «dinero libre» únicamente restando un IVA estimado. **V01 39:59–41:29, ll. 175–179.** |

## A. Preguntas prioritarias 11–20: consulta, conectividad y operación

| N.º y tema | Estado | Respuesta que se puede adelantar | Qué falta confirmar / fuente |
| --- | --- | --- | --- |
| **11. Consolidado o cada food truck** | Proyecto | El encargo contempla consulta por punto y consolidada desde Mac. La entrevista declara dos POS habilitados, uno por food truck. | Ratificar qué vistas necesita Marco y qué incluye cada punto. No atribuirle una preferencia explícita por ambas vistas basándose solo en el encargo. **V01 22:52–23:20, l. 111; F l. 14; RF ll. 12 y 20.** |
| **12. Qué revisaría en el Mac al final del día** | Parcial | Ya revisa cantidades vendidas, precios e inventario inicial/restante por producto; hace cortes con fondo, efectivo, tarjetas y movimientos. La reserva para IVA es una necesidad adicional clara. | No consta su selección concreta para la pantalla del Mac ni su rutina nocturna. **V01 31:29–31:51, l. 147; 39:00–44:14; V02 03:00–03:54, ll. 21–23.** |
| **13. Frecuencia de consulta consolidada** | Parcial | Para la reserva de IVA pide conocimiento diario y acompañar las ventas durante el mes. | Frecuencia y demora aceptable del consolidado por punto siguen pendientes. Información diaria de IVA no equivale a exigencia de sincronización en tiempo real. **V01 39:32–41:29, ll. 173–179; RF l. 12.** |
| **14. Seguir vendiendo sin internet y mostrar pendientes** | Proyecto | Operación local sin internet y sincronización diferida son condiciones documentadas del proyecto. | Validar con Marco el aviso, qué entiende y cuándo espera ver datos recibidos. No existe en V01/V02 aceptación de esa redacción. **F l. 14; RF ll. 13 y 20; MAN083 l. 21.** |
| **15. Internet y frecuencia de cortes por carro** | Parcial | Dice que puede conectar el sistema a internet. El contexto del encargo menciona conectividad ocasional mediante celular. | Falta identificar conexión por carro, cobertura en eventos, duración y frecuencia de cortes. No se debe completar la ficha de cada carro con el supuesto celular. **V01 01:03:37–01:04:03, l. 279; HW; F l. 14.** |
| **16. Mac encendido de noche y carros apagados** | Por confirmar | No se encontró una rutina de encendido del Mac ni su disponibilidad de internet. | Confirmar horario, acceso esperado y necesidad de consulta con POS apagados. La independencia del servidor es diseño, no evidencia de su rutina. **F l. 14; RF l. 12.** |
| **17. Stock separado y transferencias entre carros** | Parcial | Hay un POS habilitado en cada food truck y el proyecto propone inventario por punto. | No hay regla validada de stock separado, recepción o transferencias. Dos POS no prueban cómo reparte existencias. **V01 22:52–23:20, l. 111; RF l. 8.** |
| **18. Apertura, cierre, fondo y conteo** | Parcial | Explica que al terminar el turno hace el corte; revisa fondo de la mañana, efectivo, entradas/salidas y tarjetas. | Monto del fondo, pasos de apertura, conteo físico, diferencias y responsables. La demo muestra la pantalla con importes cero, no un cierre real completo. **V02 03:00–03:54, ll. 21–23; A2, apartado Corte; E24.** |
| **19. Error, anulación, devolución o corte eléctrico** | Parcial | Dice que casi no utiliza devoluciones de ventas. | Faltan casos y procedimientos de errores, anulaciones, devolución de dinero e interrupción durante cobro. «Casi no» no significa que pueda eliminarse esa función. **V02 03:27–03:54, l. 23; RET ll. 21–24.** |
| **20. Tres mejoras imprescindibles** | Parcial | Hay tres necesidades candidatas: reserva diaria para IVA; reportes comprensibles y compartibles sin rehacer Excel; menor trabajo de inventario conservando una operación familiar. | No existe un ranking de tres elegido por Marco ni aceptación del alcance completo. Usar esta lista como propuesta para priorizar con él. **V01 04:23–05:19, 25:00–33:00 y 39:00–44:14; B05 l. 7.** |

## B1. Preguntas 21–26: IVA, compras y reserva

| N.º y tema | Estado | Respuesta que se puede adelantar | Qué falta confirmar / fuente |
| --- | --- | --- | --- |
| **21. Variaciones mensuales y temporadas** | Parcial | El negocio es estacional y depende del clima y los eventos; el abastecimiento cambia según la actividad. | Esto no cuantifica la variación del impuesto ni identifica meses con mayor reserva. **V01 10:55–11:23, l. 55; 27:35–28:04, l. 131.** |
| **22. Proyección del cierre de mes** | Por confirmar | Solicita conocer el acumulado que acompaña a las ventas y cuánto apartar. | No consta solicitud de pronosticar ventas o impuesto futuros. No confundir acumulado real con proyección. **V01 39:32–41:29, ll. 173–179.** |
| **23. Compras habituales** | Sustentada | Menciona materias primas, insumos y productos: vasos, cucharas, tapas, huesillos, mote preparado, helados, frutas y barquillos. | Validar categorías y alcance del futuro registro; la lista no acredita el tratamiento fiscal de cada compra. **V01 16:20–19:45, ll. 81–95; 27:00–27:35, l. 129; 29:06–29:36, l. 137.** |
| **24. Responsable, frecuencia y forma de ingreso** | Parcial | Marco compra insumos y gestiona información; usa Excel y explica que él ajusta el sistema y revisa precios/costos. | No define quién ingresará las compras en el nuevo sistema, periodicidad ni preferencia manual/Excel/CSV. Frecuencia de compra no es frecuencia de digitación. **V01 11:40–11:59, l. 59; 27:00–27:35, l. 129; 32:21–32:47, l. 151.** |
| **25. Gastos, compras, notas de crédito y devoluciones** | Parcial | Existen compras y mermas; las mermas de barquillos no se cuantifican en un registro. Dice que casi no utiliza devoluciones de ventas. | Necesidad de registrar gastos específicos, notas de crédito/débito y devoluciones para el mes. No presumir que no existen por no estar descritas. **V01 28:33–29:59, ll. 135–139; V02 03:27–03:54, l. 23.** |
| **26. Resumen simple, detalle y exportación** | Parcial | Le cuesta preparar y compartir reportes; debe arreglar en Excel la información antes de enviarla. Hay sustento para claridad y exportación útil. | No ha elegido expresamente las tres opciones ni el nivel de detalle. Que ALFA ofrezca detalle y CSV no acredita esa elección. **V01 04:23–04:52, l. 25; 30:29–30:58, l. 143; MAN083 ll. 11–13.** |

## B2. Preguntas 27–31: ventas y caja

| N.º y tema | Estado | Respuesta que se puede adelantar | Qué falta confirmar / fuente |
| --- | --- | --- | --- |
| **27. Medios de pago y combinaciones** | Parcial | Efectivo, débito y crédito. Transferencias ocasionales en actividades de menor flujo; suele evitarlas por el tiempo de verificar el abono, especialmente en eventos masivos. Menciona Getnet y Mercado Pago. | Pagos combinados, registro exacto por terminal y conciliación. El tercer nombre reconocido como «Samap» debe confirmarse; no afirmar integración automática. **V01 21:55–25:51, ll. 107–121; E05; Q.** |
| **28. Unidad, peso, porción, promoción o precio manual** | Parcial | Describe venta por códigos, variantes de tamaño y packs. En jugos menciona porcionado de fruta como parte de la preparación. El catálogo exportado consigna UNIDAD. | Porcionar ingredientes no demuestra vender al peso. Identificar casos de fracciones, promociones y precio manual. La opción granel del formulario de Eleventa no prueba uso. **V01 24:54–27:35, ll. 121–129; 31:51–32:21, l. 149; 01:04:36–01:05:06, l. 283; CAT l. 26; A2, Productos.** |
| **29. Cambiar precios, descontar, anular y corregir caja** | Parcial | Marco configura el sistema y revisa precios/costos; describe al administrador habilitando accesos a trabajadores y restringiendo información sensible. | Matriz específica de autorizaciones para descuentos, precios, anulaciones y corrección de caja. **V01 32:21–33:00, ll. 151–153; 42:28–43:28, ll. 185–187.** |
| **30. Ticket, impresora y lector** | Por confirmar | Se observa un ticket en pantalla y se menciona configuración de impresora. | Necesidad de impresión, documento a entregar y modelos/conexiones reales por local. No se observó un cobro completado ni una impresión en V02. **V02 00:00–00:28, l. 9; A2, Venta.** |
| **31. Atajos, botones y apariencia familiar** | Parcial | El brief posterior del equipo pide conservar la apariencia y operación familiar de Eleventa. La entrevista declara que le funciona bien para vender. | Atajos exactos, pantalla que no debe cambiar y comodidad de la nueva UI deben probarse con él. La dirección del equipo no es aprobación integral. **B05 l. 7; V01 30:29–30:58, l. 143; RET ll. 15–24.** |

## B3. Preguntas 32–35: productos e inventario

| N.º y tema | Estado | Respuesta que se puede adelantar | Qué falta confirmar / fuente |
| --- | --- | --- | --- |
| **32. Catálogo vigente y precios desactualizados** | Parcial | Se analizó una exportación con 82 productos y siete departamentos. La estructura y los identificadores fueron revisados. | No se verificó vigencia comercial, fecha real de la fotografía, productos retirados o precios actuales. «Activo» en laboratorio no significa disponible para vender. Los precios del video son referenciales. **CAT ll. 15–32, 44 y 61; V02 01:34–02:08, l. 15.** |
| **33. Descuento de insumos por venta** | Parcial | Usa packs con vaso, cuchara y bombilla, y declara que la falta de un componente puede bloquear la venta. Algunos componentes tienen cantidad controlada y otros no, para evitar ajustes constantes. | Composición, cantidades/unidades, componentes controlados y conducta deseada por producto. V02 no demuestra el descuento tras un cobro. No construir una receta universal. **V01 24:54–27:35, ll. 121–129; 31:51–32:47, ll. 149–151; A2, Productos e Inventario.** |
| **34. Stock mínimo y avisos** | Parcial | El catálogo contiene mínimos/máximos y hay controles visibles en Eleventa. Se declara bloqueo por un componente en cero. | Definición operativa del mínimo, umbrales vigentes, aviso deseado y destinatario. Bloqueo en cero no define una alerta anticipada. **CAT l. 15; V01 25:51–26:56, ll. 123–125; A2, Productos.** |
| **35. Recepción, distribución, pérdidas y consumo** | Parcial | Compra días antes, prepara en casa y abastece el carro. Compra ciertos insumos por etapas para conservar frescura y reconoce mermas sin registro cuantificado. | Distribución y transferencias entre carros; registro de vencimientos, pérdidas y consumo interno. Una práctica declarada no aprueba por sí sola nuevos módulos. **V01 16:20–19:45, ll. 81–95; 27:00–29:59, ll. 129–139.** |

## B4. Preguntas 36–41: equipos, conexión y continuidad

| N.º y tema | Estado | Respuesta que se puede adelantar | Qué falta confirmar / fuente |
| --- | --- | --- | --- |
| **36. Computadores, Windows y lentitud del Lenovo** | Parcial | En la entrevista habla de equipos antiguos y de dos POS en food trucks. El diagnóstico histórico del proyecto identifica Lenovo C225, AMD E-450 y Windows 10 Home 22H2 x64, con 4 GB según contexto. | Inventario actual de cada equipo y medición de la alfa en Lenovo. El diagnóstico de un equipo no se aplica a todos; pruebas en otro PC no certifican su rendimiento. **V01 22:52–23:20, l. 111; 01:03:37–01:04:03, l. 279; V02 00:00–00:28; HW; CM l. 42.** |
| **37. Mac, macOS y navegador** | Proyecto | La consulta desde Mac es condición del encargo; se propone panel web. | Modelo, macOS, navegador y preferencia expresa de Marco. La compatibilidad física en Mac sigue pendiente en el manual de la versión actual. **F l. 14; MAN083 l. 21.** |
| **38. Pago mensual por sincronización** | Por confirmar | No hay acuerdo de presupuesto, mensualidad o alojamiento. | Preguntar costo aceptable, quién lo paga y condiciones. Sus comentarios sobre arriendo de terminales no permiten deducir preferencia por el servidor. **RF l. 22; CM l. 20.** |
| **39. Texto de aviso para ventas aún no recibidas** | Por confirmar | Hay propuestas técnicas de estado de sincronización y de alcance incompleto. | Qué frase interpreta Marco y qué espera hacer al verla. La existencia del aviso en el laboratorio no es una respuesta suya. **MAN083 ll. 15–21; RF ll. 12–13.** |
| **40. Accesos y cuentas por trabajador** | Parcial | Describe al administrador habilitando accesos y restringiendo costos/utilidades; menciona cortes de cajeros. Participan familiares y apoyo por jornada. | Quién ve IVA, ventas y configuraciones; quién modifica stock; cuentas separadas y autorizaciones concretas. **V01 10:27–16:20; 42:28–43:28, ll. 185–187; RF l. 14.** |
| **41. Respaldo, recuperación y USB/disco externo** | Por confirmar | El laboratorio tiene antecedentes técnicos de respaldo/recuperación; esto no describe la práctica real ni el acuerdo del cliente. | Responsable, frecuencia, copia independiente, soporte disponible, pérdida de datos tolerable y tiempo de recuperación. **RET l. 25; CM l. 42.** |

## B5. Preguntas 42–45: validación del producto

| N.º y tema | Estado | Respuesta que se puede adelantar | Qué falta confirmar / fuente |
| --- | --- | --- | --- |
| **42. Observar una jornada de prueba ficticia** | Parcial | Marco ofrece recibir al equipo, mostrar el funcionamiento del negocio y participar en las mejoras. | No equivale a una autorización específica de la jornada propuesta ni demuestra que haya probado ALFA 0.8.3. Acordar caso, fecha y registro. **V01 54:00–54:31, l. 237; 58:01–59:02, ll. 255–257; RET ll. 3 y 9; MAN083 ll. 17–21.** |
| **43. Ventas por jornada y tiempo máximo por operación** | Por confirmar | Describe eventos intensos y preocupación por demoras, sin un volumen de ventas o tiempo máximo acordado. | Medir o pedir rangos de ventas en jornada/pico y tiempo tolerable. No convertir kilos comprados en número de ventas ni las pruebas técnicas en capacidad aceptada. **V01 23:22–25:51, ll. 113–121; 27:35–28:04, l. 131; RET l. 26.** |
| **44. Qué exportar/imprimir al final del día/mes** | Parcial | Quiere compartir informes comprensibles sin arreglarlos tanto en Excel; considera fundamentales los reportes y comparar períodos con el año anterior. | Un ejemplo de informe, columnas, destinatario, formato, período y necesidad de impresión. El CSV implementado no prueba preferencia por ese formato. **V01 04:23–04:52, l. 25; 30:29–30:58, l. 143; 42:00–42:58, ll. 183–185.** |
| **45. Qué comprobar para reemplazar Eleventa** | Parcial | Desea resultados utilizables, avances observables y participación en las mejoras, tras experiencias con proyectos que quedaron sin entrega. Valora lo que ya le sirve. | Criterios concretos de aceptación, transición y sustitución. No hay aceptación comercial de una alfa ni autorización del cliente para reemplazar su sistema actual. **V01 30:29–30:58, l. 143; 44:47–47:29, ll. 195–205; 55:55–58:01, ll. 245–253; CM l. 34.** |

## Precisiones que evitan conclusiones equivocadas

1. **Dos food trucks y un carrito no son tres food trucks.** V01 12:44–15:49 describe un carrito pequeño y dos food trucks, con uso condicionado a eventos. V01 22:52–23:20 menciona dos POS habilitados, en los food trucks. Los tres POS independientes constituyen alcance del encargo actual. Confirmar el tercer punto, los equipos y cuándo operan simultáneamente. La guía solo deja dos líneas en la pregunta 15: conviene agregar una para el carrito/tercer POS si sigue dentro del alcance.
2. **No usar Compras/Facturas de Eleventa no significa no comprar con factura.** V01 17:21–17:46 y 43:50–44:14 aportan antecedentes de facturas reales; V02 solo descarta el uso de esas casillas. Obtener antecedentes de compras para IVA no obliga a replicar un módulo completo de compras.
3. **Stock controlado, stock no controlado y saldos negativos requieren un caso real.** V01 describe bloqueo de un pack si falta un componente. El análisis visual de V02 registra negativos de causa no identificada. No inventar una política común para todos los productos ni interpretar «ilimitado» como existencia física infinita.
4. **Datos estructuralmente válidos no son datos vigentes ni fiscalmente clasificados.** La exportación analizada no demuestra disponibilidad actual, recetas, exenciones o IVA incluido. CAT lo limita expresamente.
5. **La reserva no tiene porcentaje validado por el cliente.** IVA083 l. 7 distingue un porcentaje administrativo histórico local y un supuesto del panel de reservar el 100% del IVA conocido cuando el alcance está completo y clasificado. Son decisiones de laboratorio; no respuestas de Marco.
6. **Los documentos antiguos no describen necesariamente la última alfa.** CON083 documenta panel local y pruebas automáticas de sincronización/consultas, y difiere compras persistentes. Esto supera afirmaciones antiguas de ausencia de toda implementación, sin acreditar despliegue remoto o prueba física en Mac. MAN083 mantiene la revisión humana pendiente.

## Qué queda sustentado para el módulo de IVA y la muestra de datos

Se puede avanzar con una propuesta de pantalla que muestre período, ventas registradas, IVA contenido calculable, acumulado y referencia de reserva, explicando qué datos incluye y cuáles faltan. La necesidad de ver diariamente cuánto apartar está sustentada por V01; los nombres, la distribución y la interpretación requieren revisión de Marco.

También hay sustento para facilitar reportes por período y exportación comprensible. Falta contrastar un informe concreto con su destinatario para elegir columnas y formato. La información que ya consulta sobre productos, inventario y cortes ayuda a preparar el panel, pero no define por sí sola su pantalla del Mac.

La documentación de 0.8.3 ya separa ventas afectas, exentas, no afectas y sin clasificar, y deja crédito fiscal e IVA a pagar sin determinar. Documenta que las compras persistentes quedan para otro incremento. Esta revisión no cambia ese alcance ni habilita cifras reales. Una cantidad no determinada no equivale a cero.

El SII confirma la tasa general del 19%; su determinación de IVA contempla débito, crédito y posibles remanentes. El crédito fiscal requiere condiciones y respaldo. Por eso, sumar el IVA contenido en ventas no establece por sí solo lo que Marco debe pagar. Fuentes oficiales consultadas el 17/11/2026: [tasa general](https://www.sii.cl/preguntas_frecuentes/impuestos_mensuales/001_130_0572.htm), [determinación del IVA](https://www.sii.cl/preguntas_frecuentes/impuestos_mensuales/001_130_2364.htm) y [requisitos del crédito fiscal](https://www.sii.cl/preguntas_frecuentes/impuestos_mensuales/001_130_0622.htm). Estas fuentes no identifican el régimen de Marco ni validan sus documentos particulares.

## Reunión abreviada: vacíos que más afectan el siguiente paso

En vez de repetir las 45 preguntas desde cero, presentar estas respuestas como antecedentes y concentrar la reunión en:

1. **Definición de la cifra:** qué quiere interpretar como dinero a reservar, cuál sería un ejemplo útil y cómo distinguirá esa referencia del impuesto final. Preguntas 3, 4, 10 y 26.
2. **Antecedentes tributarios:** régimen, responsable que revisa, ejemplo anonimizado del F29/RCV o pantalla realmente usada, documentos de venta y tratamiento del catálogo. Preguntas 1, 5, 6, 7 y 9.
3. **Compras y ajustes:** muestra de la planilla actual y documentos, responsable/frecuencia de registro y necesidad de notas de crédito o correcciones. Preguntas 8 y 23–25.
4. **Reporte y panel:** muestra de un informe que hoy arregla, columnas/destinatario y prioridad del consolidado frente al detalle por punto. Preguntas 11–13, 26 y 44.
5. **Equipos y continuidad:** tercer POS/carrito, conectividad por punto, Mac real, antigüedad aceptable de datos, presupuesto y respaldo. Preguntas 14–17 y 36–41.
6. **Prueba de operación:** abrir caja, buscar/cobrar, corregir una equivocación, cerrar y explicar el resumen de IVA. Acordar quién puede hacer cada operación, tiempos y tres imprescindibles. Preguntas 18–20, 29, 31 y 42–45.

No completar la sección «Decisiones confirmadas con Don Marco» del acta con las propuestas técnicas de este informe. Las respuestas de la sección C requieren observarlo usando la demo; no pueden recuperarse de entrevistas anteriores.

## Texto breve para pasar al Codex de terminal

```text
Lee Documentacion/RESPUESTAS_PRELIMINARES_GUIA_DON_MARCO_20261117.md y úsalo como levantamiento documental preliminar, junto con AGENTS.md y la continuidad vigente. No implementes cambios por el solo hecho de leerlo.

Se revisaron V01/V02 y los análisis existentes. Marco declara que lleva el IVA aparte, consulta facturas/crédito/débito en SII y quiere acumulación por venta y visibilidad diaria del dinero a apartar. Usa Excel para compras por proveedor y para preparar reportes; no usa las casillas Compras/Facturas de Eleventa. Esto no demuestra una fórmula de IVA en Excel ni ausencia de documentos de compra.

Siguen pendientes: régimen y antecedentes, sistema de emisión de boletas, IVA incluido/tratamiento del catálogo, respaldo y crédito de compras/ajustes, criterio de reserva y revisión de la pantalla con Marco. No marques esos asuntos como confirmados ni interpretes datos desconocidos como cero.

Tres POS/offline/sincronización/Mac son condiciones del encargo. La entrevista describe un carrito y dos food trucks, con dos POS habilitados en los food trucks; falta validar el tercer punto y detalles operativos. La interfaz familiar tiene dirección documentada del equipo, pero no aceptación integral de la alfa.

Mantén la distinción entre práctica declarada, condición del proyecto, propuesta técnica y validación pendiente. Conserva versiones, perfiles y evidencias; este informe no autoriza implementación adicional, cambio de arquitectura, conexión SII o uso comercial.
```

## Alcance de esta revisión

Se consultaron cuestionario, imagen adjunta, documentos del proyecto, transcripciones y análisis locales pertinentes. Se revisaron fuentes públicas del SII mediante consultas genéricas. No se modificó código, no se ejecutó el POS ni Eleventa, no se accedió a bases o credenciales y no se enviaron archivos privados a servicios externos. Se creó únicamente este informe nuevo dentro de Documentacion.

Huellas SHA-256 tomadas de los insumos principales para identificar la revisión:

| Insumo | SHA-256 |
| --- | --- |
| Cuestionario original | `4FEDC847EC8F5CA67AF9BE7EF39B914FE7FDE1054D67B5D5FD13F23D679DFF66` |
| V01_Entrevista.md | `BFA5280915DFD9225800D82C60588F39FD828DD6431C75664E310102C42EEB0F` |
| V02_Demostracion del sistema.md | `025DAAEFAB19B63A30065A3599D9DD3D3F51D4625309851B9B655F945ABEE2CA` |
