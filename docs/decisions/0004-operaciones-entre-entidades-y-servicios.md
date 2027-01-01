# 0004. Operaciones que tocan otra entidad u otro servicio

## Estado

Aceptado el 2027-01-01 (MEN-21). Propuesto en MEN-21 el 2027-01-01. Completa el punto pendiente de "Consecuencias" del 0003 ("una operación que toca dos entidades") y responde su condición "un consumidor cambie el estado de dos entidades del mismo servicio". El resto del 0001 y del 0003 sigue vigente.

## Contexto

- El 0003 dejó pendiente dónde va una operación que toca dos entidades. MEN-21 trae la primera: al crear un producto hay que comprobar que su categoría existe.
- En MEN-21 el humano pidió que este registro deje resueltos también otros casos: una operación que cambia el estado de dos entidades del mismo servicio, la misma consulta a otra entidad repetida en varios slices, y un servicio o un worker que cambia el estado de otro, y viceversa.
- El diseño objetivo del `README.md` ya tiene cambios de estado entre servicios. La API publica `OrderCreated`. Inventory responde con `StockReserved` o `StockRejected`, y Payments con `PaymentApproved` o `PaymentFailed`. La API consume `PaymentApproved`, `PaymentFailed` y `StockRejected`, e Inventory consume `PaymentFailed`. Hoy no existe ninguno de esos eventos.
- `AGENTS.md` ya fija los límites: cada servicio lee y escribe solo su base, los servicios del backend se hablan solo por eventos, con outbox, consumidores idempotentes y reintentos limitados con dead-letter.

## Decisión

### 1. Una operación que lee otra entidad del mismo servicio

- Va en la carpeta de la entidad cuyo estado cambia. Leer otra entidad para validar no la mueve. `CreateProduct` se queda en `Products/CreateProduct/`.
- La lectura se hace en la propia operación con el `DbContext`. No se llama a código de la carpeta de la otra entidad.

### 2. Una operación que cambia el estado de dos o más entidades del mismo servicio

- Va en una sola carpeta, elegida así:
  - en un endpoint de la API, la entidad del recurso de la ruta (`POST /orders` → `Orders/CreateOrder/`);
  - en un consumidor (de un worker o de la API), la entidad que la operación crea; si no crea ninguna, la entidad afectada de su evento de salida;
  - si ninguna de las dos reglas decide, la spec lo pregunta al humano. El Developer no lo elige.
- Las otras entidades se cambian en la propia operación con el `DbContext`. No se llama a código de sus carpetas.
- Todos los cambios, y el evento de salida si lo hay, se guardan con un solo `SaveChangesAsync`, en la misma transacción.
- Una regla de negocio que se repite entre operaciones sigue los "Reconsiderar cuando" del 0001 y del 0003. Este registro no los cambia.

### 3. La misma consulta a otra entidad en varios slices

- En 1 o 2 slices de un servicio, la consulta se escribe en cada operación.
- Cuando aparece en un 3.er slice del mismo servicio, se mueve a un método de extensión sobre el `DbContext` en `External/`, en un archivo por entidad consultada (por ejemplo `External/CategoryQueries.cs`). Sin interfaz y sin repositorio. El mismo PR cambia las operaciones que ya la tenían, y lo lista como punto compartido.
- Solo vale para consultas sin regla de negocio (por ejemplo, "existe una categoría con este id"). Si la consulta lleva una regla (por ejemplo, "solo categorías activas"), es una regla de negocio y sigue el 0001 ("la misma regla de negocio aparezca en 3 o más slices").

### 4. Un servicio o un worker que cambia el estado de otro, y viceversa

- Ningún servicio cambia ni lee directamente el estado de otro: ni su base de datos, ni su proyecto, ni llamadas HTTP entre servicios del backend (`AGENTS.md`, "Límites entre servicios").
- El servicio que origina el cambio guarda su propio cambio de estado y publica un evento en pasado en la misma transacción (outbox). La publicación va en el slice de la operación que lo origina (por ejemplo, `Orders/CreateOrder/` publica `OrderCreated`).
- El servicio que cambia por ese evento lo consume en `<Entidad>/<EventoConsumido>/`, donde `<Entidad>` es su propia entidad cuyo estado cambia (0003). Los consumidores de la API siguen la misma regla: `src/Store.Api/<Entidad>/<EventoConsumido>/` (por ejemplo `Orders/PaymentApproved/`).
- La vuelta ("viceversa") funciona igual en sentido contrario. El servicio que consumió publica su propio evento con su outbox, y el servicio original lo consume en la carpeta de su propia entidad. No hay respuestas síncronas ni llamadas de vuelta.
- No hay transacción entre servicios. Cada servicio confirma solo su parte, y entre uno y otro el estado es eventual. Deshacer un cambio en otro servicio es otro evento (como `PaymentFailed` hacia Inventory en el `README.md`), nunca un cambio directo.
- Cada consumidor es idempotente, tiene un test que entrega el mismo mensaje dos veces y tiene reintentos limitados con dead-letter (`AGENTS.md`, "Eventos").

## Motivo

- Puntos 1 y 2: es la misma regla que el 0003 ya usa para los workers (la entidad cuyo estado cambia), y cada operación sigue en una sola carpeta, como pide el 0001 para que un ticket toque una sola carpeta. Otro motivo: pendiente de confirmar.
- Punto 3: el umbral de 3 es el mismo que usa el 0001 para las reglas repetidas, y `External/` ya es el sitio de lo que comparten de verdad las operaciones de un servicio. Otro motivo: pendiente de confirmar.
- Punto 4: aplica "Límites entre servicios" y "Eventos" de `AGENTS.md` y el diagrama del `README.md`. Lo que agrega es dónde va cada pieza.

## Alternativas consideradas

- **Una carpeta aparte para las operaciones entre entidades** (`Shared/`, `CrossEntity/`). Sería una agrupación que no es una entidad.
- **Que una operación llame a una operación de la carpeta de otra entidad.** Es código compartido entre slices, y el 0003 lo prohíbe.
- **Poner la comprobación de existencia en `Domain/`.** No es una invariante, es una consulta a la base, y `Domain/` no depende de EF Core.
- **Repetir la operación en la carpeta de cada entidad que cambia.** Duplica el punto de entrada.
- **Un repositorio o una interfaz por entidad para las consultas.** El 0001 los descarta mientras no haya una segunda implementación real.
- **Copiar la consulta siempre, sin umbral.** Con muchas copias, un cambio en la consulta toca muchos slices.
- **Llamadas HTTP entre servicios del backend, o leer la base de otro servicio.** `AGENTS.md` lo prohíbe.
- **Poner los consumidores de la API en una carpeta `Consumers/` aparte.** Rompe la agrupación por entidad del 0003.

## Consecuencias

- En MEN-21 solo se aplica el punto 1. Los puntos 2, 3 y 4 no tienen código todavía. Sus carpetas y archivos aparecen con la primera operación que los necesite.
- Dónde viven los contratos de eventos (un proyecto compartido u otra opción) queda pendiente de confirmar, y se decide con el primer evento. Crear un proyecto necesita que la spec lo pida (`AGENTS.md`).
- `AGENTS.md` no cambia en MEN-21. La spec del primer consumidor de la API agrega su ruta a `AGENTS.md`.

## Reconsiderar cuando

- aparezca una operación cuya carpeta no decide el punto 2;
- una extensión de consulta de `External/` necesite una regla de negocio además de la consulta;
- un cambio en otro servicio necesite una respuesta síncrona (que la persona usuaria espere en la misma petición HTTP el resultado de otro servicio);
- un flujo entre servicios necesite un orquestador o guardar el estado del flujo en sí (saga).
