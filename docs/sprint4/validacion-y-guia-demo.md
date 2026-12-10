# Sprint 4 — Integración, Validación Funcional y Guía de Demostración Final

| Dato | Valor |
| --- | --- |
| Proyecto | AutoTaller Lite (`AutoTallerLite.slnx`) |
| Equipo | José Daniel Carías Henríquez · Yelson Israel Dominguez · Alessandra Elena Valdez |
| Sprint | Sprint 4 — Integración y validación final |
| Base de datos verificada | `AutoTallerLiteDB` (SQL Server — 14 tablas de aplicación) |
| Estado de compilación | `dotnet build AutoTallerLite.slnx` → **0 Advertencias · 0 Errores** |

---

## 1. Verificación del esquema relacional en SQL Server

Se validó contra `AutoTallerLiteDB` la existencia e integridad de las **14 tablas del modelo**, sus **13 relaciones de clave foránea** y sus **3 índices únicos**:

| Grupo | Tablas verificadas | Reglas de integridad |
| --- | --- | --- |
| Seguridad y recepción (4) | `Usuarios`, `Clientes`, `Vehiculos`, `Mecanicos` | `IX_Vehiculos_Placa` (único), `DeleteBehavior.Restrict` en `Vehiculos → Clientes`. |
| Operación y catálogo (3) | `Servicios`, `OrdenesTrabajo`, `OrdenServicios` | `DeleteBehavior.Restrict` hacia `Vehiculos`, `Mecanicos` y `Servicios`; `Cascade` en renglones `OrdenServicios` cuando la orden no tiene dependencias. |
| Seguimiento técnico (4) | `HistorialEstados`, `Inspecciones`, `EvidenciasInspeccion`, `ObservacionesOrden` | `DeleteBehavior.Restrict` protegiendo la trazabilidad histórica de órdenes e inspecciones. |
| Facturación y CAI (3) | `CAI`, `Facturas`, `DetalleFactura` | `IX_CAI_CodigoCAI` (único), `IX_Facturas_NumeroFactura` (único), `DeleteBehavior.Restrict` en `Facturas → OrdenesTrabajo / Clientes / CAI`. |

---

## 2. Matriz de validación funcional (`RF-01` a `RF-26` y `RN-01` a `RN-13`)

Todos los casos fueron ejecutados de extremo a extremo contra `AutoTallerLite.Api` y `AutoTallerLite.Web` conectados a `AutoTallerLiteDB`:

| Requisitos / Reglas | Caso de prueba ejecutado | Resultado esperado | Estado |
| --- | --- | --- | --- |
| `RF-01`, `RNF-01` | Petición a API sin JWT, credenciales inválidas, acceso a `/Clientes` sin sesión Web y login con `admin`. | `401` sin JWT / clave errónea, redirección `302` a `/Cuenta/Entrar` en Web y emisión de JWT con rol `Administrador`. | **Aprobado** |
| `RF-02`, `RF-03` | Alta, edición, consulta de expediente con vehículos y búsqueda AJAX de clientes. | Persistencia correcta y expediente vinculado a sus vehículos. | **Aprobado** |
| `RF-04`, `RF-05`, `RN-01` | Registro de vehículo asociado a cliente e intento de duplicar placa en minúsculas/mayúsculas. | Placa normalizada en mayúsculas; duplicado rechazado con `HTTP 400`. | **Aprobado** |
| `RF-06`, `RF-07` | Alta, consulta AJAX y actualización de mecánicos del taller. | Registro disponible para asignación y filtros de órdenes. | **Aprobado** |
| `RF-08` a `RF-10`, `RF-12`, `RN-02` | Creación de orden con vehículo inexistente vs. vehículo y mecánico válidos. | Rechazo `HTTP 400` con FK inválida; creación exitosa en estado `Pendiente`. | **Aprobado** |
| `RF-13` a `RF-15`, `RN-04`, `RN-05` | Alta de servicio en catálogo y adición al desglose `OrdenServicios` de una orden. | `OrdenesTrabajo.Costo` se recalcula y sincroniza automáticamente con la suma del desglose. | **Aprobado** |
| `RF-11`, `RF-16`, `RF-17`, `RN-03` | Transiciones `Pendiente → En proceso → Finalizada` con observaciones y consulta de historial. | `HistorialEstados` conserva cada cambio y los presenta en orden cronológico en API y vista de detalle. | **Aprobado** |
| `RF-18`, `RF-19`, `RN-06`, `RN-07` | Registro de inspección con kilometraje y alta/retiro de evidencia documental/fotográfica. | Solo se almacena `RutaArchivo` y metadatos en SQL Server; apertura directa desde la ficha de inspección. | **Aprobado** |
| `RF-20`, `RN-07` | Registro y filtro por orden de observaciones técnicas fechadas. | Bitácora consultable por búsqueda AJAX y enlazada de ida y vuelta con la orden. | **Aprobado** |
| `RF-21`, `RF-25`, `RN-10`, `RNF-08` | Intento de facturar orden en `Pendiente` o con autorización CAI vencida. | Ambos intentos bloqueados con `HTTP 400` y mensaje de validación fiscal/operativa. | **Aprobado** |
| `RF-22` a `RF-24`, `RN-09`, `RN-11`, `RN-13` | Emisión de factura sobre orden `Finalizada` (`L 1,000.00`, desc. `L 100.00`, ISV `15%`) con CAI de 1 correlativo. | Factura emitida con formato `EST-PTO-DOC-CORRELATIVO`, `Subtotal = 1000`, `Desc = 100`, `ISV = 135`, `Total = 1035`; CAI incrementa correlativo y pasa automáticamente a `Agotado`. | **Aprobado** |
| `RN-08` | Intentos de eliminar Cliente con vehículo, Vehículo con orden, Mecánico con orden, Servicio en uso y CAI con factura. | Todos bloqueados con `HTTP 400` informando la dependencia activa. | **Aprobado** |
| `RF-26`, `RN-12`, `RNF-07` | Intento de reabrir orden facturada, vista de impresión y anulación administrativa del comprobante. | Reapertura bloqueada (`HTTP 400`); impresión limpia sin menús laterales; anulación marca `Anulada` conservando el histórico. | **Aprobado** |

---

## 3. Guion sugerido para la Demostración Final (5 a 7 minutos)

### Parte 1 — Autenticación, Panel y Recepción *(José Daniel)*
1. Mostrar Swagger (`https://localhost:7202/swagger`) evidenciando la API REST con JWT y luego iniciar sesión en `https://localhost:7201` con `admin` / `AutoTaller2026!`.
2. Recorrer los **KPIs del Panel de inicio**.
3. Registrar un **Cliente**, entrar a su expediente, pulsar **+ Agregar vehículo a este cliente**, mostrar la validación de placa única y registrar un **Mecánico**.
4. Desde la fila del vehículo recién creado, pulsar **+ Nueva orden** (el vehículo aparece preseleccionado automáticamente).

### Parte 2 — Seguimiento Técnico de la Reparación *(Alessandra)*
1. Con la orden recién abierta, ir a **Inspecciones** desde **Seguimiento vinculado** y pulsar **+ Agregar inspección** (la orden ya viene seleccionada): ingresar kilometraje y condición de ingreso.
2. En el detalle de la inspección, registrar una **Evidencia** (subiendo una foto/PDF o ingresando una referencia) y abrirla en nueva pestaña.
3. Regresar a la orden haciendo clic en el badge `#Orden`, abrir **Observaciones** y registrar una nota técnica fechada.
4. En el detalle de la orden, cambiar el estado de `Pendiente` a `En proceso` con una observación y mostrar cómo aparece en la tabla cronológica **Historial de cambios de estado**.

### Parte 3 — Servicios, Control CAI y Facturación *(Yelson)*
1. Registrar o mostrar servicios en el **Catálogo de servicios** y agregarlos al **Desglose de servicios aplicados** de la orden, mostrando cómo el costo estimado se sincroniza automáticamente.
2. Cambiar el estado de la orden a `Finalizada` (verificando la segunda transición en el historial).
3. Mostrar en **Autorizaciones CAI** el código CAI activo, su rango autorizado, próximo número y fecha límite.
4. Pulsar **Generar factura** desde la orden finalizada: revisar las líneas trasladadas automáticamente desde `OrdenServicios`, aplicar un descuento o ajustar ISV, y emitir el comprobante.
5. Mostrar la hoja de factura con datos fiscales CAI, pulsar **Imprimir comprobante** para exhibir el formato limpio de impresión, y comprobar en **Autorizaciones CAI** que el correlativo avanzó en una unidad.

