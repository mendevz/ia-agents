# ia-agents

Plataforma para desarrollar software con agentes de IA desde la nube.

## Qué será este proyecto

`ia-agents` busca que equipos de agentes de IA planifiquen, escriban, prueben y revisen código de forma autónoma en entornos en la nube, con supervisión humana en los puntos clave.

### Objetivos

- Orquestar agentes especializados (desarrollo, revisión, pruebas, documentación) que colaboran sobre un mismo repositorio.
- Ejecutar el trabajo en entornos remotos y reproducibles, sin depender de la máquina local.
- Gestionar tareas, aprobaciones y trazabilidad de los cambios (ramas, commits y pull requests).
- Mantener a las personas en control: revisión, aprobación y control de costos.

### Solución de ejemplo

Para validar el objetivo general, los agentes construirán de punta a punta (planificación, código, pruebas y revisión) una **tienda distribuida**: la tienda típica de los cursos, llevada a un sistema distribuido sencillo.

| Pieza | Responsabilidad |
|---|---|
| `Store.Web` (Blazor) | Ver productos, crear un pedido y seguir su estado |
| `Store.Api` | Catálogo y pedidos |
| `Store.Inventory` | Reservar y liberar stock |
| `Store.Payments` | Pago simulado, con fallos provocados a propósito |
| RabbitMQ | Eventos entre servicios |
| PostgreSQL | Un servidor, con una base de datos por servicio |

La solución está en [`demo-app/`](demo-app/) y .NET Aspire coordina los servicios en desarrollo (`Store.AppHost`).

**Flujo de un pedido**

1. `Store.Api` crea el pedido como pendiente y publica `OrderCreated`.
2. `Store.Inventory` reserva el stock y publica `StockReserved`, o `StockRejected` si no hay.
3. `Store.Payments` procesa el pago y publica `PaymentApproved` o `PaymentFailed`.
4. `Store.Api` confirma o cancela el pedido. Si el pago falla, `Store.Inventory` libera el stock.

**Fases**

1. **Base:** esqueleto del curso, primera pull request y despliegue. Sin eventos.
2. **Inventario:** PostgreSQL, RabbitMQ y `Store.Inventory`.
3. **Pagos:** `Store.Payments` y la compensación cuando el pago falla.
4. **Resiliencia:** apagar servicios y comprobar que el sistema se recupera sin perder ni duplicar pedidos.

**Fuera de alcance:** Kubernetes, API gateway, inicio de sesión y pagos reales.

**Despliegue:** los agentes trabajarán en un VPS propio con Paperclip, Dokploy y Docker, donde también se desplegará la tienda con Docker Compose.

Las reglas de trabajo para los agentes están en [AGENTS.md](AGENTS.md).

### Estado

Proyecto en fase inicial: fase 1 (base). El esqueleto de la solución está creado, incluidos `Store.Inventory` y `Store.Payments` vacíos para las fases 2 y 3. La descripción y el alcance se irán detallando a medida que avance el desarrollo.
