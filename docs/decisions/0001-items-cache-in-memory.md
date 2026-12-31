# 0001. In-memory cache for GET /orders/{orderId}

Note: the file name says "items", but the cache holds **orders** (`Order`, keyed by order id). The spec (MEN-13) and the code both refer to orders.

## Status

Accepted and implemented. Merged in PR #10 (MEN-13) on 2026-12-31. An earlier attempt, PR #9 (MEN-11), was closed without merging and its task was cancelled.

## Context

- MEN-13 asks to cache the responses of `GET /orders/{OrderId}` in memory.
- `POST /orders` adds the created order to the cache. There is no update or delete yet, so there is no TTL.
- The spec also asks to "Add Data fake in GET /orders/{OrderId}".
- Done when: two identical GETs make one call to the store, and a POST followed by a GET of the new id returns the order with no additional store call.
- `POST /orders` did not exist in `Store.Api` when work started (MEN-11 thread). PR #9 added it. PR #10 does not touch it; the POST-then-GET test calls `CreateOrderEndpoint` directly.
- The questions the developer asked on MEN-11 (scope of POST, cache location, meaning of "fake data", caching of 404/400) were never answered by the ticket owner.

## Decision

- `OrderCatalog` implements `IOrderStore` and wraps another `IOrderStore` (decorator), in `src/Store.Api/Orders/OrderCatalog.cs`.
- It keeps a `ConcurrentDictionary<Guid, Order>` in process memory.
- `Find` returns the cached order if present. Otherwise it calls the store and caches the result only if an order was found.
- `Add` writes to the store and then to the cache.
- Entries never expire and are never evicted.
- Not-found results are not cached.
- `Program.cs` registers `OrderCatalog` over an `InMemoryOrderStore` seeded with `FakeOrders.Data` (one order, id `11111111-1111-1111-1111-111111111111`).

## Reason

- No TTL: the spec says there is no update or delete yet.
- Cache on `POST`: required by the spec so the new order is read without a store call.
- Not caching not-found results: stated as an assumption in the PR; no reason beyond that is recorded. Pending confirmation.
- Decorator over `IOrderStore`, `ConcurrentDictionary`: proposed by the developer in the MEN-11 thread. The reason for choosing them over other options is pending confirmation.
- Fake data as a seeded store: the developer's reading of "Add Data fake". It was never confirmed. Pending confirmation.

## Alternatives considered

None are recorded in the spec, the task threads or the PRs. Pending confirmation.

(The only variation visible in the history is PR #9, which put the cache in the same place but also added a `POST /orders` endpoint. It was closed unmerged; the reason for closing is pending confirmation.)

## Reconsider when

- The spec names one trigger: update or delete of orders is added. Then entries could become stale and a TTL or invalidation is needed.
- Other triggers (multiple instances, memory growth, a real database replacing `InMemoryOrderStore`): pending confirmation. None of these is stated in the sources.
