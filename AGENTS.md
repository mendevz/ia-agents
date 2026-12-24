# AGENTS.md

## Working rules

- The solution (`Store.slnx`) lives in `demo-app/`. Run `dotnet` commands there; code paths in this file are relative to it.
- Test command: `dotnet test` from `demo-app/`. Run the whole solution. `dotnet format --verify-no-changes` must also pass; CI runs both.
- Do not run the AppHost. It needs a container runtime this worktree does not have. `dotnet build` and `dotnet test` are enough to verify a change here.
- Layout: `src/Store.Api/<Feature>/` and `tests/Store.Api.Tests/<Feature>/` mirroring them. One feature per folder.
- Always work on a feature branch, never on `main`.
- Before exiting a heartbeat: commit, `git push -u origin HEAD`, `gh pr create --fill --base main`.
- Paste the PR URL in your hand-over comment and hand over (status `done`). Paperclip sends it to review.
- Never `--no-verify`. Never force-push a shared branch. Never `gh pr merge --admin`.
## Scope

- The example solution is a distributed store. Services and order flow are in `README.md` (in Spanish).
- Build only what the task asks. `README.md` describes the target design, not a plan: do not add services, events or infrastructure ahead of a task that needs them.
- One task, one small PR, one service where possible. If the task is ambiguous, ask before writing code.
- Every behaviour change includes a test. Never delete or skip a test to get a green build.

## Service boundaries

- New services follow the same layout: `src/Store.<Service>/<Feature>/` and `tests/Store.<Service>.Tests/<Feature>/`.
- Each service reads and writes only its own database.
- `Store.Web` calls `Store.Api` over HTTP. `Store.Api`, `Store.Inventory` and `Store.Payments` talk to each other only through events.
- Services never reference each other's projects. They share only the event contracts and `Store.ServiceDefaults`.

## Events

- Name events in the past tense (`OrderCreated`). Include an event id, the order id and the data consumers need.
- Messages can arrive twice or out of order. Every consumer is idempotent and has a test that delivers the same message twice.
- Save the state change and its outgoing event in the same database transaction (outbox).
- Limit retries. Messages that keep failing go to a dead-letter queue.

## Needs human approval first

- Changes to an existing event contract, new dependencies, and migrations that delete data.
- Deployments, and changes to infrastructure or CI.
- Never commit secrets or `.env` files.
