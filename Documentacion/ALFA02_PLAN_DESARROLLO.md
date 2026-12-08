# DONDE MONIN — plan ALFA 0.2

Fecha: 14/11/2026. Alcance autorizado: pantalla propia de Ventas e integración local ficticia. Prioridad: preservar confirmación durable, idempotencia y recuperación. No es software aprobado para cobrar.

## Protección previa

Se conserva Alfa01 completa en su ubicación; perfil manual no se abre con SQLite ni se usa en pruebas. Fuentes, pruebas, scripts, herramientas, configuración, README, build auditado y cuatro informes se copiaron a `Evidencias/Alfa02_Desarrollo_20261114_005828_ba0af0ffcf604bc99c4eb6427c5c8376/ALFA01_Recuperable`. `snapshot_sha256.json` permite verificar la copia; `protegidos_antes.json` cubre archivos anteriores de Alfa01, Prototipo y documentación raíz de Documentacion. Se preservan logs/resultados anteriores.

Se ejecutó el ReliabilityTests.exe de la copia: 83 PASS, salida 0, datos nuevos en BaselineOriginal. El desarrollo ocurre en `Alfa02`, sin perfiles ni builds copiados desde la base manual. El snapshot no incluye bases activas: los perfiles originales permanecen en Alfa01, con hashes controlados.

## Arquitectura auditada

| Responsabilidad | Componente existente | Decisión |
|---|---|---|
| Interfaz | UI/Program.cs y MainForm | Nueva implementación en DondeMonin.Alfa02.UI; ventana anterior conservada como fixture de regresión |
| Reglas de producto/línea/total | Domain/Sale.cs | Copia idéntica; cálculo CLP entero, límites e inmutabilidad existentes |
| Confirmación | Application/Checkout.cs | Copia idéntica; solicitud antes de SQL y recibo después del commit |
| Persistencia | Persistence/Sqlite.cs, SaleStore.cs, ProfileData.cs | Copias idénticas; esquema v1, nombre alfa01.sqlite conservado dentro del perfil nuevo |
| UUID e idempotencia | Checkout, SaleRequest, SaleStore | Copias idénticas; no nueva ruta de escritura |
| Recuperación | Infrastructure/Profile.cs: IntentJournal/ProfileLease | Copia idéntica; misma pendiente y exclusión de instancia |
| Respaldos | Recovery/SqliteBackup.cs | Copia idéntica; restauración solo a destino nuevo |
| Errores | ErrorLog y StorageException | Copias idénticas; mensajes de incertidumbre en nueva UI |

El acoplamiento existente de UI al servicio es por ISaleStore, Checkout e IBackupService. El namespace histórico Alfa01 se conserva para verificar identidad de los servicios; no implica acceso al perfil anterior. No se cambia Framework/SQLite ni se incorpora red. Se añade DraftTicket en aplicación, sin referencias WinForms: prepara modificaciones sobre copias y delega toda validación/total a SaleLine/SaleRequest. Evita replicar cálculo y evita dejar un carrito inválido al rechazar un límite.

## Diseño y trazabilidad

Referencia: INFORME_ESTRUCTURAL_CONSOLIDADO y MAPA_GENERAL_ELEVENTA, rama F1_VENTAS. Evidencia histórica: barra/paneles superiores, campo candidato, tabla central y acciones inferiores. Es evidencia estructural, no prueba de etiquetas ni reglas. El usuario solicita explícitamente código, búsqueda, seis columnas y teclado: estas funciones son requisitos de este incremento, no funciones deducidas del árbol comercial.

Diseño original con controles nativos, colores/estilos propios y sin recursos comerciales: barra compacta Ventas, aviso de laboratorio, código/cantidad/Enter, búsqueda F3, ticket (código/descripción/precio/cantidad/importe), edición de cantidad seleccionada, quitar, vaciar con confirmación por defecto No, total destacado y Cobrar prueba F12. Se mantienen historial de últimas 20 ventas, solicitud pendiente, respaldo y logs. El cobro solo registra una venta ficticia; no recibe pagos ni genera documentos.

Objetivo de disposición: 1366×768; validar también ventanas 1024×768 y 800×600 mediante geometría y capturas propias. Apariencia con escalado/DPI/hardware real y uso con Don Marco requieren validación humana. Atajos propuestos se documentarán y no se atribuyen a Eleventa.

## Incrementos y puerta de regresión

1. Proteger y ejecutar baseline antes de tocar código (completado).
2. Implementar un solo incremento de pantalla/borrador e integración; compilar y ejecutar suite original sin editarla, más pruebas específicas de nueva UI.
3. Ejecutar complemento de auditoría (1.000 ventas/restauración y caídas) sobre los servicios copiados. Corroborar hashes de servicios respecto de Alfa01 y bases anteriores intactas.
4. Corregir cualquier fallo antes de sumar alcance; conservar cada ejecución fallida. Registrar resultados, ejecutable y pendiente de validación con cliente.

La suite original usa un ListBox de la ventana anterior; sustituir sus expectativas para que pase con una tabla falsearía su conservación. Se compilará sin cambios con la ventana anterior como fixture y los servicios de Alfa02. La pantalla entregada tendrá una suite propia que verifica sus controles y su integración con los mismos servicios. Esta distinción debe figurar en resultados.

No se agregan inventario, IVA nuevo, facturación, pagos, sincronización ni panel remoto. Siguen abiertos los límites de energía/I/O físico, respaldo independiente y uso prolongado del informe ALFA01_AUDITORIA_CONFIABILIDAD. Este incremento no los declara resueltos.
