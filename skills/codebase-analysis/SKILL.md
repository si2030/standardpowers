---
name: codebase-analysis
description: Use when reading an existing codebase to extract entities, business rules, UI structure, and external dependencies for building a new Standard-compliant application
---

# Codebase Analysis

## Overview

Read an existing codebase systematically to extract everything needed to build a new Standard-compliant replacement. This is archaeology, not conversion. We do not modify the old code. We read it, understand it, and extract the domain knowledge it contains.

**Core principle:** The existing codebase is READ-ONLY. We build new, not convert in place.

**Type:** Process skill. Run the 9 steps in order for complete extraction.

## When to Use

- Converting an existing application to The Standard
- Building a Standard replacement for a legacy system
- Inheriting a codebase you need to understand before redesigning
- Any time an existing codebase contains domain knowledge that must be preserved

**Do NOT use when:** Building something entirely new with no existing code (use `standardpowers:brainstorming` directly).

## Parallel Execution

When the user provides BOTH an existing codebase AND documentation/specs, this skill runs IN PARALLEL with `standardpowers:project-synthesis`. Each skill processes its input independently. Their outputs merge as input to `standardpowers:brainstorming`.

```
Existing Codebase ──► codebase-analysis ──┐
                                          ├──► brainstorming
Documentation/Specs ──► project-synthesis ─┘
```

## The 9 Steps

### Step 1: Scan — Solution Structure

Map the entire solution. Every project, every folder, every file.

**What to record:**
- Solution/project structure (`.sln`, `.csproj` files)
- Project references and dependency graph
- Target framework and package references
- Folder structure within each project
- File count and approximate size per folder
- Entry points (Program.cs, Startup.cs, controllers, pages)
- Configuration files (appsettings, launchSettings, .env)

**Output:** A tree diagram of the solution with annotations on what each project/folder appears to contain.

### Step 2: Entity Extraction — Domain Models

Find every domain entity. These become the anemic models in the Standard system.

**What to look for:**
- Model/entity classes (in Models/, Entities/, Domain/ folders)
- EF Core DbContext — every `DbSet<T>` is an entity
- Database migration files — they reveal the true schema
- Classes with `Id` properties (especially `Guid Id`)
- Classes referenced by other classes (navigation properties reveal relationships)

**What to record per entity:**
- Class name
- Every property (name, type, nullability)
- Relationships (1:1, 1:many, many:many) — inferred from navigation properties and FK properties
- Data annotations (`[Required]`, `[MaxLength]`, etc.) — these become programmatic validation rules
- Computed properties or methods — these move to Foundation Services
- Enums used by the entity

**Output:** Entity catalogue — every entity with all properties, types, relationships.

### Step 3: Functionality Mapping — What The System DOES

Map behaviour, not implementation. Focus on capabilities visible to the user.

**What to record:**
- Every user-facing action (create, read, update, delete, search, filter, export)
- Business workflows (multi-step processes, state machines, approval flows)
- Background jobs and scheduled tasks
- Notifications (email, SMS, push)
- Integrations with external systems
- Reports and dashboards

**Ask for each capability:**
- What entity or entities does it operate on?
- What triggers it? (user action, schedule, event)
- What is the expected outcome?
- Are there preconditions or postconditions?

**Output:** Capability list — every thing the system does, mapped to entities.

### Step 4: Business Rule Extraction

Find every validation, calculation, status transition, and decision point. These are the most valuable assets in the old code — they encode domain expertise.

**What to look for:**
- Validation logic (in models, services, controllers, middleware)
- Status/state transitions (enums, status fields, if/switch statements)
- Calculations (pricing, tax, totals, aggregations)
- Decision points (if/else chains, switch statements, strategy patterns)
- Constants and magic numbers (business thresholds, limits, defaults)
- Date/time logic (deadlines, expiry, scheduling rules)

**What to record per rule:**
- Which entity it applies to
- What it validates/calculates/decides
- The exact logic (not a summary — the actual condition/formula)
- Where in the new Standard system it belongs (Foundation Validation? Processing? Orchestration?)

**Output:** Business rule catalogue — every rule, its entity, its logic, its target layer.

### Step 5: External Dependency Inventory

Every external system becomes a Broker in The Standard.

**What to look for:**
- Database connections (connection strings, DbContext)
- External API calls (HttpClient, RestSharp, SDK clients)
- File system access (reading/writing files, uploads)
- Email sending (SMTP, SendGrid, etc.)
- SMS sending
- Queue/message bus (RabbitMQ, Azure Service Bus)
- Cache (Redis, MemoryCache)
- Cloud storage (S3, Blob Storage)
- Authentication providers (OAuth, OIDC)
- Logging frameworks
- DateTime.Now / DateTime.UtcNow usage (becomes DateTimeBroker)

**What to record per dependency:**
- What external system
- What operations are performed (read, write, both)
- What data flows in and out
- Configuration needed (connection strings, API keys, URLs)
- Error handling around it (retries, circuit breakers, timeouts)

**Output:** Broker inventory — every external dependency, its operations, its data flow. Each becomes a Broker (Entity Broker or Support Broker per `standardpowers:layer-navigation`).

### Step 6: Data Model Extraction

Go deeper than Step 2. Extract the complete data model for the new Standard system.

**What to record:**
- Complete property list per entity (from Step 2, refined)
- Primary keys (Guid preferred in Standard)
- Foreign key relationships and cardinality
- Indexes (unique, composite, filtered)
- Default values
- Seed data
- Computed columns
- Properties that should NOT be in the model (computed from other properties — move to service)
- Properties needed by the UI that don't exist yet (discovered in Step 7)

**Standard anemic model rules:**
- No data annotations — all validation is programmatic in Foundation Services
- No methods — pure property bags
- No constructors (except default implicit)
- No navigation properties that create tight coupling (prefer Id references)
- `Guid Id`, `DateTimeOffset CreatedDate`, `DateTimeOffset? UpdatedDate` on every entity

**Output:** Refined entity catalogue with Standard-compliant property definitions.

### Step 7: Front-End Extraction

**This step is EQUALLY IMPORTANT as the back-end steps.** The front-end reveals entity properties, user workflows, and business rules that may not be visible in the back-end code.

#### C#/Blazor-Specific Checklist

Scan every `.razor` and `.razor.cs` file for:

| Pattern | What It Reveals | Example |
|---------|----------------|---------|
| `@page "/route"` | Page routes — becomes Exposer routes | `@page "/students"` |
| `@bind="Model.PropertyName"` | Entity properties the UI needs | `@bind="student.Email"` |
| `@bind-Value` | Same — Syncfusion/MudBlazor form fields | `@bind-Value="student.Status"` |
| `<InputText>`, `<InputNumber>`, `<InputDate>` | Property types | `<InputDate @bind-Value="student.EnrollmentDate" />` |
| `<InputSelect>` / `<SfDropDownList>` | Enum or lookup values — become enums or reference entities | `<InputSelect @bind-Value="student.Department">` |
| `<option>` tags inside selects | Exact enum/dropdown values | `<option value="Active">Active</option>` |
| `@onclick` handlers | User actions — become service methods | `@onclick="SaveStudent"` |
| `<SfGrid>` / `<table>` columns | Properties displayed in lists | `<GridColumn Field="Name" />` |
| `<SfSchedule>` / calendar components | Scheduling entities and properties | Appointment model fields |
| `NavigationManager.NavigateTo()` | Navigation flows between pages | `NavigateTo("/students/edit/123")` |
| `[Parameter]` properties | Component interfaces | `[Parameter] public Guid StudentId { get; set; }` |
| `@if` / `@switch` in markup | UI-level business rules (may need moving to service) | `@if (student.Status == "Active")` |
| Form validation (`DataAnnotationsValidator`, `EditForm`) | Validation rules in models | Required fields, max lengths |
| `HttpClient` / `@inject IService` | Service dependencies | What the page needs from the back-end |
| CSS classes / conditional styling | Status-based UI behaviour | `.status-active { color: green }` |
| Modal/dialog/popup components | Secondary workflows triggered from main page | Edit forms, confirmation dialogs |
| Drag-and-drop handlers | Complex interaction patterns | TreeView drag to Schedule drop |

**What to record per page/component:**
- Route(s)
- Purpose (what the user does here)
- Entity or entities displayed/edited
- Every form field (maps to entity property)
- Every dropdown (maps to enum or lookup)
- Every action button (maps to service method)
- Every list/grid column (maps to entity property)
- Navigation flows (where can the user go from here)
- Conditional UI (business rules embedded in markup)

**For non-Blazor front-ends (React, Angular, MVC):** Apply the same principles — form fields = entity properties, dropdowns = enums, event handlers = service methods, routes = exposer structure.

**Output:** Front-end extraction — every page, its entity, its fields, its actions, its navigation.

### Step 8: Standard Architecture Blueprint

Map everything discovered in Steps 1-7 to a new Standard-compliant solution.

**For each entity, determine:**
- Which project it belongs to
- Which layers it needs (Foundation only? +Processing? +Orchestration?)
- What Brokers it interacts with
- What validations it needs (from Steps 4 and 7)
- What exceptions it will throw (consult `standardpowers:exception-mapping`)
- What Exposer pages/controllers serve it

**Solution structure template:**
```
{ProjectName}.sln
├── {ProjectName}/                    # Main application project
│   ├── Models/{Entity}s/             # Anemic models
│   │   ├── {Entity}.cs
│   │   └── Exceptions/               # 11 exception classes per entity
│   ├── Brokers/
│   │   ├── Storages/                 # StorageBroker partials per entity
│   │   ├── DateTimes/                # DateTimeBroker
│   │   ├── Loggings/                 # LoggingBroker
│   │   └── {ExternalSystem}s/        # One broker per external dependency
│   ├── Services/
│   │   ├── Foundations/{Entity}s/    # Foundation Service per entity
│   │   ├── Processings/{Entity}s/   # Processing (only when needed)
│   │   └── Orchestrations/           # Orchestration (only when needed)
│   └── Pages/                        # Blazor Exposer pages
├── {ProjectName}.Tests.Unit/         # Unit tests mirror service structure
└── {ProjectName}.Tests.Acceptance/   # Acceptance tests (optional)
```

**Layer depth assessment per entity (YAGNI applies):**
- Does this entity need CRUD only? Foundation is enough.
- Does this entity need ensure-exists, upsert, or verify patterns? Add Processing.
- Does a workflow combine 2-3 entities? Add Orchestration.
- Never add layers "just in case."

**Output:** Architecture blueprint — solution structure, entity-to-layer map, broker inventory, exposer plan.

### Step 9: Feature Parity Checklist

Create a comprehensive checklist mapping every feature in the old system to its location in the new architecture. Nothing gets lost.

**Format:**
```markdown
| Old Feature | Old Location | New Entity | New Layer | New File(s) | Notes |
|-------------|-------------|------------|-----------|-------------|-------|
| Create student | StudentController.Post | Student | Foundation | StudentService.cs | Add validation for email uniqueness |
| Student list with search | Students.razor | Student | Foundation | RetrieveAllStudents with pagination | Add IQueryable filtering |
| Email on enrollment | StudentService.Enroll | Student+Email | Orchestration | EnrollmentOrchestration | StudentFoundation + EmailBroker |
```

Every row in the old system must have a row in the new system. If a feature is deliberately being dropped, mark it as "DROPPED" with a reason.

**Output:** Feature parity matrix — complete mapping from old to new.

## Deliverable

The complete output of all 9 steps, consolidated into a single analysis document. This document feeds into `standardpowers:brainstorming` as pre-design input.

**Save to:** `docs/superpowers/specs/YYYY-MM-DD-codebase-analysis.md`

When project-synthesis also ran (parallel input), both documents are provided to brainstorming together. Brainstorming starts from the merged context, not from scratch.

## Key Principles

- **Read-only** — The old codebase is not modified. Ever.
- **Archaeology, not conversion** — We extract knowledge, we don't port code.
- **Front-end is first-class** — Step 7 is not optional. The UI reveals domain knowledge the back-end hides.
- **Nothing gets lost** — The feature parity checklist (Step 9) ensures complete coverage.
- **Standard thinking from the start** — Even during analysis, think in terms of Brokers, Services, Exposers.
- **Properties come from forms** — If a form field exists in the old UI, the entity needs that property.
- **Dropdowns reveal enums** — Every dropdown's options become an enum or a reference entity.
- **Business rules hide everywhere** — In models, services, controllers, middleware, Razor markup, CSS classes. Check all of them.

## Anti-Patterns

| Anti-Pattern | Correct Approach |
|-------------|-----------------|
| "Let me just refactor the existing code" | No. Read-only. Build new. |
| "The back-end has everything we need" | Check the front-end. Forms reveal properties the back-end doesn't validate. |
| "Skip the UI, it's just presentation" | The UI IS the domain spec for what the user actually does. |
| "This entity is simple, skip the deep analysis" | Every entity gets all 9 steps. Simple entities finish fast. |
| "I'll figure out the business rules during implementation" | Extract them NOW. They are the hardest thing to rediscover later. |
| "The old code is so bad, nothing is reusable" | The business rules are reusable. The data model is reusable. Only the architecture is throwaway. |

## Related Skills

- **`standardpowers:project-synthesis`** — Runs in parallel when docs/specs are also provided
- **`standardpowers:brainstorming`** — Receives this skill's output as pre-design input
- **`standardpowers:layer-navigation`** — Consult during Step 8 for layer placement decisions
- **`standardpowers:exception-mapping`** — Consult during Step 8 for exception strategy
- **`standardpowers:entity-scaffolding`** — Uses the entity catalogue from Step 6 to generate files
