# Contexto completo para continuar DONDE MONIN

Revision de continuidad: 2026-11-11. Leer este archivo junto a AGENTS.md, RESULTADOS_INSPECCION_UI.md y GUIA_MIGRACION_PC.md. Se trabajo sobre el proyecto existente; los informes previos y sus evidencias se conservaron. No reiniciar el desarrollo ni dar por completado el analisis funcional de Eleventa.

## Objetivo y restricciones

Proyecto universitario PINGESO 1-2026: POS original para tres food trucks, ligeros e independientes. El cliente solicita conservar facilidad de uso y operaciones esenciales, consultar informacion de los otros locales desde computadores y un Mac, y visualizar IVA estimado diario. Productos, inventario, caja, reportes, permisos, respaldo y otras funciones siguen como candidatos que requieren validacion individual. El detalle de trazabilidad esta en 07_REQUERIMIENTOS.md y 08_MATRIZ_COMPARATIVA.md.

Cada local debe poder vender sin internet; conectividad ocasional mediante celular. Propuesta futura: SQLite local, outbox/inbox, UUID, API HTTPS, PostgreSQL administrado y panel web. No requiere todos los POS encendidos. Idempotencia, conflictos y restauracion se describen en 09_ARQUITECTURA_PROPUESTA.md. No existe implementacion ni conexion real de sincronizacion, SQLite, PostgreSQL o panel.

Eleventa es referencia observable, no base de codigo ni entorno de pruebas. No tocar su instalacion, bases, licencias, configuraciones, recursos propietarios o datos. No descompilar, leer memoria comercial, enviar archivos privados ni ejecutar operaciones reales. No elevar permisos, instalar dependencias ni cambiar el sandbox. Solo archivos del proyecto.

## Plataforma y decisiones verificadas

Equipo original: Lenovo C225, AMD E-450, Windows 10 Home 22H2 x64, 2 procesadores logicos, 4 GB RAM segun contexto; memoria utilizable medida ~3,50 GiB. CIM fue denegado; tipo fisico de disco y RAM por modulo no verificados. Muestras de recursos son instantaneas, no benchmarks. Datos de entorno completos en 00_DIAGNOSTICO_ENTORNO.md.

Windows PowerShell 5.1 y Framework Full Version 4.8.09037/Release 533325 presentes. Compiladores csc Framework y Framework64 existen. Windows Forms y UIAutomationClient/Types se cargaron. Se eligio C# con WinForms y plataforma x86 por herramientas existentes y bajo consumo observado. No se detectaron dotnet/git/sqlite3 en PATH; eso no prueba ausencia absoluta fuera de las rutas consultadas. No se instalo software.

VS Code 1.145.3 es editor; Codex CLI 0.167.1 fue verificado. `code` no estaba en PATH de la sesion; el CLI por ruta absoluta funciono para version pero intento escribir logs fuera del proyecto al listar extensiones y fue bloqueado. Apertura grafica/depurador C# no verificados. No hay launch.json ni SDK moderno instalado por este trabajo.

El prototipo compila con el csc legado y referencias del runtime presente, no un targeting pack separado de Framework 4.8. La compatibilidad en un equipo con 4.8 limpio esta pendiente. Ejecutable dependiente del runtime, no self-contained. No cambiar a Electron, .NET moderno o framework pesado sin evidencia y decision explicita.

## Codigo y pruebas existentes

- `Prototipo/src/Core.cs`: productos, lineas, carrito, venta ficticia/recibo, resumen por fecha en memoria. Sin repositorio persistente.
- `Prototipo/src/Program.cs`: MainForm, pestañas Ventas/Resumen, productos ficticios, cantidades 1–999, Agregar/Quitar/Vaciar/Simular venta.
- `Prototipo/tests/Tests.cs`: 19 aserciones comerciales; PASS en primera etapa y repeticion de continuidad.
- `Prototipo/tests/GuiSmoke.cs`: formulario invisible, Agregar/Quitar/Vaciar, raiz UIA y dos hijos directos. PASS historico; no prueba apariencia ni todo el flujo modal.
- `Scripts/Compilar.ps1`, `Probar.ps1`, `ProbarGUI.ps1`, `Ejecutar.ps1`: compilacion/pruebas/ejecucion reproducibles con rutas relativas al script.
- `.vscode/tasks.json` y `settings.json`: tareas locales, UTF-8 y configuracion ligera; ninguna extension requerida para csc.

Precios ficticios CLP enteros con IVA incluido: bruto afecto*19/119, redondeo por venta al peso AwayFromZero; exento ficticio excluido. Diario suma impuestos de ventas redondeadas de la fecha local. No representa impuesto a pagar ni documento tributario. Validacion tributaria y tratamiento real pendientes.

Limitaciones de demo: cerrar pierde todo; Receipt solo conserva agregados, no lineas historicas; resumen se refresca al operar, sin timer de medianoche; sin usuarios, inventario, caja, persistencia, impresion, devoluciones reales ni respaldo. La venta via dialogo modal y la revision visual requieren operador. No usar comercialmente.

## Eleventa: evidencia actual

Registro local: MonoCaja 5.00.29.1881; ejecutable Abarrotes.exe FileVersion 5.0.29.18. Instalacion autorizada identificada en Program Files (x86)/AbarrotesPDV. Nuevo diagnostico nativo logro corroborar la ruta del proceso con permisos limitados. No se inspeccionaron bases ni recursos privados.

El bloqueo anterior ya tiene explicacion concreta: en la misma sesion 4, el inspector corre en un escritorio CodexSandboxDesktop distinto de Default y con token restringido Medium; Eleventa corre elevado High. EnumWindows y UIA del escritorio de Codex no encuentran ventanas del PID objetivo. No implica que el programa este cerrado ni que UIA no funcione con Eleventa. No se ha probado un mapa de controles desde Default.

Se agregaron `Herramientas/InspectorUI/Continuidad/ConsultaWindows.cs` y `EjecutarConsulta.ps1`: consulta nativa original, tokens sin identidad personal, escritorios, ventanas solo por PID y recorrido UIA opcional sobre handle seleccionado/verificado. Salidas unicas en Evidencias, supervisor 20s. No cambiar escritorio/hacer impersonacion/elevacion. El inspector anterior permanece intacto como evidencia de su etapa.

`INVENTARIO_FUNCIONAL_ELEVENTA.md` separa observacion local, historial oficial 5.00.29, manual actual de familia 5 y pendientes. Se encontro historial oficial con 5.00.29 fechada 30/03/2023; no manual oficial fijado al build 1881. No atribuir funciones posteriores (Cheque/Transferencia 5.10, MercadoPago/presto 5.50) ni atajos de eleventa 6 a esta instalacion.

## Organizacion y evidencia

Informes 00–11 + README_PROYECTO, ESTADO_DESARROLLO y SIGUIENTES_PASOS son antecedentes preservados. Los cinco documentos nuevos solicitados son este contexto, INVENTARIO_FUNCIONAL_ELEVENTA, RESULTADOS_INSPECCION_UI, GUIA_MIGRACION_PC y AGENTS. AUDITORIA_DIRECTORIO_MIGRACION complementa la seleccion de archivos. Evidencias originales tienen datos tecnicos del equipo y no deben distribuirse publicamente sin revision.

`Evidencias/Continuidad_20261111` contiene hashes iniciales, nuevas consultas de lectura, pruebas repetidas y auditoria. Las rutas, sesiones y PID son datos de esta maquina; no usarlos como configuracion del PC nuevo. El paquete en Migracion es una copia seleccionada con sustituciones documentadas, sin alterar originales. Verificar su hash antes de moverlo.

## Orden para la siguiente sesion

1. Leer AGENTS y estos informes; verificar integridad y entorno, sin reinstalar ni regenerar el proyecto.
2. Ejecutar pruebas de dominio en el PC nuevo; recompilar con herramientas existentes si estan presentes. Si faltan, explicar alternativa y pedir autorizacion antes de instalarlas.
3. Mantener abierto el pendiente de captura interactiva en el equipo que tiene Eleventa. La ausencia de Eleventa en el PC nuevo no bloquea pruebas del POS propio.
4. Completar etiquetas/estructura anonima y matriz solo con evidencia; no usar un manual actual como comprobacion de build exacto.
5. Validar alcance con cliente antes de agregar persistencia/inventario/caja y sincronizacion. Proxima base tecnica sugerida: repositorios SQLite, snapshots de venta, transacciones, migraciones y restauracion, con proveedor autorizado.

El proyecto esta preparado para trasladar fuentes y documentacion; la compatibilidad del PC destino y el inventario funcional completo siguen pendientes de verificacion. No declarar terminado ese inventario ni aprobados todos los candidatos.
