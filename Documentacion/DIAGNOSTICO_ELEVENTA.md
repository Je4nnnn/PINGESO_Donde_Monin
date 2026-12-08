# Diagnóstico actual de Eleventa

| Propiedad | PC destino observado | Lenovo, evidencia histórica B |
|---|---|---|
| Registro MonoCaja | 5.50.05.2517 | 5.00.29.1881 |
| FileVersion Abarrotes.exe | 5.50.5.25 | 5.0.29.18 |
| Tamaño ejecutable | 51.703.568 bytes | 45.732.880 bytes |
| Ruta verificada por API limitada | C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe | Misma ruta histórica |
| Proceso de muestra | PID 20648, sesión 1 | PID 7756, sesión 4; no reutilizar |
| Escritorio inspector | Default | CodexSandboxDesktop histórico |
| Integridad inspector/objetivo | Medium / High | Medium restringido / High |
| UIA | 1 ventana coincidente; árbol Window → TitleBar | Cero ventanas en escritorio inspeccionado |

Proceso previamente abierto, nunca iniciado ni detenido por esta revisión. WorkingSet inicial 86.646.784 bytes (~82,6 MiB); CPU acumulada 24,359375 s, no porcentaje. Muestra adicional en `Evidencias/Consolidacion_20261111_020045/recursos_eleventa.json`, sin carga comercial controlada; no es benchmark ni comparación equivalente de rendimiento con Lenovo.

Metadatos de primer nivel muestran fbclient/gds32/ib_util Firebird 2.0.3.12981 y bibliotecas OpenSSL 1.0.2s; no se verificó carga efectiva ni se abrió una base. Utilidades de respaldo, soporte, firewall y actualización no ejecutadas. Sin lectura de módulos de memoria, configuración, claves o licencias.

Consulta E valida PID/ruta y enumera ventanas sin títulos. Seleccionada ventana principal verificada 2230040; solo aparecen Window y TitleBar, sin botones, tablas, menús ni etiquetas comerciales. Window informa offscreen=true aunque Win32 visible=true: no inferir que esté listo para interacción o que falten módulos. La causa exacta (integridad, estado de ventana o proveedor) no está aislada. No elevar ni alterar Eleventa.

El catálogo real importado se considera presente por declaración U, no por consulta a bases o lectura de productos. No se intentó comprobarlo extrayendo nombres/precios. Uso comercial y respaldo recuperable no acreditados; no hay entorno separado certificado.

El [historial oficial](https://descargas.eleventa.com/HistorialCambios-Produccion.html) distingue 5.00 de 5.10 y 5.50; documenta Transferencia/Cheque en 5.10 y MercadoPago/presto en 5.50. La página consultada muestra hasta 5.50.04; no acredita el sufijo exacto 5.50.05.2517. No se asignan esas capacidades a la instalación por la versión sola.

## Capacidades de inspección

No hay herramienta dedicada de Computer Use/control de escritorio expuesta para esta sesión. Tener ejecución local no demuestra control seguro de ventanas. UIA/.NET y EnumWindows funcionan para consulta limitada; no se usaron acciones, foco, teclas o clics. MSAA es alternativa evaluada, sin prueba contra Eleventa. Win32 puede aportar jerarquía sin contenido; no se usó WM_GETTEXT ni lectura de campos. Inspect.exe ya existe en Windows Kits/10/bin/10.0.26100.0, variantes x86/x64/arm64; no se abrió para evitar capturar propiedades libres de otras aplicaciones. No se instaló nada.

[Microsoft documenta Inspect con UIA y MSAA](https://learn.microsoft.com/en-us/windows/win32/winauto/inspect-objects) y las [restricciones de seguridad UIA](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-security-overview). Son contexto técnico, no diagnóstico concluyente de esta ventana. Continuación: operador presenta una pantalla sin operación activa y sin datos sensibles, consulta normal no elevada; si persiste árbol mínimo, documentar manualmente etiquetas genéricas y contexto. No automatizar navegación a ciegas.
