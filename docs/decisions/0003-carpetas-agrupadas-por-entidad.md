# 0003. Carpetas agrupadas por entidad

## Estado

Aceptado. Decidido por el humano en MEN-19 el 2026-12-31. Reemplaza los puntos "API", "Workers" y "Web" de la decisión del 0001. El resto del 0001 sigue vigente (vertical slice, un proyecto por servicio, `Domain/` y `External/`).

## Contexto

El 0001 pone las carpetas de operación, de evento y de pantalla directamente en la raíz de cada proyecto. Con varias entidades, todas quedan mezcladas en la raíz. El humano quiere que la agrupación por entidad sea el estándar de todo el proyecto.

## Decisión

- **API:** `src/Store.Api/<Entidad>/<Operación>/` (por ejemplo, `Products/CreateProduct/`).
- **Workers:** `src/Store.<Servicio>/<Entidad>/<EventoConsumido>/`. `<Entidad>` es la entidad del propio servicio cuyo estado cambia el consumidor, no la entidad que emitió el evento. Por ejemplo, si Inventory descuenta stock al recibir un evento de pedido, la carpeta es `Store.Inventory/Stock/<EventoConsumido>/` y no `Orders/`.
- **Web:** `src/Store.Web/Components/Pages/<Entidad>/<Pantalla>/`, con la entidad que muestra o edita la pantalla. Las pantallas que no son de una entidad (`Home`, `Error`, `NotFound`) siguen en `Pages/`.
- La carpeta de la entidad va en plural, en inglés y en PascalCase.
- Cada carpeta de operación, de evento o de pantalla sigue siendo un slice completo.
- La carpeta de la entidad no tiene código propio compartido: ni clases base, ni un servicio de la entidad, ni helpers comunes.
- `Domain/` y `External/` siguen en la raíz del servicio.
- Los tests replican la estructura: `tests/Store.<Servicio>.Tests/<Entidad>/<Operación>/`.

## Motivo

Que las piezas de una entidad estén juntas y no se mezclen con las de otras cuando la aplicación crezca (lo pidió el humano en MEN-19).

## Alternativas consideradas

- **Carpetas planas en la raíz (el 0001).** Se mezclan las entidades.
- **Carpeta por entidad con código compartido entre sus operaciones.** Vuelve a ser una capa de servicio por entidad.
- **En los workers, agrupar por la entidad que emitió el evento.** El servicio tendría carpetas con el nombre de entidades que no son suyas.

## Consecuencias

- `AGENTS.md` cambia las rutas de la API, los workers, la web y los tests.
- Hoy no hay nada que mover: los workers no tienen carpetas de eventos y la web solo tiene las páginas de la plantilla.
- Una operación que toca dos entidades: dónde va queda pendiente de confirmar cuando aparezca la primera.

## Reconsiderar cuando

- dos operaciones de la misma entidad necesiten compartir una regla de negocio (es señal de `Domain/`, no de código en la carpeta de la entidad);
- un consumidor cambie el estado de dos entidades del mismo servicio;
- una entidad junte tantas operaciones que su carpeta cueste navegarla.
