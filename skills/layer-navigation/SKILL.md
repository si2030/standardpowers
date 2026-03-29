---
name: layer-navigation
description: Use when unsure which Standard layer code belongs in — Broker, Foundation, Processing, Orchestration, or Exposer — provides decision tree and rules per layer
---

# Layer Navigation

**Type:** Reference skill. Consult when placing code in the correct Standard layer.

## Overview

The Standard has five layers, strictly ordered. Every piece of code lives in exactly one layer. This skill provides a decision tree to find the right layer, the rules that govern each layer, and answers to common "where does this go?" questions.

When in doubt, start at the decision tree. If still unsure, read the per-layer rules. If it still does not fit cleanly, you have a design problem — reconsider your decomposition.

## Decision Tree

Ask these questions in order. The first "yes" tells you the layer.

```
START: What does this code do?
  │
  ├─ Talks to an external system (DB, API, file system, clock, logger)?
  │   └─► BROKER
  │
  ├─ Single-entity business logic with one broker call per method?
  │   └─► FOUNDATION SERVICE
  │
  ├─ Higher-order single-entity logic (ensure-exists, upsert, verify)?
  │   └─► PROCESSING SERVICE
  │
  ├─ Combines 2–3 Foundation/Processing services for a business workflow?
  │   └─► ORCHESTRATION SERVICE
  │
  ├─ Presents data to a user or external consumer (API controller, Blazor page)?
  │   └─► EXPOSER
  │
  └─ None of the above?
      └─► Re-examine. It is a model (anemic, no logic), a helper on a model,
          or it does not belong in the system.
```

## Rules Per Layer

### Broker

Brokers are the **boundary** between your system and everything external. They contain zero business logic.

| Rule | Detail |
|------|--------|
| No logic | No `if`, no validation, no transformation. Pure pass-through. |
| No exception handling | Let exceptions propagate. Foundation handles them. |
| Local interface | `IStorageBroker`, `IDateTimeBroker`, `ILoggingBroker` — defined in the Brokers namespace, not shared. |
| Partial per entity | `StorageBroker.Users.cs`, `StorageBroker.Jobs.cs` — one partial file per entity for the storage broker. |
| Verbs match technology | Storage: `InsertAsync`, `SelectByIdAsync`, `SelectAllAsync`, `UpdateAsync`, `DeleteAsync`. DateTime: `GetCurrentDateTime()`. Logging: `LogInformation()`, `LogError()`. |
| Entity brokers vs Support brokers | Entity brokers (storage) are called ONLY from Foundation. Support brokers (datetime, logging) can be called from any service layer. |
| No cross-broker calls | A broker never calls another broker. |

### Foundation Service

Foundations are the **first layer of business logic**. One Foundation Service per entity. Every public method wraps in `TryCatch`.

| Rule | Detail |
|------|--------|
| Business verbs | `Add` / `Register`, `RetrieveById`, `RetrieveAll`, `Modify`, `Remove`. Never `Insert` or `Delete` — those are broker verbs. |
| Validation is your job | Validate inputs BEFORE any broker call. Structural validations first (null, empty, default Guid), then logical (date ranges, status transitions). |
| One broker call per method | Each public method makes at most one storage broker call (plus support broker calls for datetime/logging). If you need two storage calls, consider whether you need Processing. |
| `TryCatch` wrapping | Every public method body is wrapped in `TryCatch(async () => { ... })`. This is the exception mapping boundary — raw exceptions become categorized Foundation exceptions. |
| Partial class files | Main file: DI, constructor, broker fields. `Service.Validations.cs`: all `Validate*` methods. `Service.Exceptions.cs`: the `TryCatch` delegate and catch blocks. |
| Server-side field assignment | `CreatedDate`, `UpdatedDate`, `Status` — set by the Foundation, never accepted from callers. Use `IDateTimeBroker` for timestamps. |
| No service-to-service calls | A Foundation never calls another Foundation. If you need data from two entities, that is Orchestration. |

### Processing Service

Processing provides **higher-order single-entity operations** that build on Foundation. One Processing Service per entity (only when needed — not every entity needs one).

| Rule | Detail |
|------|--------|
| One Foundation dependency | A Processing Service depends on exactly one Foundation Service (its own entity's). |
| Higher-order verbs | `EnsureExists` (retrieve-or-add), `Upsert` (add-or-modify), `Verify` (retrieve + validate business rules). |
| TryCatch wrapping | Same pattern as Foundation, but catches Foundation-level exceptions and wraps them as Processing-level exceptions. |
| No direct broker access | Processing never touches a broker. It works exclusively through its Foundation. |
| Support brokers allowed | DateTime and Logging brokers can be injected directly (they are support brokers, not entity brokers). |

### Orchestration Service

Orchestration **combines multiple services** to execute a business workflow. This is the coordination layer.

| Rule | Detail |
|------|--------|
| Two-Three Florance pattern | An Orchestration depends on exactly 2 or 3 Foundation/Processing services. No more. No fewer. (See Florance Pattern below.) |
| Same-level dependencies | An Orchestration can depend on Foundations, Processings, or a mix — but never on other Orchestrations. No same-level calls. |
| Mapping in own partial | When models differ between services, create `OrchestrationService.Mapping.cs` for conversions. |
| TryCatch wrapping | Catches Processing/Foundation exceptions and wraps them as Orchestration-level exceptions. |
| Workflow verbs | `Process`, `Execute`, `Coordinate`, `Handle` — verbs that describe the business workflow, not CRUD. |
| No business logic on individual entities | If you are validating a single entity's fields, that belongs in Foundation. Orchestration coordinates, it does not validate. |

### Exposer

Exposers **present to the outside world**. API controllers, Blazor pages, gRPC endpoints, background job entry points.

| Rule | Detail |
|------|--------|
| Pure mapping | Map between external representation (DTO, view model, HTTP request) and internal model. No business logic. |
| No business logic | No `if` statements that encode business rules. Conditional logic is limited to HTTP response mapping (exception type to status code). |
| Single service dependency | Each controller/page depends on exactly one service (Foundation, Processing, or Orchestration). If you need two services, you need an Orchestration. |
| Disposable | Exposers are the most volatile layer. Swapping from REST to gRPC or Blazor Server to WASM should not touch any service or broker. |
| Exception to HTTP mapping | `ValidationException` → 400, `NotFoundException` → 404, `AlreadyExistsException` → 409, `LockedException` → 423, `DependencyException` / `ServiceException` → 500. |

## Common Questions

| "Where does this go?" | Answer |
|------------------------|--------|
| Validation logic (null checks, required fields, format checks) | **Foundation** — in the `Service.Validations.cs` partial. |
| Model-to-model mapping between entities | **Orchestration** — in the `OrchestrationService.Mapping.cs` partial. |
| Model-to-DTO mapping for API responses | **Exposer** — in the controller or a mapping helper next to it. |
| Logging calls | **Any service layer** — `ILoggingBroker` is a support broker, injectable anywhere. |
| Getting the current date/time | **Any service layer** — `IDateTimeBroker` is a support broker. Never use `DateTime.Now` directly. |
| Combining data from two entities | **Orchestration** — retrieve from Foundation A + Foundation B, combine, return. |
| Check-if-exists-then-insert | **Processing** — this is an `EnsureExists` or `Upsert` pattern. Foundation only does one broker call. |
| Blazor pages / Razor components | **Exposer** — they depend on one service. No direct broker or DbContext access. |
| Background jobs / hosted services | **Exposer** — the hosted service is the entry point; it calls a service. |
| DbContext configuration / migrations | **Broker** — the `StorageBroker` owns EF Core configuration. |
| DI registration | **Program.cs / Startup** — not a layer. All brokers and services registered here. |
| Retry / circuit breaker logic | **Broker** — if it is technology-specific retry. **Processing** — if it is business retry logic. |
| Sending an email | **Broker** — `IEmailBroker.SendAsync()`. The Foundation decides WHEN to send. |

## Support Brokers vs Entity Brokers

| Type | Examples | Called From |
|------|----------|-------------|
| **Entity Broker** | `IStorageBroker`, `IEmailBroker`, `IQueueBroker` | Foundation ONLY |
| **Support Broker** | `IDateTimeBroker`, `ILoggingBroker` | Any service layer (Foundation, Processing, Orchestration) |

The distinction matters: entity brokers carry business data and must be validated by Foundation. Support brokers provide infrastructure utilities and are safe to call from any level.

## Florance Pattern

When a service needs more than 3 dependencies, you have a Florance violation. The solution depends on the situation:

### Full Normalisation (preferred)

Split the Orchestration into two smaller Orchestrations, each with 2-3 dependencies. Create a higher-level Orchestration-Orchestration (sometimes called "Coordination") only if strictly necessary.

```
BEFORE (violation — 4 dependencies):
  OrderOrchestration → UserFoundation, ProductFoundation,
                        PaymentFoundation, InventoryFoundation

AFTER (normalised):
  OrderOrchestration → UserProductProcessing, PaymentInventoryProcessing
  UserProductProcessing → UserFoundation, ProductFoundation
  PaymentInventoryProcessing → PaymentFoundation, InventoryFoundation
```

### Semi-Normalisation

If two of the dependencies are closely related, combine them into a Processing Service:

```
  OrderOrchestration → UserFoundation, ProductFoundation, PaymentProcessing
  PaymentProcessing → PaymentFoundation (wraps inventory check internally)
```

### No Normalisation (last resort)

If the workflow genuinely requires 4+ services and cannot be decomposed, document the violation and justify it. This is rare and usually indicates a missing Processing layer.

## Flow Direction

Flow is strictly one-way. Every arrow points downward. No exceptions.

```
  EXPOSER  (API Controller / Blazor Page / Background Job)
     │
     ▼
  ORCHESTRATION  (2-3 service dependencies, workflow coordination)
     │
     ▼
  PROCESSING  (higher-order single-entity, optional layer)
     │
     ▼
  FOUNDATION  (single-entity business logic, validation, TryCatch)
     │
     ▼
  BROKER  (external system boundary, zero logic)
```

**Strict rules:**
- Services only call **downward**. Never upward, never sideways.
- No same-level calls. A Foundation never calls another Foundation. An Orchestration never calls another Orchestration.
- No public-calls-public within the same service. If `MethodA` and `MethodB` are both public on the same service, neither calls the other. Extract shared logic into a `private` helper.
- The Exposer never skips layers. If you need Foundation logic, the Exposer calls Foundation — it does not call the Broker directly.
- An Orchestration can call Foundation directly (skipping Processing) if the entity has no Processing Service. This is normal — Processing is optional.

**If you feel the need to break flow direction, you have a design problem.** Re-examine your decomposition. The answer is almost always: create a new service at the correct layer, or move the logic to the layer where it belongs.
