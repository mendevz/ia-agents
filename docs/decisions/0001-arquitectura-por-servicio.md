# 0001. Arquitectura por servicio

## Estado

Aceptado. Decidido en MEN-15 y MEN-17 el 2026-12-31.

## Contexto

- Hay tres tipos de piezas: la API HTTP, los workers que consumen eventos (`Store.Inventory` y `Store.Payments`) y la web Blazor.
- Cada servicio tiene su base de datos, y los servicios se comunican por eventos (según "Límites entre servicios" y "Eventos" de `AGENTS.md`).
- El trabajo lo hacen agentes, con un ticket por PR.

## Decisión

Vertical slice, con un proyecto por servicio. No hay proyectos por capa ni mediator.

- **API:** una carpeta por operación en `src/Store.Api/<Operación>/`.
- **Workers:** una carpeta por evento consumido en `src/Store.<Servicio>/<EventoConsumido>/`. Ahí van el consumidor, la idempotencia, el cambio de estado y el evento de salida por outbox.
- **`Domain/`:** solo si el servicio tiene reglas de negocio reales. No depende de EF Core, RabbitMQ ni ASP.NET Core.
- **`External/`:** el `DbContext`, el outbox y la configuración del bus. Las operaciones usan el `DbContext` directo, sin repositorio ni interfaz encima. Una interfaz solo se crea cuando hay una segunda implementación real.
- **Web:** una carpeta por pantalla en `src/Store.Web/Components/Pages/<Pantalla>/`. Un cliente tipado, `StoreApiClient`, es la única puerta hacia la API. La web no tiene dominio ni casos de uso.

## Motivo

- La frontera fuerte ya es el servicio.
- El costo extra de core-driven está en las interfaces de una sola implementación, no en las carpetas.
- La idempotencia y el outbox se prueban contra el `DbContext` real, no contra un repositorio falso.
- Un ticket toca una sola carpeta, y así los PR quedan pequeños.

## Alternativas consideradas

- **Core-driven** (`EntryPoints/`, `UseCases/`, `Domain/` y `External/` en un mismo proyecto, con una carpeta por operación). Cada operación se reparte en 2 o 3 carpetas. Además, para que `UseCases/` no dependa de `External/`, hacen falta puertos con una sola implementación.
- **Clean Architecture con un proyecto por capa.** Pasa de 6 a unos 15 proyectos sin dar más aislamiento del que ya da el servicio.
- **Una interfaz por feature delante de la base, con fakes en los tests.** Es lo que decía la skill antes. Se descarta porque el test de "el mismo mensaje dos veces" probaría el fake y no la base.

## Consecuencias

- Los tests de una operación usan su `DbContext` real. `Domain/` se prueba con tests unitarios.
- El worktree del Developer no tiene runtime de contenedores. Cómo se levanta la base en los tests (SQLite en memoria, Postgres solo en CI u otra opción) se decide en la primera spec con base de datos. Cualquiera de esas opciones es una dependencia nueva y necesita aprobación humana.
- Las carpetas no se crean vacías: cada una aparece con la primera operación que la necesita.

## Reconsiderar cuando

- se vaya a cambiar de verdad el broker o la base de datos;
- un mismo caso de uso tenga varios puntos de entrada (por ejemplo, HTTP y un mensaje que hacen lo mismo);
- la misma regla de negocio aparezca en 3 o más slices de un servicio;
- más de un proyecto necesite el `Domain/` de un servicio.
