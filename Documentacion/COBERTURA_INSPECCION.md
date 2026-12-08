# Cobertura de inspeccion — consolidacion

## Tres medidas distintas

- Recorrido de siete modulos: **6/7 (85,7%) capturas tecnicas correctas**, COMPRAS BLOQUEADO; ningun omitido ni fallido registrado.
- Lista global de diez modulos: **9/10 (90%)** con una captura estructural valida seleccionada.
- Cobertura funcional: **no cuantificable con estos datos**. No se ejecuto una bateria de reglas de negocio; no equivale a 90% funcional. Los casos EL10–EL18 siguen NO VERIFICADOS.

373 handles distintos, de los que 10 tienen clase de formulario/dialogo (1 principal + 9 ramas) y 363 son otros controles. 1717 observaciones contando repeticiones; 372 handles descendientes excluyendo solo la principal. No sumar nodos de cada captura como si fueran objetos distintos. No se detectaron cambios de clase para un mismo handle; aun asi no se certifica continuidad de instancia. El owner TApplication queda fuera del conteo.

## Estado por modulo

| Modulo declarado | Estado | Estructura | Confirmado | ExitCode | Native exacto |
|---|---|---|---|---|---|
| REPORTES | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_032913_861085\native.json |
| CORTE | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033059_e1e459\native.json |
| F2_CREDITOS | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033233_fa375c\native.json |
| CLIENTES | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033257_a93b3d\native.json |
| COMPRAS | BLOQUEADO | NO_VERIFICADO | False |  |  |
| FACTURAS | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033338_3c396b\native.json |
| CONFIGURACION | TECNICO_OK | ESTRUCTURA_REGISTRADA | True | 0 | C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Automatizacion_20261111_033403_941eed\native.json |

F1_VENTAS, F3_PRODUCTOS y F4_INVENTARIO: TECNICO_OK revalidado desde resumen/native historicos. Los nueve pares resumen/native coinciden en PID, ruta, principal, sesion Windows y escritorio; limited=false. Cada etiqueta se contrasta con el formulario candidato visible por clase, sin acreditar nombres/acciones ni reconocimiento automatico por contenido.

## Lo verificado / lo no verificado

| Aspecto | Conclusion |
|---|---|
| Capturas y correlacion | Verificados registros, salidas, hashes, formularios y arboles; no sesion comercial ni continuidad absoluta |
| Clasificacion Win32 | Botones, campos/componentes, paginas, paneles y listas candidatas por clase |
| Estados | Visible/enabled/bounds/parent observados; no foco, orden Z o accion de negocio |
| Comparaciones | Ocho pares cotejados; siete reutilizados y enlace F4→REPORTES generado con comparador existente |
| Identidad funcional de cada boton | NO VERIFICADA: no nombres disponibles en native |
| Columnas, textos y mensajes | NO VERIFICADOS por estas capturas; sin lectura de valores/filas |
| Guardar, cobrar, ajustar, descontar, anular, cerrar caja | NO PROBADOS funcionalmente |
| UIA/MSAA, OCR y apariencia | Sin nueva evidencia; estos native no mejoran su cobertura historica |
| Compras | BLOQUEADO; no inferir ausencia o compatibilidad |
| Build exacto | Contexto previo 5.50; no autentica version en estos JSON |
| Aceptacion de Marco | No demostrada por arbol o PASS tecnico |

## Pendientes con Marco y con el equipo

Q01/Q08: significado de IVA contenido, estimacion y reserva; fuentes, responsable y redondeo. Q02/Q03: reporte anonimizado, columnas/destinatario y origen. Q04/Q11: alcance del primer incremento, sustitucion o complemento y tarea de aceptacion. Q05/Q06: composicion/unidades de packs, componentes sin control y negativos. Q07: operacion de tres puntos, conectividad y datos por punto/consolidado. Q09/Q10: anulaciones, mermas, turnos y permisos. Q12: responsable/muestras/seguimiento. Ademas: perifericos, soporte, costos, respaldo/restauracion y transicion. La direccion de excluir Clientes/Compras/Facturas no resuelve todos esos detalles.

Offline, sincronizacion diferida y panel Mac son condiciones U de proyecto; no se encontraron pruebas de implementacion ni aprobacion detallada por Marco. No traducir una propuesta SQLite/API/PostgreSQL a conexion real sin autorizacion. Las pruebas historicas WinForms son del prototipo propio, no Eleventa; no se repitieron por esta tarea documental.

Procedencia: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\Recorrido_20261111_032327_9fe6a35601dc459688b451e2667003b4\manifiesto.json. Informe correlacionado: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Documentacion\Recorridos\Recorrido_20261111_032327_9fe6a35601dc459688b451e2667003b4\RESULTADOS_RECORRIDO.md. Inventario detallado, hashes y validacion: C:\Users\Yvn\Desktop\DondeMonin_Analisis\Evidencias\ConsolidacionEstructural_20261111_034407_fc540bf392854648b38a5f6a9a2e5620. Documentos: INFORME_ESTRUCTURAL_CONSOLIDADO.md, MAPA_GENERAL_ELEVENTA.md y PLAN_PRUEBAS_FUNCIONALES.md. Evidencias anteriores y anexos historicos conservados.