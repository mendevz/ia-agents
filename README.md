# ia-agents

Repositorio para desarrollar software con agentes de IA y construir, con ellos, un sistema distribuido de microservicios con .NET y Aspire.

## Arquitectura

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

El diagrama muestra hacia dónde va el proyecto; hoy solo existen los esqueletos.

**Fuera de alcance:** Kubernetes, API gateway, inicio de sesión y pagos reales.

## Dónde está el código

La solución está en [`demo-app/`](demo-app/). Las reglas de trabajo para los agentes están en [AGENTS.md](AGENTS.md).
