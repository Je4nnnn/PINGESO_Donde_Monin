# Anexo: comparación final de geometría

Complementa los tres informes de automatización, sin sustituirlos.

La captura final `Evidencias/Automatizacion_20261111_022044_37bf4c/native.json` volvió a verificar WinSta0/Default y los 108 descendientes del formulario TfrmPrin. El formulario seguía `visible=false`. El trabajador nativo terminó con salida 0, aproximadamente 16 MiB de WorkingSet y 0,0625 s de CPU acumulada.

Al comparar esta captura con la de `Automatizacion_20261111_021441_a9299b/native.json`, el comparador registró **tres cambios de bounds**: un TFourthHintPanel y dos TFlatPanel. No hubo altas/bajas de controles en el resultado. Evidencia: `Evidencias/Automatizacion_cambio_20261111_022117_a845de.json`.

Esto comprueba detección automática de diferencias de geometría entre dos instantáneas reales. Su causa no está determinada: no se atribuyen a F1/F3, a una acción del operador ni a una regla comercial. Tampoco equivalen a detectar cambios de píxeles o de valores. La prueba separada comparando un archivo consigo mismo produjo cero cambios.

Se comprobaron sin diferencias los hashes de los archivos del inspector anterior registrados al inicio de esta fase. Los scripts nuevos pasan análisis de sintaxis PowerShell, y la última versión de la herramienta compila y ejecuta consulta nativa. No se repitieron pruebas del prototipo ni se modificaron documentos históricos.
