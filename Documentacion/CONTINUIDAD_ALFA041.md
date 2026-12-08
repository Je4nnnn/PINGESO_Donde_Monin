# Continuidad — ALFA 0.4.1

14/11/2026. Leer AGENTS, contextos históricos y `ALFA041_ENTREGA_Y_PRUEBAS.md`. Esta revisión continúa ALFA04 y limita el alcance a navegación e interfaz administrativa. ALFA 0.5 no iniciada.

Entrega independiente en `Alfa041/Entrega/0.4.1-laboratorio/DondeMonin.Alfa041.exe`; inicio `Alfa041/IniciarLaboratorio.cmd`, perfil propio Ficticio con tres productos y cero ventas. No migrar automáticamente perfiles anteriores ni probar sobre datos reales. Las fórmulas y todos los servicios conservan hashes de ALFA04; cambios de producto solo en Version.cs y tres archivos UI.

Protección: `Evidencias/A041_8a95c5575e8247728f404547ea6c741b/`, copia completa Alfa04Recuperable y manifiestos. 998 archivos anteriores, cero diferencias. Suite final `Evidencias/Alfa041_Pruebas_20261114_150852_6fb8deda94cc406c8c281eb5e9d4065f/`: 540 principales PASS/exit 0. Smoke real tres aperturas/cierres exit 0 y perfil inicial comprobado; métricas y límites detallados en el informe.

Composición incremental: formularios administrativos incrustados en la principal, misma UI thread con loop real y consultas en segundo plano. F1 Ventas, F6 Productos, F7 Reportes, F9 IVA. Conservar ciclo de vida y guardas de cierre durante trabajo; no volver a usar harness sin Application.Run ni recorrer filas UIA obsoletas.

No atribuir corrección causal al 0xE0434352 histórico ni dar por resuelto GetChildCount de accesibilidad. Revisión manual Don Marco/contador, DPI, hardware, lectores de pantalla, jornada, energía y respaldo independiente siguen pendientes. No producción, pagos, documentos tributarios, sincronización ni nuevos módulos.
