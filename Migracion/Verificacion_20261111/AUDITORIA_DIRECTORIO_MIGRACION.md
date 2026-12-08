# Auditoria del directorio y seleccion de traslado

Revision: 2026-11-11. Se enumeraron los archivos del proyecto, incluidos ocultos, sin entrar a la instalacion de Eleventa. Se comprobaron nombres/extensiones, fuentes propias y evidencias generadas, y se preparan hashes SHA-256 por archivo. No se encontraron reparse points en la revision inicial; por tanto no hay enlaces detectados a arboles externos. No se borraron archivos ni se modificaron historicos.

La comprobacion inicial de esta revision registro 51 archivos / 154.528 bytes, antes de agregar documentos y paquete. Es una fotografia, no el total final. El inventario final con tamano, hash, categoria y seleccion esta en `Evidencias/Continuidad_20261111/auditoria_final.json`. Los hashes de `base_previa.json` permiten confirmar que los 44 archivos preexistentes no cambiaron.

## Clasificacion

| Grupo | Decision | Sensibilidad o dependencia |
|---|---|---|
| Prototipo/src y tests, archivos .cs | Transferir | Codigo original y datos ficticios; Framework/Windows necesarios |
| Scripts y herramientas .ps1/.cs | Transferir | Sin credenciales. Consultas diagnosticas dependen de Windows; inspectores usan ruta permitida de Eleventa |
| .vscode/tasks.json y settings.json | Transferir | Configuracion local portable; no contiene depurador instalado ni asegura PATH |
| Documentos Markdown raiz/README de herramientas | Transferir copias con marcadores | Historicos tienen rutas del perfil original y mencion del cliente. No contienen ventas reales, pero esas referencias se minimizan en el paquete |
| AGENTS y documentos nuevos | Transferir | Contexto, restricciones y pendientes; no almacenan credenciales o informacion personal del cliente |
| Prototipo/bin/*.exe y ConsultaWindows.exe | Omitir del paquete recomendado | Binarios originales regenerables, no son datos comerciales; dependen de runtime Windows/Framework. Recompilar fuentes en destino |
| Evidencias/pruebas.txt, gui.txt, gui-exit.txt | Transferir copias seleccionadas | Resultados ficticios; historicos, no resultados del destino |
| Evidencias/diagnostico.json, recursos/proceso, errores del inspector y manifiestos viejos | Conservar localmente; revisar antes de traslado separado | Rutas de cuenta local, PID, fechas, versiones, handles y datos de hardware. Son metadatos tecnicos potencialmente identificadores del equipo, no licencias o ventas |
| Evidencias/Continuidad_20261111/consulta-*.json y pruebas de token | Conservar localmente por defecto | Integridad, escritorio con identificador, PID y rutas; no incluyen usuario/SID personal ni valores comerciales |
| Perfiles .vscode-local, caches, .git/.codex/.aws o .env futuros | Excluir salvo revision especifica | No detectados como contenido inicial de este arbol; pueden contener identificadores, historiales o secretos si aparecen despues |
| Migracion | Transferir solo ZIP y .sha256 finales | No incluir el directorio de paquetes dentro de otro paquete |
| Archivos comerciales/propietarios Eleventa | No transferir | Instalacion fuera de este proyecto; no enumerada/copiada por esta auditoria |

No se encontraron nombres de archivo con extensiones de base de datos .db/.fdb/.gdb/.sqlite/.sqlite3, claves .key/.pem/.pfx, licencias .lic, archivos .env ni nombres credentials/id_rsa en la fotografia inicial. Tambien se realiza una busqueda de patrones de secretos en texto propio y se registran solo conteos/rutas relativas, nunca sus valores. Una coincidencia documental no prueba secreto; la ausencia de patrones tampoco garantiza que un futuro archivo sea seguro.

Los ejecutables auditados son los generados desde las fuentes propias en etapas anteriores y esta revision, no copias de Eleventa. No se realiza analisis binario de software propietario. La inspeccion no es una certificacion forense ni reemplaza la revision del equipo antes de publicar.

## Paquete seleccionado

El script `Scripts/PrepararMigracion.ps1` construye una copia nueva mediante lista permitida. Nunca reemplaza historicos ni un paquete ya existente. No incluye ejecutables, bases, archivos de licencia ni evidencia cruda del equipo. Sustituye en copias Markdown referencias al perfil/raiz anteriores y menciones nominativas del cliente por marcadores genericos. No aplica esas sustituciones al codigo ni a la evidencia original.

Se genera un manifiesto del contenido y un SHA-256 del ZIP. Comparar hashes al recibir. El hash del ZIP no esta dentro de si mismo. En el manifiesto del paquete no se incluye el hash del propio manifiesto, para evitar autorreferencia. La carpeta fuente seleccionada y ZIP permanecen dentro del proyecto; no se realizo una transferencia externa.

**Dictamen:** fuentes, pruebas y documentacion pueden trasladarse al PC de desarrollo mediante el paquete seleccionado. No trasladar automaticamente datos crudos del equipo ni informacion comercial. La inspeccion completa de Eleventa sigue pendiente en su sesion interactiva; no condiciona la portabilidad del codigo propio y debe conservarse como tarea abierta.
