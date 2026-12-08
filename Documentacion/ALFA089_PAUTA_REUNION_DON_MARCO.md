# Pauta de reunión y levantamiento de respuestas — Don Marco (DONDE MONIN · ALFA 0.8.9)

- **Versión de referencia para demostración:** `Alfa089` (`Alfa089\Entrega\0.8.9-laboratorio`)
- **Fecha de preparación:** 25-11-2026
- **Propósito:** Reunir en un solo documento (1) todo lo que el equipo debe **explicar y mostrar** a Don Marco y (2) todas las **respuestas y decisiones concretas** que debemos rescatar para destrabar las siguientes iteraciones sin inventar reglas de negocio.
- **Reglas de la sesión:**
  - Usar **únicamente datos ficticios** de un laboratorio nuevo; no ingresar claves reales del SII, RUTs comerciales reales ni modificar Eleventa.
  - No presentar `ALFA 0.8.9` como lista para producción ni como cálculo legal de F29 (`IVA a pagar: NO DETERMINADO`).
  - Anotar las respuestas tal como las exprese Don Marco (evitar dar por aprobada una pantalla si él solo asiente sin explicarla con sus palabras).

---

## Parte 1 — Qué debemos MENCIONAR y MOSTRAR a Don Marco

### 1.1 Resumen claro de lo que ya funciona en laboratorio (`ALFA 0.8.9`)

Explicar en lenguaje directo (sin jerga técnica):

1. **Ventas sin Internet y cobro separado por medio de pago:**
   - El POS vende y guarda localmente en el computador aunque no haya Internet ni servidor encendido.
   - Permite registrar pagos en **Efectivo**, **Tarjeta Débito**, **Tarjeta Crédito** y **Transferencia** (y pagos combinados), calculando el vuelto solo sobre el efectivo.
   - Mantiene estética y navegación clásica cercana a Eleventa (`Ventas`, `Productos`, `Inventario`, `Corte`, `Reportes`, `IVA`, `Configuración`), sin agregar pestañas principales innecesarias (`Clientes`, `Compras`, `Facturas`).
2. **Corte de caja y persistencia:**
   - Apertura de turno con fondo inicial, entradas/salidas de efectivo con motivo, desglose Efectivo / Débito / Crédito / Transferencia, cierre con conteo físico y cálculo de diferencia.
   - Si se cierra y vuelve a abrir el programa (o se interrumpe un guardado), no pierde ni duplica ventas.
3. **Anulaciones con trazabilidad y mermas:**
   - Permite anular una venta (con permiso `ADMIN` y motivo obligatorio) **sin borrar el historial**: devuelve el stock descontado y registra salida compensatoria de caja si el turno sigue abierto.
   - Permite registrar **mermas** en Inventario (separadas de ventas, entradas, salidas y ajustes).
4. **Módulo IVA y compras de laboratorio (dentro de `IVA · F9`):**
   - Muestra en lenguaje sencillo: Total vendido, IVA estimado de ventas clasificadas, Ventas pendientes de clasificar (con hipótesis separada que nunca se suma al total), y **IVA aproximado a pagar: NO DETERMINADO** mientras falten reglas/respaldo.
   - Incluye registro local de **compras** (manual o importando CSV/XLSX) con revisión documental (`REGISTRADO` → `PENDIENTE`/`POTENCIAL`/`RECHAZADO`/`VALIDADO_CON_RESPALDO` o `ANULADO`), que además ya se sincronizan como respaldo referencial hacia la central.
5. **Reportes descargables y compartibles:**
   - En `Reportes` e `IVA` se puede exportar **CSV** y un **resumen ejecutivo HTML autocontenido** que se abre en cualquier navegador y se imprime o guarda en **PDF** sin rehacer planillas en Excel.
6. **Locales variables y panel web para el Mac:**
   - El sistema ya **no** está fijado a 3 carros: funciona con **2 food trucks hoy** y permite registrar un 3° o 4° carro cuando crezca el negocio, o inactivar uno conservando todas sus ventas históricas.
   - El panel web muestra consolidado o por carro: ventas, IVA estimado, desglose Débito/Crédito, ventas anuladas, compras de laboratorio sincronizadas, última sincronización y avisos cuando un carro aún no ha enviado datos.
   - En `Configuración (F8)` cada POS muestra su estado local de sincronización (pendientes y última confirmación) y el historial de auditoría (`ADMIN`).

### 1.2 Qué debemos transparentar explícitamente que AÚN NO está hecho

- **No** emite boletas ni facturas electrónicas ante el SII, ni reemplaza el F29.
- **No** tiene cargados aún sus productos reales ni su régimen tributario confirmado.
- **No** implementa aún **packs / productos compuestos** (se espera definir sus reglas reales con él).
- **No** ha sido probado físicamente todavía en su **PC Lenovo** ni desde su **Mac / Brave** real, ni desplegado con HTTPS entre redes reales distintas (hoy está probado en laboratorio local con 1.274 verificaciones automáticas en verde).

### 1.3 Demostración guiada rápida en vivo (15–20 min)

| Paso | Qué mostrar en pantalla | Qué observar / anotar |
| --- | --- | --- |
| **D1. Venta y cobro** | Hacer 1 venta ficticia combinando Efectivo + Débito/Crédito en `Ventas (F1)`. | ¿Encuentra rápidos los botones/atajos? ¿Le acomoda la pantalla frente a Eleventa? |
| **D2. Corte de caja** | Abrir/ver turno en `Corte`, mostrar Efectivo vs Débito/Crédito/Transferencia y cerrar. | ¿Falta algún dato que él mire al cerrar el turno? |
| **D3. Prueba de comprensión de IVA (clave)** | Abrir `IVA (F9)` con una venta sin clasificar (\$15.000) y una afecta (\$11.900). **Antes de explicarle**, pedirle que diga con sus palabras qué significa cada tarjeta y preguntarle: *«¿Estos \$2.395 ya se deben pagar?»*. | Anotar si distingue venta bruta, IVA conocido, hipótesis separada y `NO DETERMINADO`, o qué texto le confunde. |
| **D4. Compras y reporte HTML/PDF** | Mostrar pestaña `Compras y respaldo` en `IVA (F9)` y abrir un reporte exportado con **Exportar HTML** en el navegador (vista previa de impresión/PDF). | ¿Le sirve así para leer/compartir sin rehacer Excel? ¿Qué sobra o falta? |
| **D5. Anulación y merma** | Mostrar cómo una venta anulada queda en `Ventas anuladas` sin borrarse y cómo se registra una merma en `Inventario`. | ¿Calza con lo que necesita cuando hay un error o pérdida de insumos? |
| **D6. Panel web (vista Mac)** | Mostrar el panel web con 2 carros, filtro por carro/período, desglose Débito/Crédito, compras lab y aviso de datos pendientes cuando un carro está desconectado. | ¿Entiende el aviso de «datos posiblemente incompletos / no es tiempo real»? ¿Qué es lo primero que quiere ver al abrirlo en su Mac? |

---

## Parte 2 — Respuestas que debemos RESCATAR de Don Marco

> **Leyenda de contexto previo:** Varias preguntas ya tienen un antecedente preliminar rescatado de las entrevistas anteriores (`V01`/`V02`), indicado en cursiva para **confirmar y profundizar** sin hacerle repetir lo básico.

---

### Bloque A — IVA, impuestos, boletas y «dinero a reservar» *(Prioridad crítica P1)*

*Desbloquea: reglas tributarias reales en POS y panel, fórmulas de reserva y clasificación del catálogo.*

1. **Régimen tributario exacto y declaración F29:**
   - *Antecedente:* Mencionó el F29 mensual y revisar facturas/IVA crédito y débito en la web del SII.
   - **Preguntar:** ¿Bajo qué régimen tributario tributa exactamente el negocio (ej. Pro Pyme General, Transparente, 14A, otro)? ¿Declara el F29 él personalmente todos los meses o alguien lo revisa?
   - **Respuesta Don Marco:** `___________________________________________________________`

2. **Precios con IVA incluido y productos exentos/no afectos:**
   - **Preguntar:** ¿Todos los precios de venta que usa en el POS ya incluyen el 19% de IVA, o hay productos con precio neto, exentos o con tratamiento especial?
   - **Respuesta Don Marco:** `___________________________________________________________`

3. **Emisión de boletas / documentos por venta:**
   - **Preguntar:** Hoy, cuando vende en los food trucks, ¿cómo emite la boleta electrónica (máquina Getnet/Mercado Pago, app e-Boleta SII, otro sistema)? ¿El POS solo registra la venta interna o espera algún vínculo/referencia con el documento emitido?
   - **Respuesta Don Marco:** `___________________________________________________________`

4. **Qué significa exactamente «dinero que debo reservar»:**
   - *Antecedente:* Quiere saber día a día cuánto apartar para no llegar corto al pago del F29.
   - **Preguntar:** Para esa «reserva sugerida», ¿quiere apartar el **100% del IVA de sus ventas** hasta que ingrese facturas de compra, o prefiere ver otro indicador (por ejemplo, restando solo compras validadas)? ¿Le sirve la frase «estimación incompleta» o prefiere otra redacción?
   - **Respuesta Don Marco:** `___________________________________________________________`

5. **Contraste con el SII (RCV / Propuesta F29) y período de corte:**
   - **Preguntar:** Al cierre de mes, ¿qué pantalla del SII mira para comparar (Registro de Compras y Ventas RCV, propuesta F29)? ¿El cierre mensual que usa es siempre del día 1 al último día calendario del mes en hora de Chile? ¿Necesita arrastrar **remanente de crédito fiscal** de meses anteriores?
   - **Respuesta Don Marco:** `___________________________________________________________`

6. **¿Necesita proyección de fin de mes o solo acumulado real?**
   - **Preguntar:** ¿Le interesa solo el IVA acumulado real de lo que lleva vendido hasta hoy, o también una proyección estimada de cierre de mes?
   - **Respuesta Don Marco:** `___________________________________________________________`

---

### Bloque B — Compras, facturas y crédito fiscal *(Prioridad crítica P2)*

*Desbloquea: flujo definitivo de compras compartidas y reglas de crédito referencial en el consolidado.*

7. **Cómo y con qué frecuencia ingresará las compras:**
   - *Antecedente:* Lleva compras por proveedor en Excel y no usaba las casillas de Eleventa.
   - **Preguntar:** ¿Quién ingresará las compras al nuevo sistema (solo Don Marco)? ¿Con qué frecuencia (al comprar, semanal, fin de mes)? ¿Prefiere **ingresarlas una a una**, **importar su Excel/CSV**, o **importar el CSV del Registro de Compras del SII**?
   - **Respuesta Don Marco:** `___________________________________________________________`

8. **Compras compartidas entre los 2 food trucks *(pregunta clave para el consolidado)*:**
   - *Antecedente:* Compra insumos al por mayor, prepara en casa y luego abastece ambos carros.
   - **Preguntar:** Cuando compra una factura de insumos que usa para **ambos carros**, ¿quiere registrarla como **«COMPARTIDO / Negocio general»** para el IVA global, o necesita prorratearla/asignarla por carro?
   - **Respuesta Don Marco:** `___________________________________________________________`

9. **Documentos y gastos que quiere registrar:**
   - **Preguntar:** Además de facturas afectas de proveedores, ¿registra facturas exentas, boletas de compra, **notas de crédito/débito** o gastos generales (arriendo, luz, combustible, eventos)? ¿Cuáles de esos considera para su control mensual?
   - **Respuesta Don Marco:** `___________________________________________________________`

10. **¿Dónde prefiere digitar/revisar las compras?**
    - **Preguntar:** ¿Prefiere cargar y revisar compras desde el **POS Windows**, desde el **panel web en su Mac**, o desde ambos?
    - **Respuesta Don Marco:** `___________________________________________________________`

---

### Bloque C — Locales variables, panel en Mac y conectividad real *(Desbloquea P3 real)*

*Desbloquea: política de locales inactivos, diseño de despliegue real y rutina de consulta en Mac.*

11. **Cantidad de carros, nombres y planes de crecimiento:**
    - *Antecedente:* Hoy 2 carros operativos y proyección de un 3° carro.
    - **Preguntar:** ¿Cómo quiere que se llamen oficialmente los 2 carros actuales en el sistema? ¿Hay algún punto fijo adicional (bodega/casa/evento temporal)?
    - **Respuesta Don Marco:** `___________________________________________________________`

12. **Política predeterminada para locales inactivos:**
    - **Preguntar:** Si un carro queda temporalmente **INACTIVO** (fuera de temporada o vendido), al abrir el consolidado del mes/año en el Mac, ¿prefiere que por defecto **incluya sus ventas históricas** en los totales o que los **excluya** (dejando el filtro opcional)?
    - **Respuesta Don Marco:** `___________________________________________________________`

13. **Rutina en el Mac y qué quiere ver al final del día:**
    - **Preguntar:** ¿Qué modelo de Mac y navegador usa (Safari, Brave, Chrome)? ¿A qué hora suele encenderlo para revisar el negocio (en la noche cuando los carros ya están apagados)? ¿Qué 3 o 4 cifras quiere ver apenas abre el panel?
    - **Respuesta Don Marco:** `___________________________________________________________`

14. **Conectividad real en los food trucks:**
    - **Preguntar:** ¿Cómo se conecta cada carro hoy a Internet (chip/hotspot del teléfono, router móvil, Wi-Fi en casa al regresar)? ¿Cuánto rato puede pasar un carro sin señal en eventos masivos? ¿Cada cuánto tiempo espera ver reflejadas las ventas en el Mac (al llegar a casa, cada cierto rato en el día)?
    - **Respuesta Don Marco:** `___________________________________________________________`

15. **Alojamiento / costo mensual del servidor central:**
    - *Contexto:* Para que el Mac consulte cuando los carros están apagados y en redes distintas, se requiere un servicio central en la nube (VPS/hosting pequeño).
    - **Preguntar:** ¿Estaría dispuesto a asumir un costo mensual bajo de servidor/alojamiento (y aproximadamente qué rango le resulta razonable), o prefiere evaluar alternativas sin costo mensual / con restricciones?
    - **Respuesta Don Marco:** `___________________________________________________________`

---

### Bloque D — Operación diaria: ventas, caja, anulaciones y permisos

*Desbloquea: matriz de roles real, reglas de cobro/terminales y flujo definitivo de caja.*

16. **Medios de pago, pagos combinados y terminales:**
    - *Antecedente:* Efectivo, débito, crédito y transferencias ocasionales; mencionó Getnet, Mercado Pago y un tercero transcrito como «Samap» (¿SumUp?).
    - **Preguntar:** ¿El tercer terminal es **SumUp**? ¿Necesita separar ventas por terminal (Getnet vs Mercado Pago vs SumUp) o le basta **Efectivo / Débito / Crédito / Transferencia**? ¿Se dan pagos combinados (ej. mitad efectivo, mitad tarjeta)?
    - **Respuesta Don Marco:** `___________________________________________________________`

17. **Descuentos, promociones y precios manuales:**
    - **Preguntar:** ¿Se aplican descuentos manuales en caja, precios modificados al momento o ventas por fracción/peso? ¿O todo se vende por unidad/código fijo?
    - **Respuesta Don Marco:** `___________________________________________________________`

18. **Anulaciones, devoluciones y cortes de luz durante un cobro:**
    - *Antecedente:* Comentó que casi no usa devoluciones.
    - **Preguntar:** Cuando se equivocan al digitar una venta o un cliente pide cambio/devolución, ¿cómo lo resuelven hoy? ¿Solo Don Marco puede anular, o también el encargado del carro? Si el turno ya se cerró, ¿cómo manejan la devolución de dinero?
    - **Respuesta Don Marco:** `___________________________________________________________`

19. **Fondo inicial, conteo y diferencias en corte de caja:**
    - **Preguntar:** ¿Abren siempre con fondo inicial fijo o variable? Al cerrar el turno, ¿cuentan solo el efectivo físico y comparan tarjetas contra el cierre de la maquinita? ¿Quién realiza el cierre (cajero o Don Marco)?
    - **Respuesta Don Marco:** `___________________________________________________________`

20. **Usuarios y permisos por persona:**
    - *Antecedente:* Trabajan familiares y apoyo por jornada; quiere restringir costos/utilidades e información sensible.
    - **Preguntar:** ¿Qué perfiles necesita exactamente? Por ejemplo:
      - **Operador/Cajero:** ¿puede vender y abrir/cerrar su turno? ¿puede ver ventas totales del día, anular ventas, cambiar precios, ver IVA o editar stock?
      - **Administrador (Don Marco):** acceso total.
    - **Respuesta Don Marco:** `___________________________________________________________`

21. **Impresora de tickets y lector de código de barras:**
    - **Preguntar:** ¿Usan impresora térmica de tickets o lector de código de barras en alguno de los carros? Si sí, anotar marca/modelo/conexión (USB/Bluetooth) y qué debe salir impreso.
    - **Respuesta Don Marco:** `___________________________________________________________`

---

### Bloque E — Catálogo real, inventario, mermas y packs/combos *(Bloqueante P4)*

*Desbloquea: importación del catálogo real e implementación segura de packs/combos.*

22. **Catálogo vigente (vs exportación previa de 82 productos):**
    - **Preguntar:** ¿Tiene un archivo Excel actualizado con los productos y precios vigentes hoy? ¿Nos autoriza a recibir una copia para revisar su formato y preparar la importación controlada?
    - **Respuesta Don Marco:** `___________________________________________________________`

23. **Reglas exactas de packs / productos compuestos *(no inventar)*:**
    - *Antecedente:* Usa packs (ej. producto + vaso + cuchara + bombilla) donde algunos componentes llevan stock y otros no, y un componente en cero bloquea la venta.
    - **Preguntar:**
      - ¿Qué productos exactos son packs o combos hoy?
      - Para cada uno, ¿qué componentes deben descontar stock automáticamente al vender y en qué cantidad?
      - Si un componente controlado llega a 0 (ej. vasos), ¿quiere **bloquear la venta** siempre o permitir vender con advertencia?
    - **Respuesta Don Marco:** `___________________________________________________________`

24. **Stock negativo, mínimos y transferencias entre carros:**
    - **Preguntar:**
      - Para productos normales, ¿se debe **bloquear** la venta si el stock llega a 0 o permitir stock negativo con alerta?
      - ¿Usa stock mínimo para recibir avisos de reposición? Si sí, ¿dónde quiere ver la alerta (en el POS, en el Mac o en ambos)?
      - Cuando mueve mercadería de la casa a un carro o **de un carro a otro**, ¿quiere registrar una transferencia directa o le basta salida en uno y entrada en otro?
    - **Respuesta Don Marco:** `___________________________________________________________`

25. **Mermas y consumo interno:**
    - *Antecedente:* Reconoció mermas (ej. barquillos rotos) que hoy no cuantifica.
    - **Preguntar:** ¿Le sirve el registro de **Merma** con motivo que ya incluimos en Inventario? ¿Necesita diferenciar merma/daño de consumo interno/degustación?
    - **Respuesta Don Marco:** `___________________________________________________________`

---

### Bloque F — Reportes compartibles, equipos físicos, respaldos y criterios de aceptación *(Desbloquea P5)*

*Desbloquea: pruebas en hardware real, estrategia de respaldo y plan de transición desde Eleventa.*

26. **Reportes diarios/mensuales que necesita compartir:**
    - *Antecedente:* Hoy arregla reportes en Excel a mano; valora comparar períodos con el año anterior.
    - **Preguntar:** Con la demo del reporte **HTML/PDF** y **CSV**, ¿qué formato prefiere compartir (PDF, Excel/CSV, imagen)? ¿Con quién los comparte y con qué frecuencia? ¿Qué columnas o comparativas (ej. mes actual vs mismo mes año anterior) considera indispensables?
    - **Respuesta Don Marco:** `___________________________________________________________`

27. **Equipos físicos reales (Lenovo y segundo carro):**
    - *Antecedente:* Un equipo identificado es Lenovo C225 (AMD E-450, 4 GB RAM, Windows 10).
    - **Preguntar:** ¿Qué computador tiene exactamente cada carro hoy (modelo aproximado, Windows, tamaño de pantalla)? ¿Podemos coordinar una prueba presencial de `Alfa089` con datos ficticios en el Lenovo para medir arranque, fluidez y lectura en su pantalla real?
    - **Respuesta Don Marco:** `___________________________________________________________`

28. **Volumen en eventos pico y rapidez exigida:**
    - **Preguntar:** En un día normal y en un evento masivo, ¿cuántas ventas aproximadas hace por carro? ¿En cuántos segundos necesita poder completar un cobro para que no se haga fila?
    - **Respuesta Don Marco:** `___________________________________________________________`

29. **Respaldos y recuperación ante falla de computador:**
    - **Preguntar:** Si mañana se echa a perder el computador de un carro o se corta la luz, ¿tiene un pendrive/disco externo dedicado para respaldos? ¿Quién haría la copia y cada cuánto (diario/semanal)? ¿Cuánto tiempo máximo puede estar detenido un carro mientras se recupera?
    - **Respuesta Don Marco:** `___________________________________________________________`

30. **Top 3 prioridades y condiciones para reemplazar Eleventa:**
    - **Preguntar:**
      1. De todo lo visto, ¿cuáles son las **3 mejoras más importantes** que sí o sí deben quedar impecables primero?
      2. ¿Qué tiene que comprobar funcionando en terreno (por ejemplo, una jornada piloto en paralelo con Eleventa) para sentirse tranquilo de pasar a usar DONDE MONIN en el día a día?
    - **Respuesta Don Marco:** `___________________________________________________________`

---

## Parte 3 — Checklist de cierre de la reunión (acta rápida)

Completar antes de despedirse:

- [ ] **Comprensión de IVA verificada:** ¿Don Marco entendió sin ayuda la diferencia entre venta bruta, IVA estimado, hipótesis sin clasificar y `NO DETERMINADO`? *(Sí / Con ajustes — anotar texto sugerido)*
- [ ] **Materiales / muestras autorizadas a recibir (si Don Marco acepta compartirlas):**
  - [ ] Copia del catálogo vigente (Excel/CSV)
  - [ ] Ejemplo anonimizado de su Excel actual de compras / reportes
  - [ ] Listado de packs/combos con componentes controlados
  - [ ] Captura/ejemplo anonimizado de la pantalla del SII que usa al cierre de mes
- [ ] **Fecha tentativa de prueba física en terreno:**
  - Prueba en PC Lenovo (datos ficticios): `____ / ____ / 2026`
  - Prueba de acceso al panel desde su Mac/Brave: `____ / ____ / 2026`
- [ ] **Observaciones libres / cambios de texto o interfaz pedidos por Don Marco:**
  - `_____________________________________________________________________`
  - `_____________________________________________________________________`
  - `_____________________________________________________________________`
