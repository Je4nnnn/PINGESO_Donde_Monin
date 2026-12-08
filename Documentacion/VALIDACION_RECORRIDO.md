# Validacion del recorrido guiado — 11/11/2026

Se desarrollo RecorrerModulos.ps1 como orquestador del inspector existente. No se ejecuto el recorrido vivo ni el inspector contra Eleventa. No se modificaron fuentes del POS, scripts/fuentes originales del inspector, ni evidencias anteriores. El auxiliar de contexto solo comprueba el escritorio del propio hilo y elevacion; no inspecciona Eleventa.

Instrucciones completas: [README_RECORRIDO](../Herramientas/InspectorEleventa/README_RECORRIDO.md). Script de entrada: [RecorrerModulos.ps1](../Herramientas/InspectorEleventa/RecorrerModulos.ps1). Funciones de orquestacion/analisis: [RecorridoFunciones.ps1](../Herramientas/InspectorEleventa/RecorridoFunciones.ps1).

## Pruebas comprobadas

- ProbarRecorrido.ps1: **43 aserciones PASS**, proceso con salida 0. Sintaxis de tres scripts, guardias de contexto simuladas, rechazo de PID/handle/Screen/ruta incorrectos, timeout, JSON/estructura ausente, nodos duplicados y principal oculta.
- Orquestacion simulada: confirmacion exacta del modulo (rechazo de SI), BLOQUEADO/OMITIR/SALIR, persistencia de siete registros, fallo intermedio sin detener los restantes y ausencia de cualquier funcion marcada verificada.
- Comparador original ejecutado sobre fixtures ficticios: un cambio de visibilidad detectado; rechazo de correlacion por PID, sesion, ruta, handle, clase y escritorio; error de comparador registrado. Un proceso propio que termina con codigo 7 conserva error y logs sin EVIDENCIA.
- Generacion de cuatro informes, inventario con rutas exactas, rechazo de sobrescritura y CreateNew.
- ProbarParametros.ps1: salida 0; 11 Screen validos, cuatro invalidos rechazados, valores predeterminados y ocho modos existentes compatibles.
- RecorrerModulos.ps1 -SoloInformes: salida 0, comparador sobre historicos existentes; F1/F3 = 82 y F3/F4 = 73. Los siete modulos nuevos constan NO_EJECUTADO.
- Segunda ejecucion SoloInformes: salida 0, informes en revision nueva; los cuatro informes iniciales conservaron sus hashes.
- SHA256 de **260 archivos preexistentes** de evidencias, documentacion, fuentes del POS e inspector: sin cambios respecto al manifiesto previo. Las pruebas no certifican ausencia absoluta de informacion sensible en archivos historicos.

## Rutas exactas de validacion

Raiz de esta revision: `C:\Users\Yvn\Desktop\DondeMonin_Analisis` (las herramientas calculan la raiz desde su propia ubicacion, sin depender de esta ruta).

| Resultado | Ruta relativa exacta a la raiz |
|---|---|
| Manifiesto SHA256 previo y verificacion | Evidencias/PreparacionRecorrido_20261111_031344_be7416/hashes_previos.json y verificacion.txt |
| Salida final de las 43 pruebas | Evidencias/PreparacionRecorrido_20261111_031344_be7416/pruebas_finales.txt |
| Resultado estructurado de pruebas finales | Evidencias/PruebasRecorrido_20261111_031907_c5577f059084480db41d9c3fb6d5f0ba/resultado_pruebas.json |
| Manifiesto inicial SoloInformes | Evidencias/Recorrido_20261111_031625_2e19d5c174584adc8a859e425f4949c2/manifiesto.json |
| Manifiesto segunda ejecucion SoloInformes | Evidencias/Recorrido_20261111_031904_ddb954237db3492c817ce9a4d5407e93/manifiesto.json |
| Salida segunda ejecucion | Evidencias/PreparacionRecorrido_20261111_031344_be7416/solo_informes_segunda_ejecucion.txt |
| Informes segunda revision | Documentacion/Recorridos/Recorrido_20261111_031904_ddb954237db3492c817ce9a4d5407e93/ |

Las pruebas ficticias incluyen native.json y resumen.json fabricados con PID 123 y clase TfrmFicticio, en carpetas PruebasRecorrido. No son observaciones de Eleventa. No utilizarlas como evidencia funcional ni seleccionarlas para analisis de modulos reales.

## Pendiente y limites

No se ha probado el recorrido interactivo desde la consola real del operador; la deteccion nativa de contexto esta revisada y sus decisiones se probaron con contexto simulado. No se ejecuto el recorrido desde el escritorio aislado. No hay certificacion de acceso seguro a Reportes, Corte, Creditos, Clientes, Compras, Facturas o Configuracion. Si exigen login, registros, cierre de caja u operacion comercial: BLOQUEADO.

El supervisor original limita trabajadores; no existe timeout global para compilacion o respuestas humanas. Una interrupcion abrupta puede dejar incompleto el manifiesto final, aunque los pasos terminados y las capturas permanecen. No hay reanudacion automatica. Un codigo 0 no prueba cobertura: revisar omisiones, bloqueos y NO_COMPARABLE. Los errores tecnicos devuelven 1 al finalizar sin descartar los otros pasos.

Las clases permiten clasificacion tecnica, sin asignar acciones a botones. Los arboles son por captura, incluyen ramas ocultas y no acreditan semantica del modulo declarado. El inventario cuenta observaciones por captura, no controles globales unicos. La continuidad de instancia, foco, etiquetas exactas, columnas, reglas, permisos y persistencia siguen pendientes.
