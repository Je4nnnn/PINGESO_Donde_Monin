# DONDE MONIN ALFA 0.2 — laboratorio

Pantalla de Ventas original para evaluación con datos ficticios. No apta para cobrar, sin pagos ni documentos tributarios. Requiere el Framework 4.8.1 y SQLite del SO ya verificados en este equipo; no es un ejecutable autónomo ni una distribución certificada para otros equipos.

## Inicio

Dentro de la raíz del proyecto, doble clic en **Alfa02/IniciarLaboratorio.cmd**. Lanza la entrega verificada `Entrega/0.2.0-laboratorio/DondeMonin.Alfa02.exe`, con su config y el perfil nuevo `Alfa02/Perfiles/Laboratorio`. Conservar toda la carpeta de proyecto: no mover solo el exe. El archivo de base conserva el nombre técnico `alfa01.sqlite`, con esquema v1, dentro de ese perfil separado.

Alternativa, desde la raíz (recompila en build nuevo antes de abrir):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa02\Scripts\Ejecutar.ps1
```

Para otro perfil ficticio: agregar `-Perfil DemoMarco` al script, o pasar `DemoMarco` como único argumento al exe. El exe acepta un nombre simple, nunca una ruta a un perfil de Alfa01. No se importaron ventas del laboratorio anterior.

## Uso de Ventas

- F1 o Ctrl+L: enfocar código. Códigos ficticios: TEST-A ($1.190), TEST-B ($2.380), TEST-C ($1.000).
- Ingresar código, cantidad y Enter (también F2/Agregar). Cada agregado crea una línea; no se fusionan automáticamente productos iguales.
- F3: buscar por código o descripción; flecha abajo elige resultado, Enter agrega, Esc vuelve.
- Seleccionar línea, F4, cambiar cantidad y Enter para aplicar. Supr elimina la línea solo cuando el ticket tiene foco.
- Vaciar pide confirmación; No es la opción predeterminada. Cerrar con borrador también pide confirmación; ese borrador no persiste antes del primer intento de cobro.
- F12/Cobrar prueba registra exclusivamente una venta ficticia. Esperar el resultado. Sin confirmación o con pendiente, **reintentar la misma solicitud**, nunca reingresar otra venta: puede haberse completado el commit.
- Recuperadas relee las últimas 20 ventas; también se consultan al iniciar. No restaura backups. UUID y total ayudan a reconciliar.
- Respaldar genera snapshot y manifiesto dentro del perfil/Respaldos, solo de ventas confirmadas. Copias en el mismo disco no protegen contra pérdida del disco.

## Pruebas y restauración

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa02\Scripts\Probar.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Alfa02\Scripts\Restaurar.ps1 -Respaldo RUTA_DEL_BACKUP -PerfilNuevo RestauradaFicticia
```

Las pruebas crean directorios nuevos bajo Evidencias; nunca usan el perfil manual. Restaurar exige perfil nuevo; no sustituye la base activa. Revisar informes ALFA02 en Documentacion para evidencia, limitaciones, conservación y preguntas al cliente.

## Volver a ALFA 0.1

Cerrar Alfa02 y usar las fuentes/build originales de Alfa01; no abrir bases de Alfa02 con binarios históricos como procedimiento de downgrade. No se migró el perfil manual. La copia recuperable de fuentes, tests, herramientas y build original está en `Evidencias/Alfa02_Desarrollo_20261114_005828_ba0af0ffcf604bc99c4eb6427c5c8376/ALFA01_Recuperable`, verificada por `snapshot_sha256.json`. Dentro de ella se puede ejecutar BuildVerificado/ReliabilityTests.exe pasando un directorio de prueba nuevo dentro del proyecto. Los scripts preservados describen rutas de la estructura original: para restaurar fuentes, hacerlo en otra copia completa del proyecto y mantener la disposición Alfa01/Scripts y Alfa01/src. No sobrescribir Alfa01 ni perfiles existentes.
