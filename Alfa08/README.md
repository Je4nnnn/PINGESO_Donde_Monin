# DONDE MONIN — ALFA 0.8.0 de laboratorio

16/11/2026. Continuación aislada de ALFA07. Solo operaciones ficticias; no apto para cobrar. Sin conexión a Eleventa ni despliegue en internet.

## Ejecutar

Desde la raíz copiada del proyecto, con las herramientas ya presentes: .NET Framework 4.8.1/csc x86 para WinForms y Python 3.14 para el laboratorio HTTP/SQLite. No se instaló ningún paquete. Python no es requisito nuevo del POS Windows; sí lo es del simulador/servicio de laboratorio. No se certifica compatibilidad con versiones Python distintas.

1. `Alfa08\IniciarLaboratorio.cmd` abre el POS 0.8 con su propio perfil `Alfa08/Perfiles/Ficticio`. No abre perfiles 0.7.
2. En PowerShell normal, desde la raíz:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa08\Scripts\ProbarSincronizacion.ps1
```

Crea una carpeta NUEVA `Alfa08/Laboratorios/I_fecha_uuid`, tres bases ficticias y una central. Ejecuta ventas C#, pruebas HTTP y conciliación. Imprime `LABORATORIO=...` y `EVIDENCIA=...`. Nunca reutiliza una carpeta existente. El servicio temporal se cierra al terminar. Las bases conservadas tienen doce ventas de demostración.

3. Sustituya `I_fecha_uuid` por el nombre exacto generado, sin ruta:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa08\Scripts\IniciarIntegracion.ps1 -Laboratorio I_fecha_uuid
```

Esta consola solicita dos veces una clave ADMIN de laboratorio de al menos 20 caracteres. Use una clave nueva que no utilice en otros sistemas. La entrada se oculta; no se guarda ni imprime. Inicia servidor y worker en primer plano, puerto loopback 18080. Abra `http://127.0.0.1:18080` en un navegador moderno de ESTE equipo e ingrese esa clave. La consulta incluye ventas/local, total, agrupación diaria y mensual Chile, clasificación/IVA estimado, última conexión, pendientes conocidos y rechazos técnicos. Actualizar consulta es manual. Cerrar sesión elimina el token de la memoria de la página; cerrar la pestaña también termina ese cliente.

4. En otra consola, abra uno o más POS del laboratorio:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa08\Scripts\IniciarFoodTruck.ps1 -Laboratorio I_fecha_uuid -Local FoodTruck01
```

Repetir para FoodTruck02/03. Cada ventana usa su base independiente. Las cuatro ventas iniciales incluyen precios ficticios históricos distintos del precio actual del catálogo para demostrar snapshots. Las ventas nuevas usan el catálogo actual. Las cuentas de administración local del POS siguen siendo independientes del acceso web; el laboratorio nuevo inicia en modo legado explícito de ALFA07, sin administrador local predeterminado. Si se crea uno, rigen sus permisos.

5. Para demostrar desconexión, termine SOLO la consola de integración con Ctrl+C, mantenga los POS y registre ventas ficticias. Vuelva a ejecutar el paso 3; la sesión renueva las credenciales de laboratorio y transmite pendientes. Un lote con error transitorio respeta backoff. No borrar ni editar ventas/outbox para simular recuperación. Los conflictos requieren revisión; `FAILED_REVIEW` no se reenvía automáticamente.

El puerto no es accesible desde otro equipo ni desde un Mac remoto. El cliente usa HTML/Fetch/WebCrypto y se diseñó para navegadores actuales de macOS; la ejecución física en Safari/macOS está **NO VERIFICADA**. Este laboratorio deliberadamente local no ofrece acceso remoto. La arquitectura futura HTTPS está documentada; no abrir puertos, túneles ni firewall para probarlo.

## Recompilar y verificar

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa08\Scripts\Probar.ps1
```

Genera un build nuevo y ejecuta las trece suites anteriores. El build no reemplaza la entrega automáticamente. Para verificar integración con él, pasar `-Build RUTA_DEL_BUILD` a ProbarSincronizacion.ps1. Cada corrida registra exit code y salidas únicas. No interpretar capturas GUI como aceptación humana.

## Archivos y recuperación

- `Entrega/0.8.0-laboratorio`: POS y driver C# verificados, configuraciones y manifiesto SHA-256.
- `src/Sync/Outbox.cs`: extensión SQLite y captura transaccional de ventas.
- `Integracion/lab.py`: API, worker, autorización, consulta web y sesión efímera.
- `Integracion/test_lab.py`: fallos inyectados, HTTP real, procesos y conciliación.
- `Laboratorios`: datos exclusivamente ficticios, privados para trabajo local, excluidos de Git.
- `Perfiles`: perfiles del POS 0.8; no reutilizar con ejecutables 0.7.
- `Versionado`: repositorio Git local de fuentes seleccionadas; sin remoto ni bases.

ALFA07 sigue en su carpeta y con su entrega original. No restaurar una base 0.8 sobre un perfil 0.7. Sincronizar no sustituye un backup. El reenvío de eventos confirmados se deduplica, pero copiar una identidad activa a dos equipos requiere cuarentena y procedimiento de reinscripción.

Leer `Documentacion/ALFA08_ARQUITECTURA_Y_SEGURIDAD.md`, `ALFA08_ENTREGA_Y_PRUEBAS.md`, `ALFA08_ALOJAMIENTO.md` y `CONTINUIDAD_ALFA08.md`.
