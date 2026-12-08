# ALFA 0.8.1 — seguridad y limitación de credenciales

16/11/2026. Solo laboratorio local con datos ficticios. Ningún servicio contratado o desplegado; no instalación, elevación, cambio de firewall, impersonación ni modificación de políticas del equipo.

## DPAPI: observado y no demostrado

0.8 informó DPAPI_FAILED sin código nativo. En 0.8.1, `Integracion/security_probe.py` declara firma Win32, usa exclusivamente 32 bytes aleatorios en memoria, CurrentUser y CRYPTPROTECT_UI_FORBIDDEN, consulta GetLastError y libera buffers. Resultado del entorno actual: protect_ok=false, protect_win32_error=2; no se llegó a descifrar ni se persistieron bytes de prueba/credenciales. Evidencia `Evidencias/Alfa081_Auditoria_20261116_191218_05f5d3582d394e34a3918d343e9ce5b2/dpapi_probe.json`.

Microsoft documenta que DPAPI normalmente vincula protección al usuario y equipo, y que debe inspeccionarse GetLastError cuando falla. El código observado no demuestra por sí solo que la causa sea el sandbox, un perfil ausente o falta de permisos: **causa raíz NO VERIFICADA**. No se inspeccionaron almacenes de claves personales ni se cargaron perfiles/token alternativos para intentar corregirlo. [CryptProtectData oficial](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata).

La documentación de ProtectedData contempla fallos relacionados con el contexto/perfil de usuario. Esa posibilidad es contexto técnico, no diagnóstico probado del equipo. No se recomienda elevar, impersonar o eludir restricciones. Custodia persistente mediante DPAPI CurrentUser queda pendiente de prueba en una consola normal autorizada y posterior procedimiento de enrolamiento/recuperación. [ProtectedData oficial](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata?view=netframework-4.8.1).

## Estrategia implementada sin secretos persistentes

Cada sesión explícita crea tokens criptográficamente aleatorios independientes para FoodTruck01/02/03, ligados a device/truck previamente enrolados en el laboratorio. Solo memoria del proceso coordinador/worker; SQLite central conserva hashes SHA-256 de tokens de alta entropía, rol, activo, revisión y vencimiento. No tokens en código, comandos, URL, archivos, Git, logs ni evidencias. No existe archivo de secretos sin protección como fallback.

ADMIN: clave elegida al iniciar, 20–128 caracteres, captura getpass oculta; si getpass advierte entrada no oculta, falla antes de utilizarla. PBKDF2-SHA256 200000, sal aleatoria por laboratorio; navegador WebCrypto y consola derivan el mismo token. Página conserva token en memoria, sin localStorage/cookies ni URL. Base solo hash del derivado. ADMIN vence en 900s; instalaciones en 86400s. Reiniciar sesión renueva, sin cambiar ventas ni UUID. Python no garantiza borrado físico de todas las copias temporales en memoria; no se ofrece seguridad frente a malware/administrador del mismo equipo.

Autorización: DEVICE ingiere únicamente su origen y no consulta administración. ADMIN consulta y no ingiere. Comparación de hashes constante, roles/activo/vencimiento comprobados en backend. Revocación invalida nuevas peticiones, preserva operaciones offline y aparece en el panel. Sesión nueva NO reactiva instalaciones revocadas. Reinscripción local explícita invalida token anterior, deja expiración cero y requiere otra sesión. Renovar no reintenta FAILED_REVIEW automáticamente.

Puerto reservado antes de rotar credenciales; Windows SO_EXCLUSIVEADDRUSE y sin SO_REUSEADDR evitan un segundo servidor en el mismo puerto. Verificado que una segunda consola falla sin invalidar la activa. No presentarlo como frontera frente al propietario del proceso/equipo.

Configuración no secreta: carpeta de laboratorio validada dentro de Alfa081, puerto local configurable por script, host fijo 127.0.0.1. No ruta arbitraria de base en API. Falta de SQLite existente se rechaza en vez de crear una base vacía silenciosamente. No se copian perfiles del cliente ni se conectan los tres equipos reales.

## API y navegador

Bind exclusivo loopback, Host exacto, sin exposición de archivos/SQL ni CORS permisivo. Requests máximo128 KiB, payload UTF-8 máximo64 KiB, timeout3s y máximo16 handlers simultáneos. Validación cerrada por tipo de evento y rangos. Respuestas de ACK acotadas. Proxy de entorno y redirects deshabilitados en el cliente; URL con usuario/contraseña/path/query/fragmento o host remoto se rechaza. No se envían Bearer a un redirect.

CSP con hash del script servido y sal pública incorporada; sin permiso unsafe-inline para JavaScript, sin eval/HTML de datos. Render usa textContent. Campos de clave se vacían después de derivar; cerrar sesión borra referencias en la página e invalida consultas pendientes de esa vista. No confundir cierre de vista con revocación global de token ya copiado: para eso existen expiración/revocación/rotación.

Auditoría técnica central de aceptación/consultas/revocación/rotación; errores con códigos genéricos, sin payload ni contraseña. Cambios locales siguen auditados por servicios 0.7. Rechazos y fixtures fallidos conservados. Lectura simultánea ya no depende de elevar una transacción lectora a escritora. No se registra texto de excepciones operativas del worker. La auditoría SQLite no es inviolable frente al propietario de archivos.

## Preparación HTTPS remota y pendientes

El cliente de esta entrega rechaza cualquier endpoint remoto, incluido HTTPS: no hay un interruptor oculto para desplegar. Los contratos/DTO y transporte están separados del WinForms, preparados para un adaptador futuro HTTPS obligatorio con validación normal de certificado/hostname; nunca aceptar cualquier certificado. Publicación requiere servidor de producción distinto de http.server, PostgreSQL privado, secrets del servidor fuera de repo/logs y aprobación expresa posterior.

Pendientes antes de remoto: enrolamiento individual durable con custodia protegida, rotación entre equipos físicos, sesiones administrativas revocables individualmente/MFA/rate limit integral, TLS real, backups cifrados/ACL/restauración, aislamiento del servicio, privacidad de logs, pruebas de carga/abuso y reloj. El coordinador actual simula tres instalaciones en un PC y no distribuye secretos protegidos a tres equipos físicos. No cambiar a token plano para hacer persistente esa simulación.

Se mantiene la comparación pública de alojamiento de ALFA08 como antecedente, sin contratar ni recotizar servicios en esta fase. Seguridad actual es acotada al laboratorio, no certificación ni declaración de producción.
