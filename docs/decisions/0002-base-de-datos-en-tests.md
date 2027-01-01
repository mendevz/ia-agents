# 0002. Base de datos en los tests

## Estado

Aceptado. Decidido por el humano en MEN-19 el 2026-12-31.

## Contexto

- El 0001 dejó pendiente cómo se levanta la base de datos en los tests de las operaciones, y dijo que se decide en la primera spec con base de datos.
- La primera es la del catálogo de productos (MEN-19), que depende de un índice único y del error `23505` de PostgreSQL.

## Decisión

Los tests de las operaciones corren contra un PostgreSQL real, levantado con Testcontainers.

## Motivo

Probar contra la misma base que se usa de verdad. Por ejemplo, el índice único y el error `23505` solo existen así.

## Alternativas consideradas

- **SQLite en memoria.** Corre sin contenedores, pero no es PostgreSQL.

## Consecuencias

- El worktree del Developer no puede ejecutar estos tests. Los ejecutan CI y el humano en su máquina.
- Estos tests llevan `[Trait("Category", "Docker")]`.

## Reconsiderar cuando

- el worktree del Developer tenga runtime de contenedores;
- los tests con contenedores hagan que CI sea demasiado lento (umbral pendiente de confirmar).
