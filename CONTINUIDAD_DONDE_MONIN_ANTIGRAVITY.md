# DONDE MONIN --- Documento de continuidad para Antigravity

**Versión:** 1.0 · **Fecha:** 23-11-2026\
**Proyecto:** PINGESO / Ingeniería de Software · **Cliente:** Don Marco\
**Estado de referencia:** ALFA 0.8.3, laboratorio (NO producción)

> Documento de traspaso para continuar el desarrollo con otra IA desde
> el IDE Antigravity. Es una síntesis de decisiones del equipo, contexto
> del cliente y evidencias compartidas. No reemplaza el código ni los
> documentos del repositorio. La nueva IA debe auditar el proyecto real
> antes de modificarlo.

------------------------------------------------------------------------

## 1. Instrucción principal para la nueva IA

Actúa como asistente técnico principal del proyecto DONDE MONIN. Trabaja
sobre la carpeta real que el usuario abra en Antigravity.

**Primero audita; después programa.** En tu primera intervención:

1.  Inspecciona el árbol del repositorio y determina cuál es la carpeta
    y versión activa.
2.  Lee README, documentos de continuidad, requisitos, decisiones,
    manuales, changelog, scripts y evidencias.
3.  Revisa `git status`, rama y commits recientes. No sobrescribas
    cambios sin confirmar.
4.  Identifica lenguaje, framework, base de datos, servicios, panel web,
    puntos de entrada y comandos reales de compilación, ejecución y
    pruebas. Confirma todo en el código; no lo deduzcas de documentos
    antiguos.
5.  Ejecuta las pruebas existentes sin modificar primero el entorno.
    Registra comandos y resultados.
6.  Compara la implementación con este documento y la documentación de
    ALFA 0.8.3.
7.  Informa qué está implementado, parcial, pendiente o no verificado.
    Propón el siguiente incremento.
8.  No realices cambios grandes ni destructivos hasta presentar el
    diagnóstico y recibir autorización.

**No reinicies el proyecto desde cero.** Conserva las versiones alfa
anteriores y continúa de forma incremental.

------------------------------------------------------------------------

## 2. Contexto del cliente y operación

DONDE MONIN se desarrolla para **Don Marco**, quien realiza
personalmente varias funciones del negocio: vende, atiende, administra y
lleva el control contable/tributario. No cuenta con un contador externo
que interprete los reportes por él. El negocio opera en **Chile**.

Hechos conocidos: - Actualmente existen **2 food trucks operativos**. -
Don Marco contempla incorporar un **tercer food truck** en el futuro. -
El sistema debe admitir una cantidad variable de puntos de venta. Tres
es una previsión de expansión y una cantidad utilizada en laboratorio,
no un límite fijo. - Los food trucks pueden no tener Internet; la
conectividad es ocasional y puede depender de teléfonos móviles. - No se
debe asumir que todos los puntos están conectados a la misma red. - Don
Marco puede usar un Mac para consultar información consolidada cuando lo
encienda. **No debe exigírsele mantenerlo encendido permanentemente.** -
Don Marco utiliza Excel para parte del control de compras/proveedores y
consulta antecedentes del SII. - Necesita reportes comprensibles,
fáciles de descargar y compartir. - Su necesidad administrativa más
importante es entender cuánto dinero debería ir reservando durante el
mes para el IVA, evitando sorpresas al cierre.

Todos los importes deben presentarse en **pesos chilenos (CLP)**, en
español y con fechas/períodos locales.

## 3. Problema y objetivo

Problemas identificados: 1. La información de ventas de distintos puntos
puede quedar dispersa. 2. La conectividad irregular impide depender de
un servidor o Internet para vender. 3. Parte del control de compras y
antecedentes tributarios se lleva fuera del POS. 4. Don Marco necesita
comprender el IVA generado y el dinero que debería reservar. 5. Los
reportes actuales requieren trabajo manual para ordenarlos y
compartirlos. 6. El dueño cumple varias funciones; no puede perder
tiempo interpretando pantallas técnicas.

**Objetivo:** construir un POS familiar y confiable, que permita vender
sin Internet, registrar operaciones, administrar
productos/inventario/caja y consolidar datos para que Don Marco pueda
supervisar el negocio y tomar decisiones administrativas.

------------------------------------------------------------------------

## 4. Decisiones y restricciones que deben respetarse

-   **No utilizar Go.** El usuario rechazó expresamente continuar
    desarrollos Go anteriores.
-   La línea más reciente reportada es **C# / Windows Forms**, junto con
    un panel web que incluye JavaScript. Mantener lo que ya existe salvo
    que una auditoría demuestre un problema real y el usuario autorice
    cambiarlo.
-   No cambiar lenguaje, framework, base de datos o arquitectura por
    preferencia de la IA.
-   La confiabilidad es prioritaria: el POS no puede fallar mientras Don
    Marco atiende.
-   La venta local no puede depender de Internet.
-   No exigir un servidor, Mac, Raspberry Pi u otro equipo encendido
    24/7.
-   No exigir que todos los food trucks compartan una red.
-   Mantener apariencia clásica y familiar cercana a Eleventa:
    navegación compacta, botones reconocibles, colores y flujo sencillo.
    Don Marco expresó preferencia por esa apariencia.
-   Eleventa es referencia de experiencia de uso; no copiar código,
    recursos protegidos ni componentes propietarios.
-   No agregar funciones solo porque Eleventa las tenga.
-   No borrar ni modificar versiones anteriores. Crear incrementos
    versionados y reversibles.
-   Usar datos ficticios para pruebas hasta contar con autorización y
    procedimiento seguro para datos reales.
-   No declarar producción por el mero hecho de tener pruebas
    automatizadas aprobadas.
-   No ejecutar migraciones destructivas, limpiar bases de datos ni
    sobrescribir catálogos/evidencias sin respaldo y autorización.
-   Cada función nueva debe incluir pruebas, documentación y pasos
    reproducibles de verificación.

------------------------------------------------------------------------

## 5. Interfaz y navegación

Referencia inicial de escritorio: **1366 × 768**. Mantener una
experiencia cercana a Eleventa, no un rediseño genérico.

Navegación principal definida: - Ventas - Productos - Inventario -
Corte - Reportes - IVA - Configuración

No incluir inicialmente pestañas principales **Clientes**, **Compras**
ni **Facturas**, según el alcance definido por el equipo y el uso
declarado por Don Marco. Esto no significa que el sistema pueda ignorar
los antecedentes de compras necesarios para una referencia de IVA.

Reglas de usabilidad: - Textos directos en español, sin jerga contable
innecesaria. - Montos CLP. - Información importante visible sin recorrer
muchas pantallas. - Acciones habituales con botones claros y atajos de
teclado cuando corresponda. - Confirmaciones antes de acciones
irreversibles. - Advertencias comprensibles ante datos faltantes. -
Diferenciar datos confirmados, pendientes y estimaciones. - Nunca
ocultar datos incompletos ni convertir una hipótesis en certeza.

------------------------------------------------------------------------

## 6. Módulos y requisitos funcionales

La siguiente lista define el alcance esperado. La IA debe contrastarlo
con el código antes de declarar cada punto terminado.

### 6.1 Ventas

-   Buscar/seleccionar productos y agregar cantidades.
-   Mostrar detalle, subtotales y total.
-   Registrar medio de pago.
-   Considerar efectivo, débito y crédito; transferencias son
    ocasionales y sus reglas deben confirmarse.
-   Guardar fecha, hora, punto de venta e identificador de operación.
-   Registrar localmente antes de depender de sincronización.
-   Evitar duplicados al reintentar sincronizaciones.
-   Definir anulaciones y devoluciones con trazabilidad, permisos y
    movimientos compensatorios; no borrar ventas históricas sin
    registro.

### 6.2 Productos

-   Alta, edición y consulta de catálogo.
-   Nombre, código, precio y clasificación tributaria, según datos que
    confirme Don Marco.
-   Importación controlada desde Excel u otro archivo.
-   Validar duplicados, filas incompletas y formato antes de importar.
-   Mantener identificadores estables para no alterar ventas históricas
    al editar productos.

El usuario informó que tiene un archivo real de catálogo en su equipo.
No asumir que está disponible en el entorno nuevo. Localizarlo y pedir
autorización antes de importar datos reales.

### 6.3 Inventario

En el proyecto se han utilizado estos tipos de eventos: - `INIT`:
inventario inicial. - `IN`: entrada. - `OUT`: salida. - `ADJUST`:
ajuste. - `SALE`: salida asociada a una venta.

Se espera: - Existencias por punto cuando corresponda. - Historial de
movimientos. - Diferenciar entradas, salidas, ajustes, mermas y consumo
por venta. - Evaluar packs/productos compuestos: algunos componentes
tienen stock controlado y otros no. - Definir con Don Marco stock
negativo, unidades, mermas y permisos. - No inventar reglas de consumo
de packs sin validarlas.

### 6.4 Corte de caja

Debe permitir: - Abrir turno y registrar fondo inicial. - Registrar
entradas/salidas de efectivo y sus motivos. - Separar ventas por medio
de pago. - Calcular efectivo esperado. - Ingresar efectivo contado al
cierre. - Mostrar diferencia y permitir consultar turnos anteriores.

El total vendido no es necesariamente el efectivo de caja: tarjetas y
transferencias deben mostrarse por separado.

**Prueba manual reportada en ALFA 0.8.2:** se abrió un turno ficticio,
se registró una venta de \$15.000 CLP en efectivo, el sistema mostró
\$15.000 vendidos y esperados, se cerró declarando \$15.000 contados y
la diferencia fue \$0. Después de cerrar y volver a abrir la aplicación,
el turno cerrado y sus montos siguieron visibles. Esto demuestra
persistencia tras un reinicio normal en ese escenario; no prueba
resistencia a cortes eléctricos ni fallas físicas de disco.

### 6.5 Reportes

-   Consultas por día, mes y rango.
-   Consultas por punto de venta y consolidadas.
-   Total vendido y número de operaciones.
-   Ventas por producto/precio cuando los datos estén disponibles.
-   Cortes y fechas de cierre.
-   Exportación CSV.
-   Advertencias ante ventas sin clasificación o datos incompletos.
-   Fecha de última sincronización por punto, cuando corresponda.

No presentar como definitivo un reporte cuyo resultado esté incompleto.

### 6.6 IVA y administración tributaria --- prioridad principal

Don Marco necesita una vista sencilla para entender cuánto IVA se ha
generado y cuánto dinero debería considerar reservar durante el mes. La
pantalla debe servirle a alguien que vende y administra; no debe parecer
exclusiva para un contador.

Mantener separados estos conceptos: 1. **Total bruto vendido.** 2.
**Ventas afectas.** 3. **Ventas exentas.** 4. **Ventas sin
clasificación.** 5. **IVA contenido o débito estimado**, solo para
ventas clasificadas y bajo reglas confirmadas. 6. **Crédito fiscal
respaldado**, sujeto a documentos y validación. 7. **Estimación
administrativa / referencia para reservar**, que no equivale
necesariamente al impuesto final. 8. **Impuesto definitivo**, que debe
permanecer "No determinado" cuando falten antecedentes.

Comportamiento obligatorio: - No asumir que todas las ventas son
afectas. - No aplicar automáticamente una tasa a todo el total bruto. -
No presentar hipótesis como monto que Don Marco debe pagar. - Mostrar
qué parte está clasificada y qué parte está pendiente. - Explicar por
qué el cálculo está incompleto. - Usar "No determinado" o "Pendiente de
clasificación" cuando falten datos. - Consultar por día, mes y rango. -
Mantener el módulo integrado en el POS y en el panel web; no dejarlo
solo en una página local externa.

**Evidencia conocida de ALFA 0.8.2:** una venta sin clasificación de
\$15.000 mostró total bruto \$15.000; afectas \$0; exentas \$0; sin
clasificación \$15.000; base neta estimada \$0; IVA contenido estimado
\$0; reserva administrativa \$0; impuesto definitivo "NO DETERMINADO",
junto a una advertencia de estimación incompleta.

**Reporte de ALFA 0.8.3:** se indicó que una venta sin clasificar de
\$15.000 muestra "Sin determinar" y mantiene una hipótesis separada
aproximada de \$2.395. Esa hipótesis jamás debe mostrarse como impuesto
definitivo ni como monto obligatorio de pago.

Datos que aún se deben confirmar: - Régimen tributario de Don Marco. -
Tratamiento tributario de cada producto. - Si los precios registrados
incluyen IVA. - Documentos tributarios que respaldan las ventas. -
Compras con factura que podrían ser consideradas para crédito fiscal. -
Cómo registrar compras: carga manual, importación Excel u otro
mecanismo. - Tratamiento de notas de crédito, anulaciones, devoluciones
y ajustes. - Qué significa exactamente para Don Marco "dinero que debo
reservar". - Período y fecha de corte que utiliza. - Cómo contrasta el
resultado con el SII y su declaración.

**Regla crítica:** es una herramienta administrativa de apoyo. No
afirmar que calcula el F29 ni que determina por sí sola el impuesto
legal a pagar. Validar las reglas con antecedentes reales y fuentes
oficiales del SII antes de presentarlas como confiables.

### 6.7 Configuración

Identificación de puntos de venta, negocio, usuarios, permisos,
parámetros, respaldo/restauración, estado de sincronización e historial
de acciones. No asumir que el módulo actual ya implementa roles y
seguridad completos.

------------------------------------------------------------------------

## 7. Sincronización y funcionamiento offline

### Necesidad

Cada food truck debe poder vender sin Internet. Los datos deben llegar
al panel cuando exista conectividad, aunque los puntos usen redes
distintas. Don Marco puede encender el Mac para consultar, pero no debe
mantenerlo prendido permanentemente.

### Modelo funcional objetivo

``` mermaid
flowchart TD
    A["Food truck 1 / POS local"] --> A1["Ventas y movimientos guardados localmente"]
    B["Food truck 2 / POS local"] --> B1["Ventas y movimientos guardados localmente"]
    C["Food truck futuro / POS local"] --> C1["Ventas y movimientos guardados localmente"]
    A1 --> Q["Pendientes de sincronización"]
    B1 --> Q
    C1 --> Q
    Q --> S["Servicio central disponible cuando hay conexión"]
    S --> D["Consolidación por punto y período"]
    D --> W["Panel web administrativo"]
    W --> M["Don Marco consulta desde Mac u otro equipo"]
```

El diagrama representa el comportamiento objetivo; no certifica que
todos los componentes estén desplegados o conectados en redes físicas.

Reglas necesarias: - Guardar cada venta localmente antes de
sincronizar. - Conservar eventos pendientes hasta recibir
confirmación. - Usar identificadores únicos y estables. - Hacer
reintentos idempotentes: nunca duplicar ventas o movimientos. - Resolver
conflictos con reglas explícitas, sin sobrescribir operaciones
válidas. - Mostrar última sincronización y operaciones pendientes por
punto. - Distinguir información actualizada de datos atrasados. -
Reanudar después de cerrar/abrir la aplicación. - La falta de conexión
no debe bloquear caja.

No suponer que los tres puntos existen físicamente, que comparten una
red, que el Mac es un servidor 24/7 o que las pruebas automáticas
equivalen a una prueba entre dispositivos reales.

**Estado conocido:** ALFA 0.8.3 reportó pruebas de sincronización
aprobadas en laboratorio. En la presentación de avances de noviembre se
indicó que aún faltaba validar el despliegue entre equipos físicos y
redes diferentes.

------------------------------------------------------------------------

## 8. Estado conocido de ALFA 0.8.3 (referencia al 17-11-2026)

Versiones previas: - ALFA 0.8.1: versión anterior de laboratorio. - ALFA
0.8.2: pruebas manuales de venta, corte, consulta y persistencia tras
reinicio normal. - ALFA 0.8.3: última versión reportada; creada
conservando ALFA 0.8.2 intacta.

Funciones reportadas en ALFA 0.8.3: - POS de laboratorio en C# / Windows
Forms. - IVA mensual simplificado integrado en POS y panel web. -
Filtros por período, advertencias y exportación CSV. - Manejo de ventas
sin clasificación como pendientes de determinar. - Pruebas automatizadas
reportadas como aprobadas.

**Resultados reportados por Codex:** - 853 pruebas C# / WinForms PASS. -
95 pruebas de sincronización PASS. - 18 pruebas de IVA mensual PASS. - 9
pruebas JavaScript PASS.

Son resultados informados por la herramienta de desarrollo, no una
certificación independiente. La nueva IA debe ejecutar las pruebas
actuales, revisar su cobertura y confirmar que siguen pasando.

**Pendientes explícitos:** - Compras persistentes quedaron para una
iteración posterior. - Crédito fiscal e impuesto definitivo continúan NO
DETERMINADOS. - Validar manualmente con Don Marco la lectura y
navegación del IVA. - Repetir venta → IVA → reinicio → consulta. -
Validar panel y sincronización desde un Mac. - Validar conectividad
entre equipos físicos en redes diferentes. - La aplicación sigue en
laboratorio y **no está autorizada para producción**.

No se conoce con certeza desde este documento la base de datos, el
framework web exacto, el mecanismo de despliegue ni el detalle interno
del protocolo de sincronización. Confirmarlos en el repositorio; no
inventarlos.

------------------------------------------------------------------------

## 9. Próximas entregas recomendadas

### P0 --- Consolidar lo existente

1.  Auditar ALFA 0.8.3 en Antigravity.
2.  Confirmar versión activa, punto de entrada y dependencias.
3.  Ejecutar pruebas y guardar resultados.
4.  Revisar persistencia de ventas, turnos, inventario y parámetros IVA.
5.  Repetir reinicio y consulta.
6.  Corregir errores reproducibles antes de agregar módulos.

### P1 --- Validación con Don Marco

1.  Mostrar venta y corte.
2.  Mostrar IVA con ejemplos clasificados y sin clasificar.
3.  Confirmar qué entiende por "dinero que debo reservar".
4.  Confirmar clasificación tributaria de productos y precios con/sin
    IVA.
5.  Acordar resumen diario/mensual y reportes compartibles.
6.  Confirmar cómo lleva compras y facturas actualmente.

### P2 --- Compras y estimación administrativa

1.  Definir registro persistente de compras o importación controlada.
2.  Registrar proveedor, fecha, documento, neto, IVA y total cuando
    corresponda.
3.  Distinguir documentos recibidos de aquellos que cumplen requisitos
    para crédito fiscal.
4.  Relacionar compras con períodos.
5.  Incorporar crédito fiscal solo con respaldo y reglas validadas.
6.  Separar IVA de ventas, créditos respaldados, pendientes y estimación
    administrativa.

No crear obligatoriamente una pestaña principal "Compras" si contradice
el alcance acordado. La captura puede ser una función administrativa
simple o una importación, después de validarla con Don Marco.

### P3 --- Sincronización real

-   Identificar el mecanismo ya implementado.
-   Preparar dos instalaciones independientes.
-   Registrar ventas en ambos equipos sin conexión.
-   Conectar por separado y comprobar recepción.
-   Probar reintentos, duplicados, cierres inesperados y sincronización
    parcial.
-   Verificar que un punto atrasado no sobrescriba operaciones.
-   Encender el Mac solo para el flujo de consulta previsto.
-   Mostrar última sincronización y pendientes por punto.

### P4 --- Inventario y operación cotidiana

-   Validar entradas, salidas, ajustes y mermas.
-   Confirmar reglas de packs.
-   Definir stock negativo y permisos.
-   Probar que una venta descuente inventario correctamente.
-   Verificar consistencia tras reinicio y sincronización.

### P5 --- Preparación de entrega

Manual para Don Marco, instalación/actualización, respaldo y
restauración probados, registro de errores y recuperación, evidencias,
criterios de aceptación y despliegue gradual. No reemplazar el sistema
usado por el negocio hasta validar el nuevo.

------------------------------------------------------------------------

## 10. Criterios mínimos de aceptación

Una función no está terminada solo porque compila o tiene una pantalla.

Para cada función registrar: 1. Requisito. 2. Caso de prueba
reproducible. 3. Resultado esperado. 4. Resultado observado. 5.
Evidencia (captura, log o salida). 6. Estado: PASS / FAIL / PENDIENTE.
7. Limitaciones conocidas.

Pruebas transversales: - Reiniciar y verificar persistencia. - Perder
Internet durante una operación. - Reintentar sincronización sin duplicar
datos. - Registrar operaciones en más de un punto. - Consultar por
período y por punto. - Probar cambio de día y mes usando zona horaria de
Chile. - Manejar datos incompletos sin inventar resultados. - Verificar
que un error del panel no impida vender localmente. - Probar respaldo y
restauración.

No declarar producción hasta validar operación diaria supervisada,
persistencia/recuperación, sincronización en redes reales, seguridad del
panel, respaldo/restauración, reglas administrativas de IVA y aceptación
de Don Marco.

------------------------------------------------------------------------

## 11. Carpetas y documentación que deben localizarse

En antecedentes aparecen dos espacios que no deben confundirse sin
inspección:

-   `C:\Users\Yvn\Desktop\DondeMonin_Analisis`: asociado al laboratorio
    y versiones alfa. En capturas aparecen `Alfa083`, `Documentacion`,
    `Scripts` y `Evidencias`.
-   `C:\Users\Yvn\Desktop\PINGESO\Analisis_Don_Marco`: asociado a
    documentación académica, transcripciones, análisis, evidencia visual
    y requisitos.

Las rutas pueden haber cambiado. Antigravity debe confirmar la ubicación
real.

Buscar, si existen: - `CONTINUIDAD_ALFA083.md` -
`ALFA083_MANUAL_DON_MARCO.md` - `ALFA083_ENTREGA_Y_PRUEBAS.md` -
`ALFA083_GUIA_VALIDACION_MANUAL_REVISION_20261117.md` -
`REQUISITOS_LOCALES_REVISION_20261117.md` -
`CONTEXTO_MAESTRO_DONDE_MONIN.md` - `CONTINUIDAD_CODEX.md` -
`ESTADO_DESARROLLO.md` - `ARQUITECTURA_OBJETIVO.md` -
`BACKLOG_DESARROLLO.md` - `REQUERIMIENTOS_FUNCIONALES.md` -
`REQUERIMIENTOS_NO_FUNCIONALES.md` - `MATRIZ_DECISIONES.md` -
`MATRIZ_ELEVENTA_DONDE_MONIN.md` -
`INFORME_ESTRUCTURAL_CONSOLIDADO.md` - `PLAN_PRUEBAS_FUNCIONALES.md`

Documentos históricos de inspección de Eleventa pueden describir estados
anteriores a ALFA 0.8.3. No deben usarse para negar funciones
implementadas posteriormente. El código de la versión activa y sus
pruebas tienen prioridad para describir el estado actual.

------------------------------------------------------------------------

## 12. Método de trabajo en Antigravity

El usuario prefiere instrucciones concretas, incrementales y
verificables.

Ciclo recomendado: 1. Explicar objetivo del incremento. 2. Identificar
archivos que se modificarán. 3. Revisar dependencias y riesgos. 4.
Implementar el cambio mínimo. 5. Compilar. 6. Ejecutar pruebas
automáticas. 7. Ejecutar pruebas manuales relevantes. 8. Revisar que no
se alteraron módulos ajenos. 9. Actualizar documentación y changelog.
10. Entregar resumen de cambios, archivos, comandos, resultados y
pendientes.

Comunicación al usuario: indicar qué se revisó, qué se encontró, qué se
cambió, qué pruebas se ejecutaron, qué resultado dieron, qué no está
comprobado y qué se recomienda después. No afirmar "todo está perfecto"
ni "listo para producción" sin evidencia.

------------------------------------------------------------------------

## 13. Prompt inicial para el agente de Antigravity

Copia y pega después de abrir la carpeta del proyecto:

> Vas a continuar DONDE MONIN. Lee completo
> `CONTINUIDAD_DONDE_MONIN_ANTIGRAVITY.md` antes de actuar.
>
> Tu primera tarea NO es programar: audita el repositorio abierto.
>
> 1.  Identifica la versión alfa más reciente y la carpeta que contiene
>     el código activo.
> 2.  Revisa README, documentación de continuidad, requisitos,
>     decisiones, scripts, evidencias y changelog.
> 3.  Revisa Git y conserva todos los cambios existentes.
> 4.  Identifica lenguaje, framework, base de datos, servicios, panel
>     web, puntos de entrada y comandos reales de ejecución.
> 5.  Confirma las tecnologías en el código; no las supongas por
>     documentos antiguos.
> 6.  Ejecuta las pruebas existentes sin modificar el proyecto y
>     registra resultados.
> 7.  Compara el estado real con este documento y la documentación de
>     ALFA 0.8.3.
> 8.  Separa funciones implementadas, parciales, pendientes y no
>     verificadas.
> 9.  Identifica riesgos de persistencia, venta offline, sincronización,
>     IVA y respaldo.
> 10. Propón un plan incremental para la siguiente entrega.
>
> Restricciones: no Go; no migrar tecnología sin autorización; no borrar
> ni sobrescribir versiones anteriores; no modificar bases reales; no
> desplegar a producción; no copiar recursos propietarios de Eleventa;
> no asumir una red común; no exigir un servidor encendido
> permanentemente.
>
> Conserva la apariencia clásica y familiar de Eleventa. Prioriza
> confiabilidad del POS, funcionamiento offline y claridad del IVA para
> Don Marco.
>
> Al terminar, entrega un informe con: estructura del repositorio,
> versión activa, tecnologías confirmadas, instrucciones reales para
> ejecutar/probar, funciones comprobadas, resultados de pruebas,
> diferencias entre documentación y código, riesgos, pendientes y
> propuesta de siguiente tarea.
>
> No hagas cambios de código hasta presentar el informe y recibir
> autorización.

------------------------------------------------------------------------

## 14. Preguntas aún abiertas

No inventar respuestas: - ¿Cuál es el régimen tributario exacto de Don
Marco? - ¿Todos los productos tienen el mismo tratamiento tributario? -
¿Los precios se ingresan con IVA incluido? - ¿Qué documentos respaldan
las ventas? - ¿Qué compras tienen factura y pueden considerarse para
crédito fiscal? - ¿Cómo se incorporarán las compras al sistema? - ¿Qué
significa exactamente "dinero que debo reservar" para Don Marco? - ¿Qué
reportes comparte, con quién y con qué frecuencia? - ¿Qué Mac utilizará
y cómo espera consultar los datos? - ¿Cómo se habilitará sincronización
cuando los equipos usan redes distintas? - ¿Qué acceso tendrá cada
operador? - ¿Qué debe ocurrir si se pierde un equipo o su
almacenamiento? - ¿Cómo se gestionan anulaciones, devoluciones, mermas y
stock negativo?

------------------------------------------------------------------------

## 15. Resumen ejecutivo

DONDE MONIN no es solo una caja registradora. Es una herramienta de
operación y administración para un negocio con varios puntos de venta,
conectividad irregular y un dueño que realiza personalmente las ventas y
la administración.

Debe permitir vender sin Internet, guardar datos localmente, administrar
productos/inventario/caja, sincronizar cuando haya conectividad, mostrar
reportes por punto y consolidados y ayudar a Don Marco a comprender el
IVA y reservar dinero durante el mes sin presentar estimaciones
incompletas como impuestos definitivos.

El punto de partida es **auditar ALFA 0.8.3**, conservar lo que funciona
y continuar con incrementos pequeños, probados y documentados. El
proyecto sigue en laboratorio hasta completar las validaciones manuales,
tributarias y de sincronización en condiciones reales.

**Fin del documento.**
