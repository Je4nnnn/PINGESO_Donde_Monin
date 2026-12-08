# Mapa de Eleventa: cobertura y pendientes

El nombre del entregable corresponde al objetivo; el inventario NO está completo ni verificado localmente. EF01–EF14 en MODULOS_Y_SUBMODULOS amplían la lista inicial e identifican pendientes. No se obtuvo un mapa comercial de la instalación.

```mermaid
flowchart TD
  A[Acceso documental] --> B[Barra principal documental]
  B --> V[Ventas y cobro EF02-04]
  B --> C[Créditos y clientes EF05-06]
  B --> P[Productos EF07]
  B --> I[Inventario EF08]
  B --> O[Compras EF09]
  B --> T[Corte EF10]
  B --> R[Reportes EF11]
  B --> S[Configuración EF12]
  B --> F[Facturas EF13]
  B -. según disponibilidad .-> X[Servicios EF14]
```

Relación funcional documental: productos alimentan ticket; kits relacionan componentes e inventario; venta/pago afectan caja y reportes; créditos dependen de clientes; recepción de compra afecta existencias; permisos condicionan accesos; corte agrega movimientos. Ninguna relación se probó transaccionalmente en Eleventa actual.

Árbol real seguro E: nodo 0 Window, padre -1; nodo 1 TitleBar, padre 0; nombres omitidos. No hay ruta comercial reconocida, encabezados, tablas, botones o submenús verificables. Los controles ausentes del resultado no se declaran inexistentes.

Para cerrar cobertura: registrar por módulo versión, pantalla presentada por operador, ID de captura estructural, ruta declarada, tipos/estados genéricos, restricciones y resultado. Comparar capturas anonimizadas por parent/type/name permitido/enabled/offscreen; los IDs de posición no son identidad estable de controles. El inspector existente produce instantáneas, no eventos de cambio ni historial automático de navegación. Esas funciones quedan pendientes; la correlación de dos capturas requiere contexto manual.
