# AGENTS.md

## Reglas de trabajo

- La solución (`Store.slnx`) vive en `demo-app/`. Ejecuta los comandos `dotnet` ahí; las rutas de código de este archivo son relativas a esa carpeta.
- Verificación, desde `demo-app/` y en este orden: `dotnet build`, `dotnet format --verify-no-changes` y `dotnet test`. CI ejecuta los tres.
- Los tests con `Category=Docker` necesitan Docker. En este worktree ejecuta `dotnet test --filter "Category!=Docker"`; CI ejecuta todos.
- No ejecutes el AppHost. Necesita un runtime de contenedores que este worktree no tiene. `dotnet build` y `dotnet test` bastan para verificar un cambio aquí.
- Trabaja siempre en una rama de feature, nunca en `main`.
- Antes de terminar un heartbeat: commit, `git push -u origin HEAD`, `gh pr create --fill --base main`.
- Pega la URL del PR en tu comentario de entrega y entrega (estado `done`). Paperclip lo envía a revisión.
- Nunca `--no-verify`. Nunca force-push a una rama compartida. Nunca `gh pr merge --admin`.
- Si una skill contradice este archivo o un registro aceptado de `docs/decisions/`, manda el repositorio. Síguelo y dilo en el PR.

## Arquitectura y estructura

- La arquitectura está en `docs/decisions/0001-arquitectura-por-servicio.md` y `docs/decisions/0003-carpetas-agrupadas-por-entidad.md`: vertical slice, un proyecto por servicio y una carpeta por operación, agrupadas por entidad.
- API: una carpeta por operación en `src/Store.Api/<Entidad>/<Operación>/`, con el endpoint, la validación de la entrada, la lógica de la operación y su acceso a datos.
- Workers: una carpeta por evento consumido en `src/Store.<Servicio>/<Entidad>/<EventoConsumido>/`, donde `<Entidad>` es la entidad del propio servicio cuyo estado cambia el consumidor (no la que emitió el evento), con el consumidor, el control de idempotencia, el cambio de estado y el evento de salida.
- Web: una carpeta por pantalla en `src/Store.Web/Components/Pages/<Entidad>/<Pantalla>/`. Las pantallas que no son de una entidad (`Home`, `Error`, `NotFound`) siguen en `Pages/`. La web llama a la API solo a través del cliente tipado `StoreApiClient`, y no tiene dominio ni casos de uso.
- `Domain/`: solo cuando un servicio tiene reglas de negocio reales (invariantes, transiciones de estado). No depende de EF Core, RabbitMQ ni ASP.NET Core.
- `External/`: lo que comparten de verdad las operaciones de un servicio (el `DbContext`, el outbox y la configuración del bus). Las operaciones usan el `DbContext` directo, sin repositorio ni interfaz encima. Una interfaz solo se crea cuando hay una segunda implementación real.
- El punto de entrada (endpoint o consumidor) traduce HTTP o el mensaje. La operación coordina: carga con el `DbContext`, aplica las reglas de `Domain/` y guarda.
- Los tests replican la estructura: `tests/Store.<Servicio>.Tests/<Entidad>/<Operación>/` y `tests/Store.<Servicio>.Tests/Domain/`. `Store.Web.Tests` se crea con la primera spec de la web.
- La carpeta de la entidad no tiene código compartido: ni clases base, ni un servicio de la entidad, ni helpers comunes.
- No crees carpetas vacías: cada carpeta aparece con la primera operación que la necesita.
- Mantén el radio de impacto dentro de la operación. No agregues clases base compartidas (`GenericRepository`, `BaseService`).
- No crees un proyecto nuevo salvo que la spec lo pida.
- Los puntos compartidos (`Program.cs`, `Directory.Build.props`, `ServiceDefaults`) se listan en la descripción del PR cuando se tocan.
- Nombre por rol: `<Sistema>Client` para un cliente HTTP hacia otro sistema.
- Ejemplo de estilo: `src/Store.Api/Products/CreateProduct/`, con sus tests en `tests/Store.Api.Tests/Products/CreateProduct/`.

## Convenciones del proyecto

- **Errores:** un fallo de negocio esperado se devuelve como `Result<T>`, un tipo propio, básico y simple, del proyecto. `Result<T>` y `ToHttpResult()` viven en `src/Store.Api/Results/`. En la API se convierte en respuesta HTTP en el endpoint con `ToHttpResult()`. No se usan paquetes externos para esto (ni `Netmentor.ROP`) y no se crea otro tipo `Result`. Las excepciones inesperadas llegan al manejador global.
- **Feature flags:** todo cambio de comportamiento que va a producción va detrás de un flag, salvo que la sección `Feature flag` de la spec diga "No aplica" y por qué. El mecanismo es `Microsoft.FeatureManagement`.
- **Dinero:** los importes son `decimal`, en pesos mexicanos (MXN), con 2 decimales como máximo y sin campo de moneda.

## TDD en este repositorio

- Los escenarios salen de la spec. No agregues reglas de negocio que no estén escritas ahí.
- Un escenario a la vez: escribe el test, ejecuta dotnet test y pega la salida en rojo; implementa lo mínimo, ejecuta de nuevo y pega la salida en verde.
- Un test que nunca se vio fallar no cuenta como evidencia. Dilo si un escenario ya estaba en verde.
- Nunca modifiques, omitas ni borres un test existente para que la suite pase. Si un escenario choca con un test existente, detente y pregunta.
- En verde, revisa la estructura (nombres, constantes, duplicación) con los tests pasando.
- En el PR: la lista de escenarios, la salida roja/verde de cada uno y lo que no pudiste verificar.

## Registros de decisiones

- Antes de proponer o cambiar un diseño, lee docs/decisions/ y aplica las decisiones aceptadas que afecten la tarea.
- Si la tarea contradice una decisión aceptada o cumple una de sus condiciones "Reconsider when", detente y pregunta. No la cambies por tu cuenta.
- Si la tarea obliga a una decisión nueva y costosa de revertir, redacta un registro con el formato del proyecto.
- Describe el contexto y las alternativas a partir de la spec, el hilo y el código. Si no conoces el motivo, escribe "pendiente de confirmar". No lo inventes.
- Nunca edites un registro aceptado. Para cambiarlo, crea uno nuevo que lo reemplace.
- Indica en el PR qué registros aplicaste y cuáles propusiste.

## Alcance

- Construye solo lo que la tarea pide. `README.md` describe el diseño objetivo, no un plan: no agregues servicios, eventos ni infraestructura antes de que una tarea los necesite.
- Una tarea, un PR pequeño, un servicio cuando sea posible. Si la tarea es ambigua, pregunta antes de escribir código.
- Todo cambio de comportamiento incluye un test. Nunca borres ni omitas un test para lograr un build en verde.

## Límites entre servicios

- Cada servicio lee y escribe solo su propia base de datos.
- La web habla con la API solo por HTTP.
- Los servicios del backend se comunican entre sí solo por eventos.
- Ningún servicio referencia el proyecto de otro. Solo comparten los contratos de eventos y `Store.ServiceDefaults`.

## Eventos

- Nombra los eventos en pasado. Incluye un id de evento, el id de la entidad afectada y los datos que necesitan los consumidores.
- Los mensajes pueden llegar dos veces o desordenados. Todo consumidor es idempotente y tiene un test que entrega el mismo mensaje dos veces.
- Guarda el cambio de estado y su evento de salida en la misma transacción de base de datos (outbox).
- Limita los reintentos. Los mensajes que siguen fallando van a una cola dead-letter.

## Necesita aprobación humana primero

- Cambios a un contrato de evento existente, dependencias nuevas y migraciones que borran datos.
- Despliegues y cambios de infraestructura o CI.
- Nunca subas secretos ni archivos `.env`.
