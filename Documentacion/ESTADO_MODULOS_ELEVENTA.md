# Estado de módulos Eleventa y procedimiento siguiente

Revisión aditiva 11/11/2026. Actualiza el estado funcional mediante anexo; no sustituye resultados históricos. La comparación F3/F4 produjo 73 diferencias por handle con CompararCapturas.ps1, salida 0. Evidencia local estructural no equivale a validación comercial.

| Módulo / Screen | Evidencia local disponible | Estado funcional y siguiente comprobación |
|---|---|---|
| Ventas / F1_VENTAS | TfrmVentas visible en comparación F1/F3 anterior | Estructura verificada; etiquetas y reglas comerciales pendientes; no cobrar |
| Productos / F3_PRODUCTOS | TfrmProductos 657568: 53 nodos, 47 visibles en F3 y ocultos en F4 | Estructura verificada; campos y acciones exactos pendientes; sin editar |
| Inventario / F4_INVENTARIO | TfrmInventario 1114974: 21 nodos, 16 visibles, 5 ocultos | Vista estructural verificada; funciones EF08 siguen pendientes según mapa |
| Créditos / F2_CREDITOS | Antecedente documental EF05 | Prioridad 3; solo estructura segura, sin cuentas, saldos, clientes ni abonos |
| Clientes / CLIENTES | Presencia de TfrmClientesNuevo oculta en F4 | Presencia de clase no verifica pantalla presentada ni funcionamiento; prioridad 3 sin datos personales |
| Corte / CORTE | Antecedente documental EF10 | Prioridad 2; estructura segura de consulta; no cerrar/abrir turno ni extraer importes |
| Reportes / REPORTES | Antecedente documental EF11 | Prioridad 1; identificar acceso y estructura si no exige exportar ni leer datos reales |
| Compras / COMPRAS | Antecedente documental EF09 | Prioridad 4; no órdenes, recepción, cancelación o cambios de stock |
| Facturas / FACTURAS | Antecedente documental EF13 | Prioridad 4; no emisión, cancelación, timbrado ni datos fiscales |
| Configuración / CONFIGURACION | Antecedente documental EF12 | Prioridad 5; solo etiquetas seguras; sin cambios, secretos, respaldo/restauración o conexiones |
| Servicios opcionales | Antecedente documental EF14; sin identificador Screen propio | Documentación local primero; mantener SIN_CONTEXTO para estado no representado, con nota genérica; no activar servicios |

Prioridades de inspección propuestas, no funcionalidades aprobadas del POS. Corte queda después de Reportes por su proximidad a operaciones de caja. Si el acceso seguro no es posible se documenta el bloqueo y se pasa al siguiente módulo. Las denominaciones Screen no garantizan que exista un acceso del mismo nombre en esta versión. No se inventan atajos de teclado.

## Procedimiento con el inspector existente

1. Revisar restricciones y README de Diagnostico. Trabajar desde la raíz en Windows PowerShell normal, sin administrador. Eleventa debe estar abierto por su operador; no iniciarlo, reiniciarlo o cambiar su integridad. No continuar si hay venta, solicitud de acceso/fondo, edición o diálogo dudoso. Mantener intacto el estado.
2. Identificar PID vigente y elegir manualmente el proceso autorizado; no reutilizar 20648 o 1378186 como constantes. Descubrir ventanas con el comando siguiente. Revisar topWindows de windows.json de la nueva carpeta, clase, estado y contexto visual seguro. No elegir MainWindowHandle automáticamente: puede apuntar a TApplication.

```powershell
Get-Process Abarrotes | Select-Object Id,MainWindowHandle
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID -Mode windows -Screen SIN_CONTEXTO
```

3. El operador presenta manualmente el módulo solo si es navegación de lectura segura. No usar botones de agregar/guardar/ajustar/recibir/emitir/cerrar turno, exportar, imprimir o enviar. No introducir valores de prueba sobre datos reales. Registrar nota local con hora, Screen, ruta genérica de navegación y ausencia de operación en curso, sin datos personales/comerciales. Si una vista expone información sensible o exige operación, dejarla pendiente. El inspector omite títulos/valores; no añadir capturas libres para suplirlos.
4. Elegir handle vigente verificado por clase y contexto; cada ejecución valida pertenencia PID y ruta permitida. Capturar un solo modo native para mantener bajo consumo. Ejemplo para la próxima vista segura de Reportes, sustituyendo ambos marcadores por números actuales:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID -WindowHandle NUMERO_HANDLE -Mode native -Screen REPORTES
```

5. Para los demás módulos cambiar únicamente Screen por CORTE, F2_CREDITOS, CLIENTES, COMPRAS, FACTURAS o CONFIGURACION según lo que el operador ya abrió. F1_VENTAS, F3_PRODUCTOS, F4_INVENTARIO y SIN_CONTEXTO siguen admitidos. Screen es una declaración, nunca activa botones ni navega. Sin handle el script solo descubre ventanas.
6. Conservar cada carpeta única. Revisar resumen.json: modo native, exitCode=0, timeout=false, jsonPresent=true y archivo realmente presente/legible. Revisar en native.json ruta, PID, sessionId, clase/handle de principal, desktop/estación, visible y minimized, children y limited. No considerar exitCode=0 una certificación funcional. No elevar ante fallos UIA/MSAA ni crear otro inspector.
7. Comparar contra la captura anterior solo cuando coincidan PID, ruta, sesión Windows y formulario. El comparador exige únicamente PID/handle: revisar los demás datos manualmente. Si cambió el HWND principal o el proceso, no forzar el comparador ni editar capturas; registrar correlación manual. No certificar continuidad absoluta sin datos de inicio de instancia. Para capturas compatibles:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\CompararCapturas.ps1 -Before RUTA_ABSOLUTA_NATIVE_ANTES -After RUTA_ABSOLUTA_NATIVE_DESPUES
```

Ambos archivos deben estar dentro de Evidencias. Registrar salida y exit code; el comparador genera archivo nuevo. Separar altas/bajas, visibilidad, habilitación, geometría y parent. Anotar qué formulario está visible y qué hermano queda oculto; construir árbol por parent. Si es seguro, una captura de retorno presentada manualmente puede reforzar la reversibilidad sin ejecutar operaciones comerciales.
8. Documentar por separado clases/handles verificables, etiquetas genéricas observadas por operador, funciones documentales y reglas pendientes. No inferir acciones por coordenadas ni asignar nombres de columnas a TVirtualStringTree. Pruebas transaccionales esperan un entorno independiente ficticio y autorización; no modificar catálogo, ventas, existencias ni datos de Eleventa.

Bypass afecta solo al proceso PowerShell, no cambia políticas persistentes. Los módulos pueden reutilizar formularios o crear otros: registrar la diferencia sin inventar compatibilidad. Las capturas native no resuelven por sí solas los límites históricos UIA/MSAA.

## Información que quedó verificada y pendientes

Mismos metadatos de proceso/sesión/formulario en F3/F4; principal visible/no minimizada; Productos pasa a oculto; Inventario aparece como rama nueva visible; 7 botones, 1 edición dentro de componente de código, 1 árbol/lista oculto, 7 paneles, 1 contenedor de pestañas y 2 páginas. No se probaron pulsaciones, foco, etiquetas comerciales, columnas, reglas, permisos, movimientos o persistencia.

Los requisitos propios, incluidos DM-RF04 de inventario y los relativos a packs, auditoría y sincronización, mantienen su estado previo de propuesta o pendiente de validación. La facilidad de uso, tres locales, operación offline y consulta desde Mac conservan su trazabilidad anterior; esta inspección no implementa ni aprueba funciones.

Referencias locales: [análisis F3/F4](ANALISIS_COMPARACION_F3_F4.md), [mapa de Inventario y pendientes](MAPA_INVENTARIO_ELEVENTA.md), [análisis previo F1/F3](ANALISIS_COMPARACION_F1_F3.md), [módulos documentales](MODULOS_Y_SUBMODULOS.md), [requerimientos](REQUERIMIENTOS_FUNCIONALES.md) y [plan anterior](PLAN_ANALISIS_MODULOS.md). No se consultaron servicios externos.