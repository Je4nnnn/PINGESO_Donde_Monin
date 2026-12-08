# DONDE MONIN ALFA 0.7 — laboratorio

Abrir IniciarLaboratorio.cmd. Ejecutable Entrega/0.7.0-laboratorio/DondeMonin.Alfa07.exe, versión 0.7.0.0. Mantener dentro del proyecto completo. Perfil independiente Alfa07/Perfiles/Ficticio con tres productos, cero ventas, sin usuarios ni contraseñas predeterminadas. Framework 4.8.1 y winsqlite3 x86 existentes, sin instalar ni conectar servicios.

## Primera configuración

1. Abrir Configuración. Crear primer administrador con usuario en minúsculas (3–40 letras/números/guion) y clave de laboratorio propia de 12–128 caracteres. Antes de esta alta, el perfil está explícitamente en modo legado de laboratorio sin restricciones de cuenta; no es un sistema protegido listo para producción.
2. El alta inicia sesión local. En Operadores, crear las cuentas ficticias necesarias. ADMIN administra catálogo/inventario/preferencias/usuarios/respaldos; OPERATOR registra ventas y operaciones de caja. Clave vacía conserva la de un usuario existente. Cambiar un usuario revoca su sesión anterior. No se permite desactivar/degradar el último administrador.
3. Claves derivadas con PBKDF2-SHA256, sal aleatoria e iteraciones guardadas. No se guardan contraseñas en texto plano ni se envían a un servicio. Cinco fallos de identificación activan una espera de dos minutos. Conservar las credenciales del administrador para reabrir un perfil o backup; no hay puerta trasera ni reinicio de clave sin autorización.
4. Preferencias: nombre comercial; CLP y zona Chile continental fijas; Exigir turno (0/1); política/mínimo como plantillas para nueva ficha de Inventario; carpeta de respaldo como selección inicial. No alteran ventas o movimientos históricos. Con venta pendiente se rechaza cambiar Exigir turno hasta reconciliarla.

## Jornada simulada

Vincular local y cargar productos explícitamente en Inventario como administrador → abrir turno en Corte con la misma etiqueta → F1 Ventas → agregar/F12/confirmar pago simulado → consultar inventario/Reportes/IVA → registrar contado y cerrar Corte.

Stock operativo nunca se toma automáticamente del Excel histórico. Los productos sin inicializar no son cero; seguimiento y política se seleccionan explícitamente. Solo laboratorio: REJECT bloquea disminuciones insuficientes; ALLOW_NEGATIVE permite negativo con selección explícita pendiente de validación del cliente. El pendiente de venta conserva UUID/pago/local para reintentar; comandos manuales inciertos conservan su journal y ofrecen reconciliación. No borrar archivos para desbloquear.

## Respaldos y restauración

Configuración ofrece seleccionar carpeta local o externa en disco fijo/extraíble. Usa Backup API SQLite, verifica integridad/hash/manifiesto y registra resultado. Un destino externo real requiere permisos del sistema y disponibilidad del dispositivo; no hay elevación ni excepción al sandbox. No se admiten rutas de red ni redirecciones.

Restaurar exige administrador y crea un nombre de perfil NUEVO bajo Alfa07/Perfiles. Nunca sustituye la base activa. Para abrirlo, cerrar la instancia y ejecutar desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa07\Scripts\Ejecutar.ps1 -Perfil NOMBRE_NUEVO
```

El perfil restaurado conserva sus usuarios y requiere identificarse de nuevo. Backup SQLite incluye operaciones confirmadas, no borradores/journals JSON pendientes; conservar el perfil original para reconciliarlos. Copia en el mismo disco no es respaldo independiente. No escribir una base nueva con binarios anteriores.

Diagnóstico muestra integridad, local, CLP, fecha/hora convertida de Chile y disponibilidad de interfaz de red; no prueba acceso a internet. Lector, impresora y cajón son información de preparación, sin comandos a hardware. Este cliente es Windows Forms/Windows; no ejecutable nativo para macOS.

Pruebas: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa07\Scripts\Probar.ps1`. Crea builds/perfiles ficticios únicos; no sustituye entrega. Informe/esquema/limitaciones en Documentacion/ALFA07_ENTREGA_Y_PRUEBAS.md. Continuidad en Documentacion/CONTINUIDAD_ALFA07.md.

**Solo laboratorio, no apto para producción, ventas reales, pagos bancarios ni documentos tributarios.** Sin sincronización, outbox operativa, servidor o transmisión comercial. ALFA 0.8 solo está documentada.
