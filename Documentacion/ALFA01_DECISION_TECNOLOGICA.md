# ALFA 0.1 — decision tecnologica previa a implementacion

Revision 11/11/2026. Autorizacion U: iniciar alfa incremental con datos ficticios; Go queda definitivamente descartado y no se reutiliza. Su historial permanece como antecedente archivado, no candidato. La confiabilidad precede a apariencia o numero de funciones. No reemplazar el POS comercial.

## Auditoria del C# existente

Core.cs: Product valida nombre/precio positivo entero; Line valida producto y cantidad 1–999. Son ideas originales reutilizables, junto con calculo por lineas, pero requieren identificador estable, limites monetarios, checked y snapshots inmutables. No reutilizar Receipt publico sin invariantes, resumen basado solo en memoria ni Register.Sell: crea UUID tardio, guarda solo agregados, vacia antes de cualquier persistencia y pierde todo al cerrar. No tiene idempotencia, transacciones o reconciliacion de resultado incierto.

Program.cs: controles WinForms y disposicion compacta son referencia propia reutilizable, no el manejador Simular venta ni el acoplamiento UI/Register. Separar presentacion y aplicacion, no declarar registrada una venta por mostrar un dialogo. El resumen acoplado al reloj, el catalogo sin codigo y manejo parcial de excepciones necesitan cambio. Tests.cs contiene 19 aserciones utiles de demo; no prueba disco, commit, reinicio o concurrencia. La regla IVA 19/119 es estimacion de demo, no criterio tributario aprobado. ALFA 0.1 prueba totales y persistencia; no incorpora nuevas reglas comerciales/impuestos.

## Decision provisional y alternativas

| Opcion | Decision para ALFA 0.1 | Motivo / limite |
|---|---|---|
| C# + WinForms x86 + Framework existente | Candidata elegida para laboratorio si pasa la sonda y pruebas | Arranque simple, sin navegador/servicios, controles presentes, conserva experiencia del prototipo; no prueba rendimiento Lenovo |
| C# con .NET LTS moderno | Candidato futuro de distribucion, no instalado aqui | Evaluar soporte de SO/CPU, SDK/proveedor/licencia y medir; no instalar por iniciativa propia |
| WPF | No adoptar en esta alfa | No hay comparacion medible que justifique migrar; requiere evaluar renderizado/driver del Lenovo |
| WebView/Electron | No adoptar en esta alfa | Agrega motor/runtime y consumo sin beneficio requerido demostrado |
| Go anterior | DESCARTADO por U | No se reusa codigo, contratos o artefactos; se conserva historial sin ejecutarlo |

Se encontro winsqlite3.dll x86/x64 del sistema, FileVersion 3.43.2, compilador Framework x86 y runtime Release 533325 / 4.8.09037, Windows 10 Pro 22H2 19045.6466 en el PC actual Intel. No confundir con AMD E-450/4GB del Lenovo historico. No hay dotnet ni sqlite3 en PATH; no se encontro proveedor administrado empaquetado en el proyecto.

Para esta alfa de laboratorio se permite un adaptador original minimo a la API SQLite de Windows, **solo tras una sonda x86 real** de version, crear/insertar/commit/reabrir en archivo ficticio. ABI winsqlite3 usa StdCall, no asumir Cdecl. Cargar exclusivamente desde System32 mediante DefaultDllImportSearchPaths. Sin descargar DLL, NuGet o copiar componentes de Eleventa. Es deuda explicita de interoperabilidad: no equivale a adoptar un proveedor de distribucion mantenido. La version SQLite depende de actualizaciones de Windows; no se declara segura o actualizada por existir. Si falta simbolo/pragmas o sonda falla, bloquear implementacion persistente; no simular almacenamiento.

## Modulos propuestos

```mermaid
flowchart LR
  UI[Interfaz WinForms provisional] --> APP[Servicio de confirmacion y recuperacion]
  APP --> DOM[Dominio de venta inmutable]
  APP --> PORT[Contrato ISaleStore]
  SQL[Adaptador SQLite local] --> PORT
  APP --> INT[Solicitud pendiente durable]
  APP --> LOG[Registro tecnico local]
  BK[Respaldo y restauracion aislada] --> SQL
  SYNC[Puerto futuro de sincronizacion sin implementar] -.-> PORT
```

Una aplicacion local modular, sin servicios remotos. Dominio no conoce WinForms/SQLite. Venta y lineas historicas se guardan en una transaccion. Catalogo ficticio con codigos; dinero CLP entero con limites y aritmetica checked. UUID de solicitud estable antes de intentar guardar; misma clave y mismo contenido devuelve la venta existente, misma clave con contenido distinto se rechaza. No generar otra clave para reintentar un resultado incierto.

Guardar primero una solicitud local pendiente con flush; intentar transaccion SQLite; confirmar UI solo despues de COMMIT y verificacion del recibo. Un error no vacia el carrito ni declara registrada la venta. Tras reinicio, reconciliar la solicitud con su UUID; una venta ya guardada se recupera sin repetir. Una solicitud sin commit puede reintentarse o abandonarse explicitamente; no completar automaticamente al arrancar. Bloquear edicion mientras haya solicitud pendiente. Una sola instancia por perfil mediante lock de archivo; SQLite conserva restriccion unica como defensa adicional.

DELETE journal + synchronous=EXTRA, foreign_keys ON y busy_timeout acotado; comprobar valores, nunca OFF. Preferencia conservadora para primer escritor unico; WAL/FULL queda alternativa a medir, no cambiar por velocidad sin prueba. Respaldar con Backup API, verificar integridad y restaurar a **otro perfil nuevo**, nunca reemplazar base activa o regenerar una base corrupta silenciosamente. Sync queda sin implementar: no red, outbox ni servicios remotos en 0.1.

## SO, runtime y distribucion

La ejecucion tecnicamente compatible no basta para distribucion segura. El soporte de Framework depende del SO y sus actualizaciones; Windows 10 termino soporte ordinario el 14/10/2025. Confirmar elegibilidad/licencia, inscripcion ESU aplicable y parches vigentes por cada PC; aqui no se verifico ESU. Windows 11 exige CPU admitida, TPM2 y Secure Boot: no asumir que el Lenovo cumple ni eludir requisitos. Si el equipo no tiene una via soportada y mantenible, limitarlo a laboratorio y planificar reemplazo, no prometer produccion por usar software ligero.

Fuentes oficiales consultadas mediante consultas genericas, sin enviar archivos privados:

- [Ciclo de Framework](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-framework): soporte ligado al SO; Framework 4.8.1 sigue siendo componente Windows.
- [Fin de soporte ordinario Windows 10](https://support.microsoft.com/en-us/windows/deployment/updates-lifecycle/windows-10-support-has-ended-on-october-14-2025): revisar ESU vigente y condiciones, sin asumir cobertura local.
- [Requisitos Windows 11](https://learn.microsoft.com/en-us/windows/whats-new/windows-11-requirements).
- [SQLite del sistema / proveedores](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/custom-versions).
- [ABI winsqlite3 documentada por proveedor abierto](https://github.com/ericsink/SQLitePCL.raw/blob/master/src/SQLitePCLRaw.provider.winsqlite3/Generated/provider_winsqlite3.cs): se consulto la convencion de llamada, no se incorporo su implementacion.
- [Pragmas de durabilidad](https://sqlite.org/pragma.html) y [limites de atomicidad/hardware](https://sqlite.org/atomiccommit.html).
- [Backup API](https://sqlite.org/c3ref/backup_finish.html).

Produccion requerira ademas actualizacion y procedencia de dependencias, versionado de esquema, instalacion/actualizacion reversible, permisos/destino de datos, soporte y restauracion comprobada. No se instala, actualiza, despliega o cambia el SO en esta tarea.
