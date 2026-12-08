# ALFA 0.1 — resultados comprobados y limites

Revision 11/11/2026. Se entregaron decision tecnologica, plan de confiabilidad y criterios antes de implementar. La sonda habilito unicamente el laboratorio; no una distribucion comercial. Go descartado por decision expresa, sin reutilizacion. WinForms sigue provisional.

## Incremento realizado

Fuentes aisladas en Alfa01, version de ensamblado 0.1.0.0 / 0.1.0-alpha-laboratorio. Dominio original a partir de invariantes utiles del C# anterior, sin reutilizar su cierre en memoria. SQLite local con tablas products/sales/sale_lines, identidad de aplicacion y esquema v1. Dinero CLP entero, 1–999 unidades, hasta 100 lineas, precio 1–1000000000 y total hasta 1000000000000, todo limitado y checked. Son limites de laboratorio, no reglas acordadas del negocio.

La solicitud con UUID y fingerprint se escribe con flush antes del intento. Venta y lineas se guardan juntas en BEGIN IMMEDIATE/COMMIT; DELETE journal, synchronous EXTRA, foreign_keys ON y timeout 1500ms comprobados. Solo entonces se devuelve recibo. Fallos preservan pendiente y evitan limpiar carrito o afirmar exito. Una respuesta perdida se reconcilia por la misma clave/contenido. Cada perfil tiene lease exclusivo; la restriccion primaria SQLite conserva idempotencia ante escritores de prueba concurrentes.

Backup y recuperacion estan separados del dominio/servicio de confirmacion. Snapshot consistente con Backup API, manifiesto SHA256 y restauracion a perfil nuevo. Base ausente de perfil inicializado, corrupta, ajena o version desconocida bloquean apertura: no regeneracion silenciosa. Logs son tecnicos y de mejor esfuerzo; no contienen lineas, precios, claves o datos comerciales.

## Pruebas y evidencias exactas

Todas las rutas siguientes son relativas a la raiz copiada del proyecto; las herramientas calculan esa raiz, sin fijar la ruta del equipo de desarrollo.

| Ejecucion | Resultado comprobado | Evidencia |
|---|---|---|
| Sonda previa x86 | exit code 0; SQLite 3.43.2, UTF8, bind, commit, rollback, reapertura e integrity_check | Evidencias/Alfa01_Entorno_20261111_184109_ee04ee30f84849e198c0a2fba2115ad5/sonda.txt y resultado.json |
| Baseline previo C# | exit code 0; 19 aserciones originales | Misma carpeta, dominio_original.txt; compilado a binario nuevo, no Prototipo/bin |
| Suite completa previa a explicitar el minimo en App.config | **83 comprobaciones PASS**, exit code 0 | Evidencias/Alfa01_Pruebas_20261111_185420_edad78e2da504dc98feff9596bc1e39c/pruebas.txt y resultado.json |
| Suite definitiva con App.config y guard de Framework 4.8.1 | **83 comprobaciones PASS**, exit code 0; mismo runtime medido | Evidencias/Alfa01_Pruebas_20261111_185856_0abf671e63294e6cbf346cd4e467eb72/pruebas.txt y resultado.json |
| Medicion final, build de suite previa | exit code 0; 1000 ventas/2000 lineas conciliadas, integridad comprobada; anterior solo a explicitar minimo 4.8.1 | Evidencias/Alfa01_Cierre_20261111_185448_c6e55dc0051c42278d7a7c0e72952c32/medicion_final.txt |
| Restauracion por script propio | salida 0 a perfil ficticio nuevo; segundo intento al mismo destino rechazado con salida 1 | Misma carpeta de cierre, restauracion_cli.json, restaurar_cli.txt y rechazo_destino_existente.txt |
| Medicion preliminar portable | salida 0; equipo Intel registrado, no Lenovo | Evidencias/Alfa01_Medicion_20261111_185248_41dd70f844b44b9aa5b0462843d44a21/equipo.json y medicion.txt |

La suite verifica invariantes, sumas y snapshots, duplicados, payload distinto con mismo UUID, rollback parcial, error posterior a commit, ocho escritores con misma clave, timeout de lock, solo lectura, SQLITE_FULL real con limite de paginas en una base ficticia (sin llenar el disco), base corrupta/ajena/version desconocida, solicitud corrupta, segunda instancia y base desaparecida sin regeneracion. Tambien verifica log fallido, backup/restore y rechazo de destino existente/manifiesto ausente.

En tres escenarios termina abruptamente **solo un ejecutable propio de prueba**: despues del encabezado, antes de commit y despues de commit. Otro proceso abre y reconcilia la solicitud: antes de commit quedan cero ventas/lineas parciales; despues queda una; al reintentar sigue una, con 100 snapshots de lineas. Los archivos son ficticios y quedan en DatosFicticios de esa ejecucion. No se termino Eleventa ni otro proceso comercial.

La GUI propia se prueba con formulario transparente y datos ficticios: agrega linea, bloquea doble confirmacion y edicion, procesa mensajes mientras el trabajador espera, conserva carrito/solicitud ante fallo y limpia solo tras commit al reintentar la misma clave. No es prueba de apariencia o usabilidad con Marco ni de tiempo de teclado en el Lenovo.

Los intentos previos fallidos se conservaron en sus carpetas/builds: advertencia de campo interno nunca asignado tratada como error y capturas insuficientes de excepciones esperadas en el harness. Se corrigieron; el wrapper de pruebas ahora registra exit code aunque haya stderr. No se transformaron resultados fallidos historicos en PASS. El ultimo resultado corresponde al build indicado por su resultado.json.

## Medidas del PC actual, no del Lenovo

Medicion final: Windows 10 Pro 22H2 build 19045.6466, Intel (identificador completo en entorno.json), Framework Release 533325 / 4.8.09037, proceso x86 y SQLite del SO 3.43.2.

Precision de runtime: **Release 533325 identifica Framework 4.8.1**; Version=4.8.09037 no equivale a runtime 4.8 limpio. Los informes historicos se conservan; esta identificacion corrige su denominacion para la alfa. Los scripts ahora exigen Release >=533320 y los tres ejecutables declaran 4.8.1 en su config. Sin targeting pack separado, no se certifica otro runtime por compilar. [Criterio oficial de identificacion](https://learn.microsoft.com/en-us/dotnet/framework/install/how-to-determine-which-versions-are-installed).

- 1000 commits ficticios: p95 **11 ms**, maximo **290 ms**.
- Diez inicios sucesivos de proceso hasta inicializacion de formulario invisible: p95 **1062 ms**. No son diez arranques frios ni pantalla util visualmente medida.
- WorkingSet con formulario invisible: **35774464 bytes**, aproximadamente 34,1 MiB; una muestra, no pico o garantia de estabilidad.

La suite independiente de 100 ventas previa al App.config tuvo p95 9ms y maximo 13ms; la definitiva con config tuvo p95 8ms y maximo 10ms, con diez reaperturas en el mismo proceso. Diferencias entre mediciones son esperables por muestra/carga; no afirmar un benchmark universal. No se simulo un AMD E-450 ni se midio el Lenovo. No hay certificado de almacenamiento fisico, fsync, salud del disco, ESU o energia.

## Estado de criterios

| Criterio | Estado |
|---|---|
| A01–A11 | Comprobados en los escenarios de laboratorio indicados; no generalizan a toda averia |
| A12 | Comprobado fallo de log sin falsear almacenamiento; logs de mejor esfuerzo, sin monitoreo/retencion de produccion |
| A13 | Comportamiento automatizado parcial de GUI propia comprobado; teclado/apariencia/DPI/perifericos y Lenovo pendientes |
| A14 | SQLITE_FULL provocado por limite de paginas y confirmado en flujo de venta; no ensayo fisico de disco lleno |
| A15 | 100 ventas con reaperturas y 1000 commits conciliados; ensayo prolongado/agotamiento de recursos pendiente |
| Lenovo C225 | NO MEDIDO para alfa; correr sonda/suite/MedirHardware manualmente y validar visual/teclado |
| Sustitucion comercial | NO APROBADA; no apto para ventas reales |

## SO, seguridad y mantenimiento: decision de distribucion pendiente

Preferir una version Windows soportada y parcheada en hardware oficialmente compatible. Framework 4.8/4.8.1 hereda soporte de Windows; no rejuvenece un SO sin soporte. Windows 10 tiene fin de soporte ordinario desde 14/10/2025: para uso comercial debe evaluarse la cobertura comercial aplicable y parches, no suponer que un programa ESU de consumo autoriza ese escenario. No se verificaron licencia/ESU del PC ni del Lenovo.

El E-450 historico no figura en la [lista AMD consultada para Windows 11](https://learn.microsoft.com/en-us/windows-hardware/design/minimum/supported/windows-11-supported-amd-processors); no recomendar instalacion forzada. Verificar ademas TPM/firmware/driver con mecanismo autorizado si se evalua un equipo compatible. Si el Lenovo no puede mantenerse con soporte valido, conservarlo para laboratorio y planificar sustitucion; no elegir tecnologia solo para prolongar un sistema inseguro.

Fuentes oficiales: [Framework y SO](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-framework), [ESU comercial](https://learn.microsoft.com/en-us/windows/whats-new/extended-security-updates), [restricciones del ESU de consumo](https://www.microsoft.com/en-us/windows/extended-security-updates). No se activaron servicios, instalaron paquetes, cambiaron licencias o actualizo Windows. SQLite 3.43.2 se comprobo tecnicamente, no se declaro parcheado o certificado frente a vulnerabilidades; la politica de actualizacion/proveedor de distribucion debe resolverse antes de produccion.

## Limites y siguiente incremento

El adaptador nativo original es pequeno pero requiere revision mantenible de ABI/liberacion de recursos y pruebas por arquitectura/SO. No se distribuye una DLL ajena ni se usa un proveedor administrado ya validado; elegir y autorizarlo sigue siendo una decision de distribucion. Build con compilador legado/runtime presente, no SDK/targeting pack moderno ni instalador firmado.

Reintentar misma clave evita duplicacion; reingresar manualmente una operacion como nueva genera otro UUID y no se detecta por similitud. Si un commit se completo pero fallo la respuesta/archivado, el mensaje debe tratarlo como incierto y reconciliar, no afirmar ausencia. Reinicio muestra pendientes y ultimas ventas; no garantiza que el operador identifique toda repeticion humana.

Respaldos locales en el mismo disco no protegen de perdida fisica; SHA256 no es firma/autenticacion ni cifrado. No hay restauracion automatica o downgrade. El borrador previo al primer intento no persiste; una pendiente debe resolverse, no descartarse/editase arbitrariamente. Los journals no se borran manualmente. Faltan limites/retencion de logs/intentos archivados y ensayos con bases grandes. Inicio/historial realizan lecturas sincronas acotadas: medir bloqueo y latencia con volumen realista antes de aceptacion comercial.

No hay stock, caja, descuentos, edicion de catalogo, impuestos de produccion, documentos, conexiones o sincronizacion/panel implementados. La separacion modular prepara el siguiente incremento; no se añadio servicio futuro ficticio. Continuar con validacion manual de esta alfa en Lenovo y retroalimentacion de Marco sobre la tarea minima, despues planificar ALFA 0.2 segun hallazgos. No promover por compilar o pasar tests. Prototipo previo conservado; decisiones de Go anteriores quedan superadas por la instruccion actual.
