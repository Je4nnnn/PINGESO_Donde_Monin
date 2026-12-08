# Estado de desarrollo — 2026-11-11

| Fase | Estado real |
|---|---|
| 0 diagnostico | Completado con limitaciones CIM, disco fisico y herramientas fuera de PATH |
| 1 VS Code | Configuracion local y tareas preparadas; apertura GUI/extensiones completas pendientes |
| 2 Eleventa | Instalacion/metadatos verificados; proceso llamado Abarrotes y recursos medidos, ruta del proceso no accesible; asociacion inferida y dependencias activas no verificadas |
| 3 accesibilidad | Inspector original creado, sintaxis y rechazo seguro probados; mapa Eleventa bloqueado sin ventana accesible |
| 4 requisitos | Borrador y matriz elaborados, no aprobados por cliente |
| 5 arquitectura | Propuesta offline-first terminada; sin despliegue ni sincronizacion real |
| 6 prototipo | Implementado y ejecutable generado, datos ficticios en memoria |
| 7 pruebas | Compilacion, 19 pruebas logicas, 3 comprobaciones de botones y UIA basica propia PASS; apariencia manual pendiente |
| 8 continuidad | Informes, guias, evidencias y siguientes pasos generados |

Funciones propias verificadas: reglas de cantidades/precios, carrito, totales, IVA afecto/exento, venta simulada a nivel de dominio y resumen diario separado por fecha. La UI prueba Agregar/Quitar/Vaciar. Venta via dialogo y apariencia quedan pendientes. No hay persistencia, usuarios, inventario, caja, exportaciones ni sincronizacion.

Herramientas usadas: PowerShell 5.1, registro Windows, DriveInfo, GlobalMemoryStatusEx, Get-Process/Get-Service, VersionInfo, csc Framework, Windows Forms y UI Automation. Web consultada solo con consultas tecnicas publicas; no se enviaron archivos del cliente. Fuentes enlazadas en informes. VS Code instalado 1.145.3; Codex CLI 0.167.1. No se detectaron dotnet/git/sqlite3 en PATH. Framework presente 4.8.09037/Release 533325. No se instalaron dependencias.

Ejecutables generados: DondeMonin.exe, Tests.exe y GuiSmoke.exe, todos en `Prototipo/bin`. No son autocontenidos. Requieren runtime Framework; pruebas exactas en 4.8 limpio pendientes. SDK, depurador C#, proveedor SQLite y servicios centrales no agregados. El proyecto se puede editar sin extensiones y compilar con csc existente.

Decision: usar WinForms/x86 por disponibilidad local y bajo consumo observado (una muestra ~19,7 MiB), separar dominio de UI, mantener demo en memoria y proponer persistencia/transportes como adaptadores posteriores. La arquitectura evita que la venta dependa de internet y exige IDs estables/outbox/idempotencia central.

Limitaciones: GUI no revisada visualmente; sin mapa accesible de Eleventa; resumen se refresca con operaciones, sin timer de medianoche; sesion pierde ventas al cerrar; registros Receipt solo guardan agregados de demo, no lineas historicas; no objetivos de rendimiento certificados ni durabilidad. No apto para operacion comercial.

Archivos generados: todos los informes 00_DIAGNOSTICO_ENTORNO.md a 11_GUIA_EJECUCION_VSCODE.md, README.md, README_PROYECTO.md, este estado, SIGUIENTES_PASOS.md; configuracion .vscode; fuentes y pruebas Prototipo; Scripts; inspector y README; evidencias JSON/TXT y manifiesto. Consultar manifiesto para lista final.
