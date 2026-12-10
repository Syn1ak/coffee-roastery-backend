# Curriculum — concept ladder

Organised by **concept dependency**, not by feature. `.claude/ROADMAP.md` says what gets
built; this says what order it is learnable in — and every step must leave a piece of
the roadmap built behind it.

Phase 0 is written out below. Later phases get written when we reach them — writing
exercises for code neither of us has seen would be invention, not planning.

---

## Spike → real

Decided 2026-10-04. Learning must produce the shop, not just understanding.

| Kind | What it is | Where code lives | Fate |
|---|---|---|---|
| **Spike** | Throwaway code built to feel a pain (beat 2–3 of the loop) | Anywhere in `Shop.Api` | **Deleted** at graduation |
| **Real** | A roadmap feature, built properly | Its proper project and feature folder (`Domain` / `Application/<Feature>/<UseCase>` / `Infrastructure` / `Api`) | Stays |
| **Graduation** | Last row of every step. Delete the spikes, wire what was learned into the real code | — | Leaves no toy code behind |

Rules:

- **Phase 0** is plumbing with no business feature yet, so spikes are normal there.
- **From Phase 1 the exercise *is* the feature.** The naive version is the first draft
  of the real code, and the wall is hit inside it (e.g. write the catalog query naively,
  watch it N+1, then fix it in place). A separate spike only when the pain is unsafe or
  too tangled to feel in real code — and say *why* it is a spike.
- Every exercise states its kind on the **Goal** line, so it is never ambiguous whether
  the code is meant to survive.
- A step is not done until its graduation commit is in.
- Every step and exercise has a **Business** line listing the `docs/product/domain.md`
  questions it depends on. The learn skill's business gate makes sure those are decided
  before the work starts.

---

## Progress

| Exercise | Concept | Kind | Status |
|---|---|---|---|
| 2a part 1 | Life without a container | spike | **done** — 2026-08-29 |
| 2a part 2 | Registering and resolving | spike | **done** — 2026-09-20 |
| 2b | Service lifetimes | spike | **done** — 2026-09-20 |
| 2c | Configuration → options pattern | real | **done** — 2026-09-20 · `RoasterySettings` stays |
| 2d | Health checks | real | **done** — 2026-09-24 · `/health` stays, hopper check does not |
| 2e | Minimal API vs controller | spike | **done** — 2026-10-03 · chose minimal APIs |
| 3a | A database with no ORM | spike | **done** — 2026-10-07 · deleted at 3-grad |
| 3b | Rows ↔ objects: the DbContext | real | **done** — 2026-10-18 · `ShopDb`, `CoffeeConfiguration`, EF-backed `CoffeeRepository` stay |
| 3c | Schema changes as code: migrations | real | **done** — 2026-10-21 · `InitialCreate` migration stays, hand runner deleted |
| 3d | Starting data: seeding | real | **done** — 2026-11-29 · `SampleCoffees` startup seeder (Development only) stays; `HasData` tried and rejected |
| 3-grad | Graduation: Steps 2 + 3 | graduation | **done** — 2026-12-07 · hand-written `DatabaseHealthCheck` kept over `AddDbContextCheck` |
| 4a | Failures → one error shape (global exception handling) | real | **in progress** — handed out 2026-12-07 |
| 4b | Rejecting bad input (request validation) | real | planned |
| 4c | Logs a machine can search (structured logging, correlation IDs) | real | planned |
| 4d | The API describes itself (OpenAPI document) | real | planned |
| 4-grad | Graduation: Step 4 | graduation | planned |
| 5 | Local orchestration (Docker Compose → Aspire host) | real | planned |

Commit after each. Small revertable commits are part of the method. Commit titles use
the `2x: ...` / `3x: ...` prefix so history maps to exercises; graduation commits use
`3-grad: ...`.

Step 3 rows after 3a are a planned order only — their full text gets written when we
reach them. The same holds for Step 4 rows after 4a and for Step 5.

### Why this order

`.claude/ROADMAP.md` Phase 0 lists one row — "Solution scaffold, health check endpoint ·
Covers: project structure, DI lifetimes, options pattern, `IConfiguration`" — and an
early attempt at it taught options and health checks **before** DI. Both of those are
consumers of the container, so the user was asked to use a container before anyone said
what one was. DI comes first here for that reason.

---

## Exercise 2a — Why does anything need a container?

**Goal:** feel the problem dependency injection solves. Part 1 uses no container at all.

### Part 1 — life without one *(done)*

1. Class `HopperMonitor` with a method returning a hardcoded `12.5m`.
2. `GET /hopper` that does `new HopperMonitor()` inside the handler and returns the
   value. Curl it, see a number. That is the baseline.
3. Make it log a warning when the hopper is low. It needs a logger. Try to give it one.
4. Add `GET /hopper/summary` that also uses `HopperMonitor`, returning a sentence.
5. Make it also know the shop's display name, which must live in `appsettings.json`,
   not in C#. Get it there by any means.

One sentence after each of 3, 4, 5: **what got worse?**

**What the user found:** the logger has to be threaded through every caller; config
arrives as untyped strings; everything ends up in one file. They also wrote an
`AppSettings` class and could not connect it to anything — right instinct, no mechanism.

**What they had not yet seen**, surfaced as experiments:

- A fresh instance is constructed **per request, per endpoint**. Prove it with a `Guid`
  field and two curls. Free today; not free when the object holds a connection or a
  warmed cache. → 2b.
- `app.Logger`'s category is the **application name**, not the class. Prove it by adding
  a per-class filter under `LogLevel` in `appsettings.json` and watching it do nothing.
  Every class logging through it is indistinguishable in output.
- A **config typo fails silently** — `Configuration["ShopDisplayNam"]` plus a `??`
  fallback serves wrong data forever while looking perfectly healthy. → 2c.
- `new` **welds** the endpoint to one concrete class. No fake for tests, no per-
  environment implementation. This is the wall that hurts most once tests exist.

### Part 2 — registering and resolving *(done)*

Rewrite so that:

1. `HopperMonitor` lives in its own file and namespace (types declared after top-level
   statements land in the global namespace — that is why one file felt wrong).
2. Neither endpoint uses `new`. Both **ask** for a `HopperMonitor` and receive one.
3. The logger arrives on its own, correctly categorised. No `app.Logger`.
4. Config still works. It may stay ugly; 2c fixes it.

Expect **two** registration failures for two different reasons. Both exception messages
are unusually clear. 15 minutes, then ask.

### → Read now
- [Minimal APIs overview](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis) — creation and route handlers only
- [Top-level statements](https://learn.microsoft.com/dotnet/csharp/fundamentals/program-structure/top-level-statements)
- [Lambda expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/lambda-expressions)
- [File-scoped namespaces](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/namespace)
- [`dotnet watch`](https://learn.microsoft.com/dotnet/core/tools/dotnet-watch)
- [`decimal`](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/floating-point-numeric-types) — why `12.5m`

### → Read only after the wall
- [Dependency injection in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection)
- [Dependency injection in .NET](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection)

### → Deeper
- [DI guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-guidelines) — the anti-patterns section
- [Logging in .NET](https://learn.microsoft.com/dotnet/core/extensions/logging)

---

## Exercise 2b — How many of these things exist, and for how long?

**Goal:** make singleton / scoped / transient concrete instead of memorised. You will
not read a definition of them until after step 4.

### The task

1. Give the things you registered in 2a an identity generated at construction, and
   return it from an endpoint. Call the endpoint twice. Count how many objects were
   built.
2. Make one endpoint ask for the **same type twice** and return both identities. Are
   they the same object within one call?
3. Register the same class three different ways — three registrations, three identities
   in one response — and compare across two calls. Fill this in from what you observe:

   | Registration | Same within one request? | Same across two requests? |
   |---|---|---|
   | | | |

4. Now break it: make something that lives for the **whole application** depend on
   something that only makes sense **for one request**. Run it.
5. Then check what happens to that same failure when the app is not in Development.

Write one sentence per row of the table, and one on what step 5 implies for shipping.

### → Read now
- [Interfaces](https://learn.microsoft.com/dotnet/csharp/fundamentals/types/interfaces) — why marker interfaces are needed to register three variants
- [`Guid`](https://learn.microsoft.com/dotnet/api/system.guid)

### → Read only after step 4
- [Service lifetimes](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection#service-lifetimes)
- [Scope validation](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-guidelines#scope-validation)

### → Deeper
- Andrew Lock on captive dependencies — <https://andrewlock.net>

---

## Exercise 2c — Configuration that fails loudly

**Goal:** turn silent misconfiguration into a boot failure. Starts from the typo
experiment in 2a.

### The task

1. Reproduce the silent failure: typo the config key, watch the app serve wrong data
   with a 200. Note how long it would take to notice in production.
2. Make the settings arrive as a **typed object** rather than string lookups — the
   `AppSettings` class you wrote in 2a and could not plug in. Two real settings: the
   roastery display name and a support email address.
3. Make a **missing** value stop the app from starting. Delete the config section and
   prove it.
4. Make an **invalid** value stop it too — a support email that is not an email shape.
5. Give a property a default like `= "Shop"` and re-run step 3. Explain why validation
   now passes and why that is a trap.
6. Edit `appsettings.json` while the app is running. Does the running app see it?
   Should it? Find out what controls that.

Steps 3 and 6 are where the surprises are.

### → Read now
- [Data annotations](https://learn.microsoft.com/dotnet/api/system.componentmodel.dataannotations)
- [Nullable reference types](https://learn.microsoft.com/dotnet/csharp/nullable-references) — why `= null!` behaves differently from `= ""` here
- [Object and collection initializers](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/object-and-collection-initializers)

### → Read only after step 1
- [Configuration in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)
- [Options pattern in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options)
- [Options pattern in .NET](https://learn.microsoft.com/dotnet/core/extensions/options)

### → Deeper
- [Options validation](https://learn.microsoft.com/dotnet/core/extensions/options#options-validation)

---

## Exercise 2d — Is this instance fit to receive traffic?

**Goal:** assemble 2a–2c into something real. Mostly assembly, few new concepts.

### The task

A load balancer needs one URL to poll to decide whether this instance should get
traffic. The ops team needs to know *which* subsystem is unhappy and why, not just
yes/no.

1. An endpoint that returns a hardcoded "ok". Curl it.
2. Make it actually consult something — the hopper monitor from 2a and the settings
   from 2c.
3. Give it **three** states, not two: fine · running but impaired · broken. Decide what
   the middle one means for a coffee roastery.
4. Make the HTTP **status code** reflect the state. Before you write it, predict what
   the framework does by default with the middle state, then check. You will be wrong.
5. Return structured detail per subsystem rather than a bare word.
6. Decide whether a load balancer should route traffic to an impaired instance, and
   make the code agree with your answer.

Step 4 is the exercise. Step 6 is the opinion.

### → Read now
- [System.Text.Json overview](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/overview)
- [Records](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record) — a good shape for a response DTO

### → Read only after step 3
- [Health checks in ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks)

### → Deeper
- [Kubernetes liveness vs readiness probes](https://kubernetes.io/docs/tasks/configure-pod-container/configure-liveness-readiness-startup-probes/) — where the three states came from

---

## Exercise 2e — Minimal API or controller?

**Goal:** an opinion backed by evidence. `.claude/ROADMAP.md` Phase 0 requires a mix of
both across the first endpoints precisely so this choice is made on evidence.

### The task

1. Expose the **same** health data a second time, as a controller.
2. Notice what you had to duplicate between the two. Fix the duplication.
3. Write down, in your own words: what did each style make easy, and what did each make
   hard? Consider discoverability, testing, routing, filters/middleware, and what
   `Program.cs` looks like once there are thirty endpoints.
4. State which you would rather maintain on this project, and why. Keep both for now.

No wall here — this one is judgement, and the answer is yours.

### → Read now
- [Web API with controllers](https://learn.microsoft.com/aspnet/core/web-api/)
- [Routing](https://learn.microsoft.com/aspnet/core/fundamentals/routing)

### → Deeper
- [Route groups and endpoint filters](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/route-handlers) — how minimal APIs answer the "thirty endpoints" objection

---

## Closing Step 2

Closed 2026-10-03 with `2e: minimal API vs controller, choose minimal APIs`.

Step 2 predates spike → real and had no graduation of its own. Its toys —
`HopperMonitor`, the `/hopper` endpoints, `HopperHealthCheck`, `HealthController` — are
removed in **3-grad**, once there is a real database to health-check instead.

---

# Step 3 — Persistence

`.claude/ROADMAP.md` Phase 0 row: "Postgres + EF Core, first migrations · Covers: EF Core,
migrations, data seeding".

**Business:** 3a none (spike) · 3b–3d Q1 (stock model), Q2 (currency only), Q3 (roast
style), Q4 (bag sizes, grind), Q22 (stock mode per coffee), Q23 (roast styles), Q24
(coffee lifecycle), R-1 (money), R-10 (never hard-delete — coffees).

### Why this order

The roadmap puts "Docker Compose / Aspire host" last in Phase 0, but EF Core needs a
running Postgres first. Starting one container is treated as **mechanics** inside 3a, not
a concept; orchestration proper stays where the roadmap puts it.

3a deliberately uses **no ORM**. Without it, EF Core is an incantation: `DbContext`,
change tracking and migrations each replace a specific pain that has to be felt first.

### What Step 3 leaves behind

3a is a spike; 3b–3d are real. By the end of the step the repo has:

- The first real catalog entity in `Shop.Domain` — the coffee from 3a, which becomes the
  seed of Phase 1's products. Variants, categories and images are Phase 1, not here.
- The `DbContext` and its mapping in `Shop.Infrastructure`.
- A first migration and seed data, committed, so a fresh clone gets the same database.
- How `Application` reaches the database (the `DbContext` directly, or a port it
  defines) is the user's decision in 3b.
- The entity's shape comes from the business decisions in `docs/product/domain.md`
  listed on the **Business** line above. The business gate settles them before 3b
  starts.

**3-grad** then deletes the 3a raw-SQL code and the Step 2 toys, and replaces the hopper
health check with a database one, so `/health` reports something real.

Also parked for 3-grad (decided 2026-10-11): move Infrastructure's DI registrations
(`NpgsqlDataSource`, repositories) into an `AddInfrastructure()` extension method in
`Shop.Infrastructure`, and make `CoffeeRepository` `internal`. Needs the
`Microsoft.Extensions.DependencyInjection.Abstractions` package, and a decision on how
the connection string reaches Infrastructure (`RoasterySettings` lives in `Shop.Api`).

---

## Exercise 3a — What does an ORM actually replace?

**Goal (spike):** feel the two jobs EF Core does — turning rows into objects, and keeping
every copy of the database schema identical. You will NOT use EF Core here. This code is
deleted at 3-grad.

### The task

Code may live anywhere in `Shop.Api` — it is a spike. Where database code *belongs* is a
decision for 3b.

1. Run Postgres in a container on your machine. Connect to it with a SQL client, create a
   table of coffees for sale (name, origin, price per kg) by hand, insert two rows by hand.
2. `GET /coffees` returns those rows as JSON. Open a connection, send SQL, turn each row
   into a C# object yourself. The connection string comes from configuration, the 2c way.
3. `POST /coffees` adds one. Then `GET /coffees?origin=...` filters — build that SQL by
   gluing the origin into the string. Now send an origin of `x' OR '1'='1`.
   **This step is supposed to hurt.** What came back, and why? Fix it before moving on.
4. The shop now needs a roast level on every coffee. Add it end to end. Count every place
   you had to edit. One sentence: what got worse?
5. Throw the database away (remove the container *and its data*) and start a fresh one.
   Your app now fails. One sentence: how would a teammate cloning this repo — or
   production — get the same table, with the same changes, applied in the same order?

Step 3 is the security lesson. Step 5 is the wall.

### → Read now
- [`using` / `await using`](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/using) — connections must be disposed
- [Asynchronous programming](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/) — every database call here is async
- [Npgsql basic usage](https://www.npgsql.org/doc/basic-usage.html) — the raw .NET driver for Postgres
- [`postgres` Docker image](https://hub.docker.com/_/postgres) — env vars, volumes
- [Docker Compose quickstart](https://docs.docker.com/compose/gettingstarted/)

### → Read only after step 5
- [EF Core overview](https://learn.microsoft.com/ef/core/)
- [Migrations overview](https://learn.microsoft.com/ef/core/managing-schemas/migrations/)

### → Deeper
- [OWASP SQL injection prevention](https://cheatsheetseries.owasp.org/cheatsheets/SQL_Injection_Prevention_Cheat_Sheet.html)
- [Npgsql connection pooling](https://www.npgsql.org/doc/connection-string-parameters.html#pooling) — why opening a connection per request is cheap

---

## Exercise 3b — What does it take to turn rows into objects, and back?

**Goal (real):** feel the two jobs of a `DbContext` — mapping and change tracking — by
doing both by hand first, in the real code. Builds the first real catalog entity
(`.claude/ROADMAP.md` Phase 0, "Postgres + EF Core"). Code lives in:

- `Shop.Domain/Catalog/` — the `Coffee` entity and the small types it needs
- `Shop.Application/Catalog/<UseCase>/` — `ListCoffees`, `PublishCoffee`
- `Shop.Infrastructure/Persistence/` — everything that talks to Postgres
- `Shop.Api` — the endpoints, minimal APIs (2e)

The 3a spike stays untouched and is deleted at 3-grad. Pick routes that do not collide
with it (e.g. under `/catalog`).

**Business:** Q1 = hybrid, Q22 = admin picks stock mode per coffee, Q3 = roast style is
a property of the coffee, Q23 = filter / espresso, Q4 = 250 g and 1 kg (grind is not on
the coffee), Q2 = EUR, R-1 = exact decimal + currency, 2 places, Q24 = draft → published
→ retired, publish needs ≥ 1 priced bag size, retired is final, R-10 = coffees never
deleted. **No stock quantities yet** — that is Phase 1 / 3. Origin stays a plain text
field; process, tasting notes and photos are Phase 1.

### Decide before step 3

How does `Shop.Application` reach the database? It cannot reference
`Shop.Infrastructure`. Two shapes are defensible — try one, form an opinion, and we
discuss it after step 3. This is an architecture decision, so it is yours.

**Chosen to try (2026-10-08):** option B — a repository port defined in Application,
implemented in Infrastructure. Option A is parked in `docs/try-later.md`.

### The task

1. **The coffee, with no database in mind.** Model `Coffee` in `Shop.Domain` as plain
   C#. Every business rule above must be enforced by the class itself: it starts as a
   draft, cannot be published without a priced bag size, cannot leave "retired", and
   offers no way to be deleted. A price that breaks R-1 must be impossible to construct.
   One sentence: **where did the rules end up living, and what can no longer be done to
   a coffee from outside?**
2. **A table for it, by hand.** In your SQL client, create the table(s) this entity
   needs. Decide where the per-bag-size prices live. Insert two coffees by hand — one
   draft, one published.
3. **Read it, by hand.** `ListCoffees`: customers see published coffees only. Write the
   query and the row → `Coffee` mapping yourself with Npgsql, in
   `Shop.Infrastructure`. One sentence: **what did you have to do to get a row back
   into an object whose rules from step 1 forbid building it that way?**
4. **Change it, by hand.** `PublishCoffee`: load a draft, call your domain method, save
   it back. One sentence: **which columns does your UPDATE write, and why those?**
   *Decided 2026-10-12:* a broken business rule (no priced bag size, already retired)
   answers **422**; an unknown id answers 404.
4b. **Two admins at once, by hand.** *Added 2026-10-12 at the user's request: solve it
   with Npgsql first, not EF Core.* Load → change → save has a hole when two people act
   on the same coffee at the same time.
   1. Reproduce it. Put a temporary pause between load and save in `PublishCoffee`.
      While one publish is waiting, retire the same coffee by hand in your SQL client.
      Let the publish finish. What status does the coffee have now, and which rule from
      step 1 did that break?
   2. Wrap load and save in one transaction, nothing else changed. Repeat. One sentence:
      **did it help, and why not?**
   3. Fix it by making the second writer **wait**. Where must the transaction start and
      end now, and what does your repository port have to expose to allow that?
   4. Fix it instead by making the second writer **fail**: the save notices the row
      changed since it was loaded, and the caller gets a conflict response, not a silent
      overwrite. Decide what you compare against.
   5. Keep one. One sentence: **which, why, and what does each cost under load?**
   Remove the pause before committing.

   *Decided 2026-10-15 (4b.4):* try both an own `version` integer column (portable,
   every writer must bump it) and Postgres `xmin`. The loaded version lives **in the
   repository** (per-request dictionary id → version), not on `Coffee`. Any change to a
   coffee's prices bumps the coffee's version in the same transaction — the coffee is
   the versioned unit (applies from step 5).

   *Decided 2026-10-16 (4b.5):* keep **optimistic, own `version` column** (master).
   Coffee edits are rare admin actions, so conflicts are rare and nobody should wait on
   a lock; `xmin` rejected because it ties the code to Postgres. Branch `4b-xmin` is
   kept as a reference, not merged.
5. **The wall.** Retiring a coffee and changing a bag size price are next. Write the
   save **once**, so it works for publish, retire and price change alike — no UPDATE per
   operation. Try it until it hurts. One sentence: **what would your save need to know
   that only the object, before and after, can tell it?**

   *Decided 2026-10-16 (5):* option C — the repository keeps a copy of each coffee's
   prices at load and diffs it at save into INSERT / UPDATE / DELETE per bag size.
   Rejected A (delete all, reinsert: breaks once cart lines or audit rows reference a
   price row) and B (upsert: never removes a price). Retire and price change endpoints
   added under `/catalog`.
6. **Replace your mapping and your save** with the framework feature, in place, against
   the table you made by hand in step 2. Delete the hand-written code it replaces. The
   endpoints and the domain class must not change.

   *Decided 2026-10-18 (6):*
   - Prices are an **owned type** (`OwnsMany` into `coffee_prices`, key
     `(coffee_id, bag_size)`, `Money` nested with `OwnsOne`), not a separate entity: a
     price is a value that belongs to its coffee and is never queried on its own.
   - `version` is a **shadow concurrency token**, bumped by hand in
     `CoffeeRepository.UpdateAsync` (`OriginalValue + 1`). That also makes a price-only
     change update and check the coffee row.
   - **Domain bent by one line:** a private `BagPrice(BagSize size)` constructor for EF,
     because the positional record's `Price` is an owned navigation and can't be bound
     through a constructor. A mapping-only fix (complex type) was tried and didn't bind
     either. EF loads `Coffee` through its public constructor (fewest parameters), which
     is accepted for now. The `internal` load constructor and `RestorePrice` are deleted.
   - **`IUnitOfWork` and `NpgsqlUnitOfWork` deleted:** the repository calls
     `SaveChangesAsync`. Bring a port back when one use case has to save two aggregates
     together (Phase 3 checkout).
   - EF configuration lives in `Shop.Infrastructure/Persistence/Configurations/`.
7. **Watch it.** Make the framework print the SQL it sends. Publish a coffee and compare
   its UPDATE with yours from step 4, and its concurrency handling with yours from 4b.

   *Done 2026-10-18 (7):* the
   `Microsoft.EntityFrameworkCore.Database.Command: Information` log level is set in
   `appsettings.Development.json`. Teach-back passed. Key points:
   - The version's new value is now computed in C# and sent as a parameter, not
     computed by the database with `version + 1`.
   - The loaded version lives in the change tracker's snapshot (`OriginalValue`).
   - The UPDATE sets only the columns whose values differ from the snapshot.
   - EF can't bump an app-managed concurrency token by itself: it only compares it, and
     "a price change bumps the coffee" is a domain rule.

   The 409 path was verified with a row lock held in psql. Catching the wrong exception
   type (`System.Data.DBConcurrencyException` instead of `DbUpdateConcurrencyException`)
   gave a 500 until it was fixed.

Step 1 is the domain lesson. Step 4b is the concurrency lesson. Step 5 is the wall.
Step 7 is the payoff.

You will still create the table by hand in 3b. That is deliberate — 3c fixes it.

### → Read now
- [Enums](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/enum)
- [Properties](https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/properties) — private setters, init-only
- [Records](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record) — value equality, a candidate shape for a price
- [Exceptions — creating and throwing](https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/creating-and-throwing-exceptions) — a broken rule in step 1
- [PostgreSQL `CREATE TABLE`](https://www.postgresql.org/docs/current/sql-createtable.html)
- [PostgreSQL numeric types](https://www.postgresql.org/docs/current/datatype-numeric.html) — `numeric(p,s)` and R-1

### → Read for step 4b
- [Npgsql transactions](https://www.npgsql.org/doc/basic-usage.html#transactions)
- [PostgreSQL transaction isolation](https://www.postgresql.org/docs/current/transaction-iso.html) — after 4b.2, not before
- [PostgreSQL explicit locking](https://www.postgresql.org/docs/current/explicit-locking.html) — row-level locks; after 4b.2

### → Read only after you hit the wall (step 5)
- [EF Core overview](https://learn.microsoft.com/ef/core/)
- [DbContext lifetime, configuration and initialization](https://learn.microsoft.com/ef/core/dbcontext-configuration/)
- [Change tracking](https://learn.microsoft.com/ef/core/change-tracking/)
- [Creating and configuring a model](https://learn.microsoft.com/ef/core/modeling/)
- [Entity types with constructors](https://learn.microsoft.com/ef/core/modeling/constructors) — answers your step 3 sentence
- [Npgsql EF Core provider](https://www.npgsql.org/efcore/)
- [Simple logging](https://learn.microsoft.com/ef/core/logging-events-diagnostics/simple-logging) — step 7

### → Deeper, once it works
- [Tracking vs no-tracking queries](https://learn.microsoft.com/ef/core/querying/tracking)
- [Backing fields](https://learn.microsoft.com/ef/core/modeling/backing-field)
- [Owned entity types](https://learn.microsoft.com/ef/core/modeling/owned-entities) — one way to map a price
- [Handling concurrency conflicts](https://learn.microsoft.com/ef/core/saving/concurrency) — EF's answer to 4b

---

## Exercise 3c — How does every copy of the database end up with the same shape?

**Goal (real):** feel why schema changes need versioned, tracked code. The hand-written
SQL files and runner are the first draft; EF migrations replace them in place.
Migrations live in `Shop.Infrastructure/Persistance/Migrations/`.

**Business:** none new — gate passed 2026-10-20 (moves an already-decided schema into
code). Q22's open "starting stock mode for a new coffee" is untouched: `stock_mode` has
no database default.

### The task (done 2026-10-20 → 21)

1. Clone: an empty `shop_clone` brought to the same shape as `shop` by hand.
2. Index on `status` (partial, `WHERE status = 'Published'`) as a new numbered file,
   applied to both databases.
3. A startup runner for numbered SQL files with a `migrations_logs` table. Run against
   `shop` crashed (tables built by hand, empty logbook) → fixed by a hand **baseline**
   (logging 001–002 so the runner applied only 003).
4. Drift wall: `.HasMaxLength(100)` (silent — nothing complains) and
   `.HasColumnName("coffee_name")` (app starts, first query 500s). Nothing compares
   `CoffeeConfiguration` with the real database.
5. EF migrations: `dotnet-ef` 10.0.4 as a **local tool** (`dotnet-tools.json` at the repo
   root), `Microsoft.EntityFrameworkCore.Design` in `Shop.Api`. First `InitialCreate`
   differed from `shop` (no CHECKs, no defaults, plain `numeric`/`text`, no index, EF key
   names, cascade FK) → `CoffeeConfiguration` brought up to match `shop` exactly
   (check constraints and key names reuse Postgres's auto-generated names). EF forces
   `ON DELETE CASCADE` on the owned prices; `shop`'s FK was altered to match (harmless
   under R-10). Applied to an empty `shop_clone` with `database update --connection`;
   `shop` baselined by hand-inserting its `__EFMigrationsHistory` row. Hand runner,
   SQL files and `migrations_logs` deleted.

Decided 2026-10-20: migrations are applied with the **CLI** (`dotnet ef database
update`). Startup `MigrateAsync`, idempotent SQL script and bundle are parked in
`docs/try-later.md`.

Teach-back passed 2026-10-21: `__EFMigrationsHistory` replaces `migrations_logs`;
`migrations add` diffs the model against `ShopDbModelSnapshot.cs`, never the database;
`has-pending-model-changes` reports drift and exits non-zero (CI hook for Phase 7).

Left for 3-grad: the `Persistance` folder name is misspelled (namespace says
`Persistence`).

### → Read now
- [psql](https://www.postgresql.org/docs/current/app-psql.html) ·
  [`CREATE DATABASE`](https://www.postgresql.org/docs/current/sql-createdatabase.html) ·
  [`pg_dump`](https://www.postgresql.org/docs/current/app-pgdump.html)
- [`CREATE INDEX`](https://www.postgresql.org/docs/current/sql-createindex.html) ·
  [`ALTER TABLE`](https://www.postgresql.org/docs/current/sql-altertable.html)
- [Transactions](https://www.postgresql.org/docs/current/tutorial-transactions.html) ·
  [Npgsql basic usage](https://www.npgsql.org/doc/basic-usage.html)

### → Read only after you hit the wall (step 4)
- [Migrations overview](https://learn.microsoft.com/ef/core/managing-schemas/migrations/)
- [Managing migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/managing)
- [Applying migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying)
- [Design-time DbContext creation](https://learn.microsoft.com/ef/core/cli/dbcontext-creation)
- [Migrations in a separate project](https://learn.microsoft.com/ef/core/managing-schemas/migrations/projects)

### → Deeper, once it works
- [Custom migration operations / raw SQL](https://learn.microsoft.com/ef/core/managing-schemas/migrations/operations)
- [Migrations in team environments](https://learn.microsoft.com/ef/core/managing-schemas/migrations/teams)

---

## Exercise 3d — How does a fresh database get coffees in it, and only where it should?

**Goal (real):** feel why starting data needs its own mechanism, separate from the schema
and from normal requests, and why "which databases get this data" is a business answer.
The sample coffees are real code and **stay** after graduation (development-only, per
Q26). Seeding code lives in `Shop.Infrastructure/Persistance/` (it needs `ShopDb`);
`Shop.Api` decides when it runs. Builds the "data seeding" part of the roadmap Phase 0
row "Postgres + EF Core, first migrations".

**Business:** Q1 (hybrid stock) · Q3 (filter and espresso are two products) · Q4 (bag
sizes) · Q22 (each sample sets its own stock mode; new-coffee default = roast to order,
decided 2026-10-21 but not coded until a create-coffee use case) · Q24 (lifecycle) ·
Q26 (live shop opens empty, samples development-only, decided 2026-10-21) · R-10. Gate
passed 2026-10-21.

### The task

1. Drop and recreate `shop_clone`, bring it to the current shape with migrations, point
   the app at it, and call the published-coffees endpoint. Empty. Put three coffees with
   prices in it by hand. *One sentence: what got worse?*
2. Make the app put the samples in itself when it starts. Build them through `Coffee`
   (constructor, `SetPrice`, `Publish`, `Retire`), not raw SQL: one published, one draft,
   one retired. Start the app. Start it again. *What got worse?* Also: what happens if
   the app starts against a database migrations have not reached yet?
3. Stop the duplicates in the simplest way you can think of. Then add a fourth sample and
   restart against the same database. Does it show up? *What got worse?*
4. Add a filter **and** an espresso version of the same coffee: same name, two products
   (Q3). Does your "is it already there?" check still tell them apart?
5. Start the app as the **live shop** (Production environment) against `shop_clone`. The
   connection string only lives in `appsettings.Development.json`, so you will have to
   pass it in from outside. What is in the `coffees` table now? Which business decision
   did that break? Fix it.
6. Someone suggests: "put the samples next to the schema, so a fresh database gets them
   the same way it gets its tables." Try it with **one** coffee in the model
   configuration, generate a migration (do not apply it to `shop`), read the generated
   file, then remove it. Answer: which databases will get these rows? What did it force
   you to do about `Id`? Could you call `Publish()`? At most 15 minutes. The answers
   matter more than a working result.

### Step 6 outcome (2026-11-29)

`HasData` tried with one coffee, then removed (no migration kept):

- A real `Coffee` instance failed: `Version` is a shadow property, so the object has
  nowhere to carry it. Only an anonymous object works.
- `Id = Guid.CreateVersion7()` gave a new key on every `migrations add`, so each new
  migration did `DeleteData` of the old row plus `InsertData` of a new one. Seed keys
  must be hand-written constants.
- `Status = Published` with no prices was accepted. `HasData` never calls `Publish()`, so
  domain rules are skipped.

Teach-back: samples stay in the startup seeder because a migration runs on every
database, the live shop included (breaks Q26, and R-10 means it could never be removed),
and because `HasData` writes raw values, so the `Coffee` rules never run.

### → Read now
- [Collection expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/collection-expressions) ·
  [async / await](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/)
- [Resolve a service at app start up](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection#resolve-a-service-at-app-startup) —
  `ShopDb` is scoped, and `ValidateScopes` is on
- [Basic save](https://learn.microsoft.com/ef/core/saving/basic)
- For step 5: [Environments](https://learn.microsoft.com/aspnet/core/fundamentals/environments) ·
  [Configuration from environment variables](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/) (the `__` separator)

### → Read only after you hit the wall (step 6)
- [Data seeding](https://learn.microsoft.com/ef/core/modeling/data-seeding)

### → Deeper, once it works
- [Owned entity types](https://learn.microsoft.com/ef/core/modeling/owned-entities) — the owned-type part of seeding
- [What's new in EF Core 9](https://learn.microsoft.com/ef/core/what-is-new/ef-core-9.0/whatsnew) — the seeding changes
- [Bogus](https://github.com/bchavez/Bogus) — generated fake data, once three hand-written coffees stop being enough

---

## 3-grad — Graduation: Steps 2 + 3

**Goal (graduation):** no toy code left from Steps 2 and 3. `/health` reports the real
database. Infrastructure wires itself.

**Business:** none — removes spikes and moves wiring. Gate passed 2026-11-29.

### Decided 2026-11-29

- **Database down = `Unhealthy`** (503 from `/health`). Nothing works without it, so
  "degraded" would be a lie. Today this only changes what `curl /health` shows; the
  multi-instance / load-balancer effect matters from deployment on.
- **Option A2: Infrastructure owns its own `DatabaseSettings`** (`[Required]
  ConnectionString`), bound and validated inside `AddInfrastructure(IConfiguration)` with
  `ValidateOnStart`, the 2c way. `RoasterySettings` loses `ConnectionString`; the config
  section and the environment variable name move. A1 (pass a plain string) rejected: it
  bypasses the options pipeline and leaves `RoasterySettings` mixing shop and database
  settings.

### The task

1. Delete the Step 2 toys: `HopperMonitor`, `/hopper`, `/hopper/summary`,
   `HopperHealthCheck`, `HealthController`, `AddControllers` / `MapControllers`.
2. Delete the 3a raw-SQL endpoints (`POST /coffees`, `GET /coffees`) and their DTOs.
   They were already broken: the EF `coffees` table replaced the 3a one.
3. `DatabaseSettings` + `AddInfrastructure()` in `Shop.Infrastructure`. Move the config
   key; prove a missing connection string still stops the app.
4. `CoffeeRepository` becomes `internal`.
5. Database health check, hand-written first (`Unhealthy` when Postgres is down). Stop
   Postgres and time the `curl`. Then compare with `AddDbContextCheck<ShopDb>()` and keep
   one.
6. Rename `Persistance` → `Persistence`; `dotnet ef migrations list` still finds
   `InitialCreate`.

### Status (2026-11-30)

- Steps 1–4 and 6 done.
- Step 5: hand-written `DatabaseHealthCheck` landed in `Shop.Api/HealthChecks` (option 1:
  Api owns the check; option 2, registering it inside `AddInfrastructure`, was
  considered). Driver-level `SELECT 1` through `NpgsqlDataSource`; `Unhealthy` →
  503. Claude wrote the check at the user's request, so **teach-back is still owed**:
  where `_dataSource` comes from, why `SELECT 1`, what turns 200 into 503, why `stop`
  answers fast but `pause` hangs (and who waits), why startup crashed with Postgres
  paused (Development seeding), why the description hides the exception message.
- Still open in step 5: compare with `AddDbContextCheck<ShopDb>()` and keep one.

### Status (2026-12-07) — done

- Teach-back for step 5 given. Gaps corrected: the scope is created by
  `HealthCheckService`, not `ActivatorUtilities`; the container creates the
  `NpgsqlDataSource` singleton once; `ResultStatusCodes` maps `Unhealthy` → 503; the
  health-check system itself has no timeout (infinite by default), so the whole chain waits.
- Comparison run with both checks registered side by side (`database`, `database-ef`):
  both `Unhealthy` → 503 on `docker stop` and `docker pause`. Only the hand-written check
  records the reason (description + exception in the log). `CanConnectAsync` swallows the
  exception, so `database-ef` logs `'(null)'`.
- **Decision: keep the hand-written `DatabaseHealthCheck`** — it says why the database is
  unhealthy. The EF check and its package were removed again.
- Observed: `docker stop` with a pooled connection gives `57P01` (Postgres closes open
  connections on shutdown), not "connection refused". `docker pause` took **60 s**: 30 s
  `Command Timeout`, then Npgsql's attempt to cancel the query opens a separate connection
  that hangs for `Timeout` (15 s), twice. Per-check timeout (`AddCheck(..., timeout:)`)
  not set — left for when probes exist.

---

# Step 4 — The API's edge: errors, input, logs, contract

`.claude/ROADMAP.md` Phase 0 rows: "Global exception handling · Covers: middleware,
`IExceptionHandler`, `ProblemDetails`", "Request validation · Covers: FluentValidation,
model binding", "Structured logging · Covers: Serilog, log enrichment, correlation IDs",
"OpenAPI document · Covers: `Microsoft.AspNetCore.OpenApi`, schema generation, client
codegen". "Docker Compose / Aspire host" is Step 5.

Order agreed 2026-12-07.

### Why this order

- **4a errors first.** The naive version already exists: the same three-branch try/catch
  is copied into every catalog endpoint in `Program.cs`, and the 422 body is a bare
  string. The wall is already visible.
- **4b validation second.** A rejected request is also an error response. It must reuse
  the error shape chosen in 4a, not invent a second one.
- **4c logging third.** The global error handler from 4a is the one place that sees every
  unhandled exception, so it is where structured logs and a correlation ID first pay off.
- **4d OpenAPI fourth.** It documents endpoints and their error responses, so it comes
  once those responses have stopped changing. 4a shrinks the endpoints' return types,
  and that change shows up in the document.

### What Step 4 leaves behind

All four exercises are real. Their code lives in `Shop.Api`, except validators, which
4b places (the user's decision then). **4-grad** removes whatever 4a–4d leave
half-done, such as the stale `weatherforecast` request in `Shop.Api.http` if it still
exists.

---

## Exercise 4a — Where does a failure become an HTTP response, and who decides its shape?

**Goal (real):** one place in the app turns every failure into one response shape. The
endpoints stop catching exceptions. Builds the roadmap Phase 0 row "Global exception
handling". The code lives in `Shop.Api`: the endpoints in `Program.cs`, plus a folder
for the error handling (name and place are yours). The first draft is the try/catch
already in `Program.cs`. The wall is hit there and fixed in place. No spike.

**Business:** Q24, Q25 — the coffee rules whose `DomainException`s become responses.
Both ✅. The response format is API design, not business. Gate passed 2026-12-07.

### The problem

A client calls the shop: a web page, a phone app, a script. Sometimes the call fails.
The coffee is retired. The price is negative. Someone else changed the coffee first.
The URL names a bag size the shop does not sell. The body is not valid JSON. The
database is down. There is a plain bug. The client must tell these apart by reading
the response, with one piece of parsing code. The live shop must never show a stranger
the inside of the server, yet a developer must still be able to find out what went
wrong.

### The task

**Setup (mechanics):**
- Replace the stale `weatherforecast` request in `Shop.Api.http` with one request per
  case in step 1.
- Get coffee ids: `docker compose exec db psql -U shop -d shop -c "select id, name, status from coffees;"`.
  Santos is retired. Huila is a draft.
- Production run: the connection string lives only in `appsettings.Development.json`,
  and `launchSettings.json` forces Development. So run
  `ASPNETCORE_ENVIRONMENT=Production Database__ConnectionString="Host=localhost;Port=5432;Database=shop;Username=shop;Password=devpass" dotnet run --project src/Shop.Api --no-launch-profile`
  (it then listens on `http://localhost:5000`).

1. **Survey — be the client.** Trigger each failure. For each, write down the status
   code, the `Content-Type` and the body:
   - a. retire Santos (already retired)
   - b. set Yirgacheffe's `Grams250` price to `-1`
   - c. set a price where the URL says `Grams500`
   - d. set a price with a body that is not JSON: `{ "amount": `
   - e. publish a random Guid that does not exist
   - f. `docker compose stop db`, then `GET /catalog/published-coffees`
     (`docker compose start db` afterwards)

   Run the whole survey twice: in Development, then in Production. Put it in one table.
   **One sentence:** how many different error shapes must a client parse? What does
   Development leak, and what does Production leave the client with?
2. **Naive fix.** Design your own error body: a small type with the fields you think a
   client needs. Make every catch block in all three endpoints return it, by hand.
   **One sentence:** what got worse?
3. **The wall.** Two more requirements. Meet them in the same hand-written way:
   - Case f, and any bug, must also come back in your shape as a 500, in every endpoint
     including the GET. Production must show no exception text and no stack trace. A
     developer reading the server log must still be able to match the log line to the
     response a client reports.
   - Cases c and d must also come back in your shape. Try. Find out where in the request
     your `try` begins, and where these two failures happen.

   **One sentence each:** how many places must a fifth endpoint copy? Why can no
   `try` inside the endpoint ever catch c and d?

   *This step is meant to hurt — the copies are the point. The second bullet cannot be
   finished from inside an endpoint; finding out why is the lesson.*
4. **The fix in one place.** Now read the "after the wall" links. Replace your copies
   with the framework's single place. Decide, and say why:
   - one handler that maps every exception type, or one handler per type, chained?
   - does `DomainException.Message` reach the client? (It is written for people. An
     unknown exception's message never does.)
   - a broken rule stays 422, or becomes 400?

   Then delete every try/catch from the endpoints. Note what disappears from their
   return types — it matters again in 4d.
5. **Re-run the survey** from step 1 in both environments. Add an "after" column.
6. **Teach-back.** Where in the request pipeline does the handler sit, and why does its
   position matter? What happens to an exception type nobody maps? Why do c and d now
   arrive in the same shape? In Production, what does a client see for a bug, and how
   does a developer find that bug in the log?

Commit as `4a: ...`.

### → Read now

- [Exceptions and exception handling (C#)](https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/) — `try`/`catch` order, exception types
- [Switch expression](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/switch-expression) — mapping a type to a status code
- [Records](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record) — your error body type
- [Use multiple environments](https://learn.microsoft.com/aspnet/core/fundamentals/environments) — why Development and Production behave differently
- [Create responses in Minimal API apps](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/responses) — `TypedResults`, `Results<...>`
- [Use .http files](https://learn.microsoft.com/aspnet/core/test/http-files) — the survey requests

### → Read only after you hit the wall (step 3)

- [Handle errors in ASP.NET Core APIs](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api)
- [ASP.NET Core middleware](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/) — the pipeline, and why order matters
- [Handle errors in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling) — the general page

### → Deeper, once it works

- [RFC 9457 — Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457) — the standard behind the shape
- [Parameter binding in Minimal APIs](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/parameter-binding) — binding failures, cases c and d
- [ExceptionHandler middleware source](https://github.com/dotnet/aspnetcore/tree/main/src/Middleware/Diagnostics/src/ExceptionHandler)

### Status (2026-12-08)

- Step 1 done. Survey, Development | Production:
  a/b `422` JSON string (`"Already retired."`) | same · c/d `400` `text/plain` stack trace
  + request headers | `400` empty, nothing logged (binding failure logs at Debug) ·
  e `404` empty | same · f `500` `text/plain` stack trace with source paths | `500`
  empty, trace in the Kestrel log with a request id the client never gets.
- User's answer: three shapes (JSON string, plain-text stack trace, empty body);
  Development leaks stack trace + headers; Production leaves only the status code.
- Explained along the way (user asked): the developer exception page added by
  `WebApplication` in Development, `ThrowOnBadRequest` for binding failures, lambdas and
  parameter binding, `TypedResults` / `Results<…>`. Study notes were written to `docs/study/4a-read-now.md` and removed by the user after reading.
- Next: step 2 (own error body, by hand in every catch).
- Step 2 decided 2026-12-08: error body `ApiError(Title, Detail, Code)` in
  `Shop.Api/Errors/ApiError.cs`; no status in the body (the HTTP status already says
  it); no stack trace ever (it goes to the log); a log-matching id is step 3's job.
  404 also returns `ApiError` (option b: one shape for every non-2xx). Claude wrote the
  code at the user's request ("just give me the code"), so **teach-back is owed**.
  Codes are per exception type for now (`domain.rule-broken`, `coffee.conflict`,
  `coffee.not-found`). Per-rule codes would need `DomainException` to carry a code: a
  Domain change, the user's call. Verified a, b, e by curl; 409 not re-verified.
- Step 2 closed 2026-12-08. "What got worse": the two catch blocks repeat in every
  endpoint. Teach-back gaps corrected: the string body was JSON before too (a JSON
  string; now a JSON object); `Conflict()` → `Conflict<T>` because `TypedResults.X(value)`
  returns the generic type of its value; the ternary compiles because C# 9 target-types
  it to the declared `Results<…>` return type and uses its implicit conversions;
  camelCase comes from minimal APIs' `JsonSerializerDefaults.Web`.
- Next: step 3 (500s in `ApiError`, log-matching id, try c/d).
- Follow-up to step 2 (user's request, Claude wrote it, 2026-12-08): `DomainException`
  now carries a `Code` (`DomainException(string code, string message)`), one code per
  rule at each throw site in `Coffee.cs` (`money.negative`, `money.too-many-decimals`,
  `money.currency-not-sold`, `coffee.retired-cannot-change`, `coffee.price-zero`,
  `coffee.already-retired`, `coffee.retired-cannot-be-published`, `coffee.no-price`);
  the 422 `ApiError.Code` is `e.Code`. 409 `Detail` is now "Reload the coffee and try
  again." Verified 4 rules by curl; 409 not re-verified.
- Step 3 written 2026-12-10 (user's request, Claude wrote it; **teach-back and the two
  step 3 sentences are owed**). Decisions: the log-matching id is a new field
  `ApiError.TraceId` (nullable, set only on 500s), value
  `Activity.Current?.Id ?? HttpContext.TraceIdentifier` (the same value the framework's
  own error responses use), logged as `Unhandled error. TraceId: {TraceId}`. 500s keep a
  `Code` (`server.error`) so every non-2xx has one shape. A third `catch (Exception e)`
  in all four endpoints; the GET now returns `Results<Ok<…>, InternalServerError<ApiError>>`.
  Cases c/d: the price endpoint takes `string size` and `HttpRequest` and parses both by
  hand (`Enum.TryParse` + `Enum.IsDefined`, `HasJsonContentType`, `ReadFromJsonAsync`
  with `catch (JsonException)`), new codes `request.bag-size-unknown`, `request.not-json`,
  `request.body-invalid`. Verified in Development by curl: c, `7`, d, no content type →
  400 `ApiError`; b → 422; GET → 200. Case f (500) not verified yet — step 5's re-run.
  Known costs left for step 4: `catch (Exception)` also catches `OperationCanceledException`
  when the client disconnects and logs it as an error; OpenAPI loses the body and
  bag-size types (matters in 4d).
- Next: user writes the two step 3 sentences, then step 4.
- 2026-12-10, after step 3: the user asked about HttpContext/HttpRequest, `ILogger<Program>`,
  `Activity` vs `TraceIdentifier`, `Enum.TryParse`/`IsDefined`, and `payload is null`.
  Study notes in `docs/study/4a-step3-notes.md`. Tested on .NET 10: framework enum binding
  is `Enum.TryParse` (case-sensitive) with no `IsDefined`, so `/prices/7` bound to
  `(BagSize)7` and was saved as `bag_size = '7'` before step 3. Open, user's call:
  should `Coffee.SetPrice` guard undefined sizes (Domain), and should the endpoint accept
  names only (it still takes `1`, `01`, `Grams250,Kilogram1` as `Kilogram1`)?
