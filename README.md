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

**Mapa de arquitectura**

```mermaid
flowchart LR
    User([Persona usuaria]) --> Web[Store.Web<br/>Blazor]
    Web -- HTTP --> Api[Store.Api<br/>Catálogo y pedidos]

    Api -- OrderCreated --> MQ{{RabbitMQ}}
    MQ -- OrderCreated --> Inv[Store.Inventory<br/>Stock]
    Inv -- StockReserved / StockRejected --> MQ
    MQ -- StockReserved --> Pay[Store.Payments<br/>Pago simulado]
    Pay -- PaymentApproved / PaymentFailed --> MQ
    MQ -- PaymentApproved / PaymentFailed / StockRejected --> Api
    MQ -- PaymentFailed --> Inv

    subgraph PG[PostgreSQL: un servidor, una base por servicio]
        ApiDb[(api)]
        InvDb[(inventory)]
        PayDb[(payments)]
    end

    Api --- ApiDb
    Inv --- InvDb
    Pay --- PayDb

    Aspire[Store.AppHost<br/>.NET Aspire, solo desarrollo] -.orquesta.-> Web
    Aspire -.-> Api
    Aspire -.-> Inv
    Aspire -.-> Pay
```

- `Store.Web` solo habla con `Store.Api`, por HTTP.
- Los tres servicios se comunican únicamente por eventos en RabbitMQ y nunca se referencian entre sí.
- Cada servicio lee y escribe solo su propia base de datos.

La tabla y el flujo describen hacia dónde va la solución, no un orden de construcción: se irá construyendo y adaptando según avance el curso.

**Fuera de alcance:** Kubernetes, API gateway, inicio de sesión y pagos reales.

**Despliegue:** los agentes trabajarán en un VPS propio con Paperclip, Dokploy y Docker, donde también se desplegará la tienda con Docker Compose.

Las reglas de trabajo para los agentes están en [AGENTS.md](AGENTS.md).

### Estado

El esqueleto de la solución está creado, con `Store.Inventory` y `Store.Payments` todavía vacíos. La descripción y el alcance se irán detallando a medida que avance el desarrollo.
