# Inspector Eleventa — preparación conservadora

Se reutilizaron, sin alterar, las fuentes originales de InspectorUI/Continuidad en esta nueva ubicación solicitada. No es otra implementación del POS. Fuente y scripts SHA-256 en evidencias de consolidación. Bibliotecas Framework existentes, sin instalación.

Desde raíz, consultar PID vigente y después ejecutar con ese número:

```powershell
Get-Process Abarrotes | Select-Object Id,MainWindowHandle
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Continuidad\EjecutarConsulta.ps1 -TargetProcessId NUMERO_PID
```

El primer resultado enumera únicamente handles del proceso verificado y omite títulos. Elegir handle de ventana objetivo previamente verificado y ejecutar el mismo comando con `-WindowHandle NUMERO_HANDLE`. No reutilizar PID/handle de documentos. El script compila ConsultaWindows.exe propio en esta carpeta; crea JSON único en Evidencias/Continuidad_20261111. Esa carpeta identifica la revisión original del formato. Supervisor 20s termina solo su propio inspector.

Profundidad 4, 150 nodos y presupuesto cooperativo 8s. Registra padre, tipo, estados y solo nombres genéricos permitidos de botones/menús/pestañas. No valores, texto, AutomationId, títulos, credenciales, patrones de acciones ni navegación. Salida 0 solo prueba que escribió consulta. En el PC actual árbol mínimo, sin mapa de módulos.

Las instantáneas permiten comparar estructura manualmente; no implementa suscripción a cambios ni registra rutas automáticamente. No añadir captura libre de encabezados/tablas para completar campos: podrían contener datos. Para nueva pantalla hace falta contexto manual y evidencia segura. En escritorio aislado, ejecución manual desde PowerShell normal; no cambiar escritorio ni elevar. Inspect instalado es alternativa a evaluar por operador con alcance acotado, sin exportar propiedades libres.

Pruebas de seguridad existentes:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Continuidad\ProbarConsulta.ps1
```

Se repitieron rechazo de sobrescritura, conservación de hash, rechazo de destino fuera de Evidencias y ventana ajena. No certifican accesibilidad de módulos Eleventa.

## Identificadores Screen admitidos (ampliacion)

En `Diagnostico/EjecutarDiagnostico.ps1`, `-Screen` admite:

- `SIN_CONTEXTO` (predeterminado)
- `F1_VENTAS`
- `F3_PRODUCTOS`
- `F2_CREDITOS`
- `CLIENTES`
- `F4_INVENTARIO`
- `COMPRAS`
- `CONFIGURACION`
- `FACTURAS`
- `CORTE`
- `REPORTES`

Es una declaracion manual de la pantalla que el operador ya abrio; se guarda como `screenDeclaredByOperator` en `resumen.json`. No activa botones, pulsa teclas ni navega. Admitir un identificador no certifica cobertura o accesibilidad del modulo ni autoriza operaciones comerciales. Se conservan las restricciones de solo lectura y las verificaciones de PID, ruta del ejecutable y WindowHandle.

Para Inventario, desde la raiz en PowerShell normal, con PID vigente y handle previamente verificado mediante el modo de descubrimiento descrito en el README de Diagnostico:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\EjecutarDiagnostico.ps1 -TargetProcessId NUMERO_PID -WindowHandle NUMERO_HANDLE -Screen F4_INVENTARIO
```

Sustituir ambos marcadores por numeros actuales. El operador debe comprobar manualmente la pantalla; no elevar permisos ni modificar datos para inspeccionarla. Sin WindowHandle se ejecuta solamente descubrimiento de ventanas.

Prueba reproducible del enlace de parametros (extrae el bloque param mediante AST; no ejecuta el cuerpo del inspector):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Herramientas\InspectorEleventa\Diagnostico\ProbarParametros.ps1
```