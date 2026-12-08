# ALFA 0.8 — arquitectura, conflictos y seguridad

16/11/2026. Implementación original, solo laboratorio autorizado. Complementa R1/R2 sin sustituirlos. Solicitado: tres POS offline y administración Mac. Implementado: envío diferido de ventas ficticias, consolidación local y cliente HTML de consulta. Propuesto para producción futura: HTTPS/API endurecida/PostgreSQL, custodia persistente de credenciales e inbox de cambios. No confundir estas categorías.

## Flujo implementado

```mermaid
flowchart LR
 A[FoodTruck01 SQLite] --> W[Worker separado del POS]
 B[FoodTruck02 SQLite] --> W
 C[FoodTruck03 SQLite] --> W
 W -->|HTTP loopback autenticado| S[API de laboratorio]
 S --> D[SQLite central privada]
 N[Navegador administrador] -->|Rol ADMIN| S
```

Cada perfil usa el SaleStore C# de ALFA07, extendido de forma aditiva. `Outbox.Capture` corre después de impuestos/pagos/stock/auditoría y ANTES del mismo COMMIT. Si falla insertar outbox, también se revierte la venta. No hay HTTP, espera de conexión ni consulta central en el proceso de venta. Un worker Python separado lee lotes de máximo 50; solo abre transacciones locales breves para estados/ACK. Las llamadas de red ocurren con la conexión SQLite local cerrada. Contención de disco sigue pudiendo provocar BUSY local; no es dependencia de internet.

Operación desconectada sin caducidad artificial de licencia/token en el POS. La capacidad real depende de disco, backups, energía y mantenimiento; una prueba corta no acredita años de operación. Las credenciales de sincronización no autorizan ni bloquean ventas offline.

## Esquema y contrato de ventas v1

`sync_installation`: slot único, device_id UUID, truck_id UUID, etiqueta FoodTruck01/02/03. Identidad asignada explícitamente solo a perfil sin ventas, una vez. UPDATE/DELETE rechazados por triggers. No deducir origen de ventas históricas legadas ni enrolar copias de perfiles del cliente.

`sync_outbox`: sequence INTEGER AUTOINCREMENT, event_id UUID UNIQUE, device_id, truck_id, reference UUID de venta UNIQUE, type SALE_CONFIRMED, schema_version=1, occurred_utc, payload UTF-8, SHA-256 de los bytes, state, attempts, next_attempt_utc, last_error_code, acknowledged_utc y central_receipt. El próximo intento se guarda como segundos Unix UTC; los otros tiempos son ISO-8601 UTC. Envelope y payload no pueden cambiar ni borrarse por el adaptador; los estados sí. La secuencia es por base/dispositivo, no una hora global.

Payload permitido por lista cerrada: total CLP entero; líneas con código, precio, cantidad, tratamiento y tasa congelados; fecha comercial Chile congelada con `Pacific SA Standard Time` del SO. Excluye nombres libres, operadores, razones, tablas admin_users, contraseñas, hashes/sales de usuarios, respaldos y journals. El SHA verifica consistencia, no autentica por sí solo: la credencial autentica al emisor. El servidor también verifica UUID, versión, origen vinculado, tamaños, cantidades, suma, clasificación, fecha UTC y cercanía de fecha comercial. No modifica precios históricos cuando cambia catálogo.

`POST /api/event`: rol DEVICE ligado a un único origen; transacción central única para inbox/evento y recibo durable. UNIQUE(event_id), UNIQUE(device_id,sequence), UNIQUE(truck_id,reference). Mismo envelope y mismo payload devuelve el recibo anterior. Mismo UUID con cualquier campo distinto, otra referencia con misma secuencia, esquema inválido o suplantación: HTTP 409, error técnico visible, sin materializar cambios. El efecto consolidado se deriva del inbox inmutable; no existe doble tabla de totales que pueda quedar a medio actualizar.

ACK contiene event_id, payload_hash y receipt UUID. El worker valida los tres antes de confirmar localmente. Caída tras commit central pero antes de ACK: local sigue PENDING y reenvía el mismo UUID. Caída después de ACK antes de persistirlo: misma resolución. Transporte al menos una vez; efectos idempotentes, no promesa de transporte exactamente una vez.

PENDING → ACKNOWLEDGED; error transitorio conserva PENDING, incrementa attempts y agenda `min(300,2^attempts)` segundos más jitter 0–0,999s, con tope en el exponente. Errores 400/401/403/409 van a FAILED_REVIEW y detienen ese envío. No editar payload ni generar otro UUID para superar conflictos. No hay resolución automática/reenvío de FAILED_REVIEW en esta entrega: requiere diagnóstico y una futura herramienta de resolución auditada. El estado conocido central se informa por `/api/status` y tiene su propia fecha; cero pendientes conocido no garantiza cero pendientes actuales cuando el origen está desconectado.

`GET /api/report`: solo ADMIN. Consulta consistente, total y ventas por origen, diario/mensual por fecha comercial congelada, última conexión exitosa, pendientes conocidos con fecha e historial de los últimos 100 rechazos centrales. No se ofrece historial de errores de transporte offline en la web: quedan en last_error_code/attempts de la outbox local; su exportación acotada está pendiente. IVA: suma por venta y grupo de tasa, redondeo AwayFromZero al peso, afecta/exenta/sin clasificar; no impuesto a pagar, no declaración ni documento tributario. No calcular impuesto sobre sin clasificar. El panel siempre advierte datos de sincronización anterior y realtime=false.

## Conflictos y ampliación futura

| Entidad | Regla explícita propuesta / comportamiento actual |
|---|---|
| Venta confirmada | Inmutable; rechazar identidad reutilizada con contenido distinto. Corrección futura como operación nueva referenciada, nunca UPDATE de precios históricos. |
| Producto | UUID global y revisión esperada. Dos cambios sobre misma revisión: REVIEW, conservar ambas propuestas y decidir explícitamente. No last-write-wins. Catálogo remoto no se descarga ni aplica en 0.8. |
| Precio | Versión futura con vigencia para ventas nuevas; desacuerdo requiere ADMIN y revisión. Ticket ya congelado mantiene cotización según reglas actuales. Nunca recalcular ventas recibidas. |
| Inventario | Movimientos por producto y local, UUID únicos, no sustituir saldos ni sumar existencias de carros diferentes. Conteos/ajustes concurrentes: conciliación física y evento correctivo auditado. No replicar stock operativo en esta entrega. |
| Configuración | Separar dispositivo (periféricos, rutas, usuarios) de catálogo/política global. Claves globales con revisión optimista y aprobación explícita; nunca sincronizar usuarios/credenciales locales. No aplicar preferencias remotas automáticamente. |
| Cajas/cortes | Origen/turno independientes, eventos inmutables y conciliación separada; no convertir un corte en venta ni mezclar fondos de locales. Permanecen locales en 0.8. |
| Relojes / orden | occurred_utc declarado no prueba orden de llegada ni reloj correcto. Secuencia durable + identidad. No rechazar venta válida solo porque llegó tarde; fechas anómalas requieren revisión futura. |
| Copia/restauración | Reenvío con mismos UUID se deduplica. Clon activo con secuencia/referencia diferentes se rechaza. Restaurar en cuarentena; verificar outbox, recibos y secuencia antes de habilitar. No regenerar identidad automáticamente. |

El modelo de API central futura mantiene las mismas restricciones UNIQUE en PostgreSQL, inbox + materialización + recibo en una transacción. Los eventos de caja, inventario, catálogo y configuración exportable deberán capturarse en SUS transacciones, con contratos minimizados propios; **no están implementados** en el transporte v1 de ventas. La descarga de cambios requiere inbox local y cursor aplicados atómicamente, además de resolución explícita de conflictos. No presentar reglas propuestas como bidireccionalidad ya operativa.

## Seguridad actual y remota futura

API y web solo bind 127.0.0.1, Host exacto, sin acceso a archivos, sin endpoint SQL, sin CORS permisivo. No escucha en LAN. Transporte HTTP permitido exclusivamente en este laboratorio loopback. Worker rechaza URL remota, proxies del entorno y redirecciones; no puede llevar Bearer a un host redirigido. Requests acotados a 128 KiB, payload 64 KiB, timeout de red 3s. Los recursos de http.server no constituyen un servidor endurecido para internet.

Tres tokens aleatorios criptográficos independientes DEVICE, rol ligado al origen; ADMIN distinto, sin derecho de ingestión. Se comparan hashes con hmac.compare_digest. Credenciales de dispositivo solo en memoria de sesión; SQLite central conserva hashes, rol, activo y revisión. Clave humana web: mínimo 20 caracteres, PBKDF2-SHA256 200000, sal aleatoria pública por laboratorio, derivación en navegador WebCrypto y en la consola; token derivado solo en memoria, no URL/localStorage/cookie. No hay clave predeterminada ni tokens en fuentes o evidencias. Cada nueva sesión explícita renueva las tres credenciales y ADMIN; no es inscripción persistente de equipos físicos.

Revocar con `python -B Alfa08/Integracion/lab.py revoke RUTA_LAB --subject FoodTruck01` (también admin); invalida siguientes peticiones. La API audita aceptaciones, consultas, revocación y rotación, sin payloads/credenciales. No existe garantía frente a propietario del filesystem ni auditoría inviolable frente a él. No hay sesión web expirable por tiempo/MFA/rate limit integral: límites pendientes antes de cualquier acceso remoto.

DPAPI falló en el entorno restringido al comenzar la integración. Se preservó el intento y se eligió memoria efímera, sin archivo de secretos ni cambio de permisos. Custodia persistente individual por instalación es **diseñada, NO VERIFICADA**: Windows DPAPI CurrentUser o almacén equivalente, ACL mínima, inscripción de un solo uso y claves distintas por dispositivo, almacenamiento protegido del servidor. Rotación con credenciales superpuestas durante plazo corto, revocación inmediata central, reautenticación administrativa y auditoría. Revocar sync no impide vender offline; la política de negocio ante equipo perdido debe validarse.

Antes de remoto: servicio de producción distinto, HTTPS obligatorio con TLS validado, nunca aceptar cualquier certificado; endpoint HTTPS configurado explícitamente, secretos fuera de repo/logs, scopes por instalación y roles ADMIN/consulta/auditor. PostgreSQL privado con usuario de mínimo privilegio; no exponer puerto de base a internet. Probar autorización, expiración, revocación, replay, tamaños, rate limit, rotación, recuperación y logs redactados. Sincronización y backups independientes, cifrado de respaldo y restauración de prueba; RPO/RTO definidos con cliente. No se implementó ni desplegó este entorno futuro.
