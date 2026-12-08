# Casos de uso DONDE MONIN

> Revisión de consolidación: 11/11/2026. Especificación propuesta, salvo evidencia o solicitud identificada. No acredita aceptación del cliente ni operación comercial.


## CU01 — Registrar venta offline

Actor: Vendedor. Requisitos: DM-RF02/05/09. Pantallas: UI01/02.

Precondiciones: Sesión autorizada, catálogo local y turno según regla.

Flujo: Buscar/agregar → revisar → cobro manual → confirmar commit → recibo interno.

Alternativas: Error de datos conserva ticket; fallo antes de commit no confirma; reintento usa ID estable.

Postcondiciones: Venta/lineas/pago/movimientos/outbox atómicos.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU02 — Mantener catálogo/pack

Actor: Administrador. Requisitos: DM-RF01/03. Pantallas: UI03.

Precondiciones: Permiso, unidades/componentes acordados.

Flujo: Buscar/crear → editar → validar → guardar revisión.

Alternativas: Duplicado/ciclo/revisión vieja no guarda; resolver conflicto.

Postcondiciones: Nueva revisión sin cambiar históricos.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU03 — Corregir inventario

Actor: Operador autorizado. Requisitos: DM-RF04/10. Pantallas: UI04.

Precondiciones: Conteo y motivo ficticios, política acordada.

Flujo: Consultar → seleccionar producto → movimiento/ajuste → confirmar.

Alternativas: Sin permiso o cantidad/unidad inválida no modifica.

Postcondiciones: Movimiento auditable y saldo reproducible.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU04 — Abrir y cerrar turno

Actor: Cajero/administrador. Requisitos: DM-RF05. Pantallas: UI05.

Precondiciones: Reglas de caja, rol y fecha acordadas.

Flujo: Abrir fondo → operar → contar → comparar → confirmar cierre.

Alternativas: Diferencia requiere motivo; cierre repetido sin nuevo efecto.

Postcondiciones: Turno cerrado inmutable, diferencias visibles.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU05 — Obtener reporte compartible

Actor: Marco. Requisitos: DM-RF06/08. Pantallas: UI06/10.

Precondiciones: Ventas ficticias, formato validado.

Flujo: Elegir período/local → consultar → conciliar → exportar.

Alternativas: Sin datos muestra vacío; fuente atrasada indica fecha; acceso denegado no exporta.

Postcondiciones: Archivo útil y totales trazables.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU06 — Interpretar IVA/reserva

Actor: Marco. Requisitos: DM-RF07/14. Pantallas: UI07.

Precondiciones: Regla y antecedentes explícitos.

Flujo: Seleccionar período → revisar cifra/fuentes/faltantes → decidir referencia administrativa.

Alternativas: Incompleto no muestra obligación definitiva; no convertir contenido en pago fiscal.

Postcondiciones: Consulta sin mutar ventas; interpretación validada.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU07 — Anular venta

Actor: Administrador. Requisitos: DM-RF12. Pantallas: UI08.

Precondiciones: Venta confirmada, permiso y motivo.

Flujo: Ver histórico → solicitar → confirmar compensación.

Alternativas: Reintento mismo ID no duplica reversión; regla de pagos por validar.

Postcondiciones: Original y compensación vinculados.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU08 — Sincronizar al reconectar

Actor: Agente. Requisitos: DM-RF09. Pantallas: UI09.

Precondiciones: Device autorizado, outbox durable.

Flujo: Enviar lote → validar/deduplicar → commit central → ACK local → descargar cursor.

Alternativas: ACK perdido reintenta; conflicto visible; revocado no borra pendientes.

Postcondiciones: Efectos únicos, antigüedad actualizada.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU09 — Respaldar/restaurar

Actor: Responsable. Requisitos: DM-RF11. Pantallas: UI12.

Precondiciones: Destino/copia verificados y procedimiento autorizado.

Flujo: Snapshot → integridad → restore aislado → conciliar → habilitar tras revisión.

Alternativas: Corrupto/incompatible rechaza; no clonar dispositivo activo.

Postcondiciones: Operación recuperada y eventos reconciliados.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.

## CU10 — Asignar acceso

Actor: Administrador. Requisitos: DM-RF10. Pantallas: UI11.

Precondiciones: Política roles aprobada.

Flujo: Seleccionar rol/alcance → confirmar → auditar.

Alternativas: Denegar escalamiento y definir revocación offline.

Postcondiciones: Acceso limitado por usuario/local.

Aceptación: verificar postcondición con datos ficticios y evidencia; NO EJECUTADO por esta revisión, salvo partes de CU01 cubiertas por dominio en memoria, que no prueban atomicidad durable.
