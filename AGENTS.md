# AGENTS.md

## Working rules

- The solution (`Store.slnx`) lives in `demo-app/`. Run `dotnet` commands there; code paths in this file are relative to it.
- Test command: `dotnet test` from `demo-app/`. Run the whole solution. `dotnet format --verify-no-changes` must also pass; CI runs both.
- Do not run the AppHost. It needs a container runtime this worktree does not have. `dotnet build` and `dotnet test` are enough to verify a change here.
- Always work on a feature branch, never on `main`.
- Before exiting a heartbeat: commit, `git push -u origin HEAD`, `gh pr create --fill --base main`.
- Paste the PR URL in your hand-over comment and hand over (status `done`). Paperclip sends it to review.
- Never `--no-verify`. Never force-push a shared branch. Never `gh pr merge --admin`.

## Architecture and structure:

- Vertical slices: one folder per feature under src/Store.Api/<Feature>/ (endpoints, catalog, store, rules). Tests mirror it under tests/Store.Api.Tests/<Feature>/.
- Keep the blast radius inside the feature. Do not add or change shared base classes (GenericRepository, BaseService) to solve a single feature's need.
- Naming by role: <Service>Client for an external service, <Entity>Store for persistence, <Entity>Catalog for a feature that coordinates reads, writes and cache state.
- No new project unless the code is used by more than one module and you can state what the project boundary separates. Say it in the PR.
- Shared touch points (Program.cs, Directory.Build.props, ServiceDefaults) are listed in the PR description when touched.

## TDD in this repository:

- The scenarios come from the spec. Do not add business rules that are not written there.
- One scenario at a time: write the test, run dotnet test and paste the failing output, then implement the minimum, run again and paste the passing output.
- A test that was never seen failing does not count as evidence. Say so if a scenario was already green.
- Never modify, skip or delete an existing test to make the suite pass. If a scenario conflicts with an existing test, stop and ask.
- After green, review the structure (names, constants, duplication) with the tests still passing.
- In the PR: the list of scenarios, the red/green output for each, and what you could not verify.

## Decision records:

- Before proposing or changing a design, read docs/decisions/ and apply the accepted decisions that affect the task.
- If the task contradicts an accepted decision or meets one of its "Reconsider when" conditions, stop and ask. Do not change it on your own.
- If the task forces a new decision that is costly to reverse, draft a record in the project format.
- Describe the context and the alternatives from the spec, the thread and the code. If you do not know the reason, write "pending confirmation". Do not invent it.
- Never edit an accepted record. To change it, create a new one that supersedes it.
- State in the PR which records you applied and which you proposed.

## Scope

- The example solution is a distributed store. Services and order flow are in `README.md` (in Spanish).
- Build only what the task asks. `README.md` describes the target design, not a plan: do not add services, events or infrastructure ahead of a task that needs them.
- One task, one small PR, one service where possible. If the task is ambiguous, ask before writing code.
- Every behaviour change includes a test. Never delete or skip a test to get a green build.

## Service boundaries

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
