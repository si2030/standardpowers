---
name: project-synthesis
description: Use when absorbing documentation, specifications, or old project notes into a coherent domain specification for building a new Standard-compliant application
---

# Project Synthesis

## Overview

Read everything the user provides — docs, specs, notes, old code, conversations, requirements, wireframes, emails — and consolidate it into a single coherent domain specification. This is comprehension and consolidation, NOT design. Design happens in brainstorming.

**Core principle:** Understand and organize the domain. Don't make design decisions yet.

**Type:** Process skill. Run the 7 steps in order for complete synthesis.

## When to Use

- User provides documentation, specs, or requirements for a new project
- User points at scattered notes, emails, or old docs that need consolidating
- Starting a new Standard project from written requirements (not existing code)
- Any time the input is documentation rather than (or in addition to) a codebase

**Do NOT use when:** The only input is an existing codebase with no documentation (use `standardpowers:codebase-analysis` alone).

## Parallel Execution

When the user provides BOTH documentation AND an existing codebase, this skill runs IN PARALLEL with `standardpowers:codebase-analysis`. Each skill processes its input independently. Their outputs merge as input to `standardpowers:brainstorming`.

```
Documentation/Specs ──► project-synthesis ──┐
                                            ├──► brainstorming
Existing Codebase ──► codebase-analysis ────┘
```

## The 7 Steps

### Step 1: Ingest — Read Everything

Read every document, file, and note the user provides. No filtering, no skipping, no "I'll come back to that."

**What to do:**
- Read every document end-to-end
- Note which documents cover which topics
- Flag contradictions between documents (don't resolve yet — just flag)
- Flag terminology inconsistencies ("the same thing called different names in different docs")
- Mark the date/version of each document (newer overrides older when they conflict)

**What NOT to do:**
- Don't skip sections that seem irrelevant (they might become relevant later)
- Don't start designing (that's brainstorming's job)
- Don't discard documents because they're "old" (they may contain domain rules that haven't changed)

**Output:** Document index — what was read, what each covers, flagged contradictions.

### Step 2: Domain Extraction — Nouns and Verbs

Extract the domain language from the documents.

**Recurring nouns = entities:**
- People: User, Student, Customer, Technician, Employee
- Things: Order, Invoice, Appointment, Claim, WorkOrder
- Concepts: Status, Category, Permission, Setting, Configuration

**Recurring verbs = operations:**
- Create, Register, Submit, Schedule, Assign, Approve
- Update, Modify, Edit, Change, Adjust
- Cancel, Delete, Archive, Deactivate
- Search, Filter, List, Report, Export

**Relationships between nouns:**
- "A Customer has many Orders" — 1:many
- "An Order contains OrderItems" — 1:many (composition)
- "A Student enrolls in Courses" — many:many
- "A Claim belongs to a WorkOrder" — 1:1 or many:1

**What to record:**
- Every unique noun (potential entity)
- Every unique verb (potential operation)
- Every relationship between nouns
- The domain language the user uses (preserve their terminology)

**Output:** Domain glossary — entities, operations, relationships, terminology.

### Step 3: Objective Synthesis — Purpose and Priorities

Determine what the system is FOR and what it MUST do vs what would be nice.

**Core purpose:**
- What is the single most important thing this system does?
- Who uses it? (One person? A team? The public?)
- What problem does it solve?
- What happens if the system is down?

**Must-haves vs nice-to-haves:**
- Which features are mentioned in EVERY document? (must-have)
- Which features are mentioned once or with hedging language? (nice-to-have)
- Which features does the user emphasize when talking? (must-have)
- Which features are described vaguely? (needs clarification — mark as unknown)

**Reconcile conflicting information:**
- When two documents disagree, the newer one wins (unless the user says otherwise)
- When a doc says "we want X" but the code does "Y", ask the user which is correct
- When a requirement is ambiguous, mark it as "NEEDS CLARIFICATION" — don't guess
- List every conflict and its resolution (or "UNRESOLVED — ask user")

**Output:** Objectives document — core purpose, must-haves, nice-to-haves, conflicts, unknowns.

### Step 4: Prior Art Assessment — Reusable vs Throwaway

When old code exists alongside the documentation, assess what domain knowledge transfers.

**Reusable (domain knowledge that transfers):**
- Entity properties and relationships (the data model)
- Business rules and validation logic (the domain expertise)
- Status transitions and state machines (the workflow)
- Calculations and formulas (the algorithms)
- Enum values and dropdown options (the domain vocabulary)
- Seed data and reference data (the initial state)

**Throwaway (implementation that gets rebuilt):**
- Architecture and project structure (replaced by Standard)
- Service class structure (replaced by Standard layers)
- Exception handling (replaced by Standard exception hierarchy)
- Database access patterns (replaced by Brokers)
- UI component structure (rebuilt as Standard Exposers)
- DI registration (rebuilt for Standard services)
- Authentication/authorization implementation (rebuilt, rules preserved)

**What to extract from old code:**
- Every entity with every property (data model)
- Every validation rule (business logic)
- Every status transition (workflow)
- Every calculation (algorithm)
- Every external API call (becomes a Broker)
- Every dropdown's options (becomes an enum or reference entity)

**Output:** Prior art assessment — what transfers (with specifics), what gets rebuilt.

### Step 5: Standard Architecture Sketch

Map the synthesized domain to Standard architecture. This is a SKETCH, not a design. The details come in brainstorming.

**Projects:**
- How many projects does the solution need?
- Single project (small app) or multi-project (large app with separate concerns)?
- Which entities belong to which project?

**Entities per project:**
- Group entities by domain area (not by technical concern)
- Identify which entities are core vs supporting
- Note entity dependencies (which entities reference which)

**Layers needed per entity:**
- Foundation: Every entity gets a Foundation Service (CRUD + validation)
- Processing: Only entities that need higher-order operations (EnsureExists, Upsert, Verify)
- Orchestration: Only when a workflow combines 2-3 entities
- YAGNI: Don't sketch layers "just in case"

**Broker inventory:**
- One Storage Broker per database
- One Broker per external API
- DateTimeBroker (always needed)
- LoggingBroker (always needed)
- Any other support brokers

**Output:** Architecture sketch — projects, entities, layer depth, brokers (high-level, not detailed).

### Step 6: Tri-Nature Decomposition — Per Capability

For each major capability identified in Step 3, decompose into the three natures:

| Capability | Dependency (Broker) | Purpose (Service) | Exposure (Exposer) |
|-----------|--------------------|--------------------|---------------------|
| Student enrollment | StorageBroker, EmailBroker | EnrollmentOrchestration (StudentFoundation + NotificationFoundation) | EnrollmentPage.razor |
| Invoice generation | StorageBroker, PdfBroker | InvoiceFoundation + InvoiceProcessing | InvoicePage.razor, InvoiceController |
| Bank reconciliation | StorageBroker, BankApiBroker | ReconciliationOrchestration | ReconciliationPage.razor |

**For each row:**
- What external systems does it touch? (Broker)
- What business logic does it need? (Service — which layer?)
- How does the user interact with it? (Exposer — page, API, background job?)

**Output:** Tri-nature decomposition table for every major capability.

### Step 7: Synthesis Document

Consolidate everything from Steps 1-6 into a single specification document.

**Document structure:**

```markdown
# {Project Name} — Domain Specification

## 1. Core Purpose
[From Step 3: what the system is for, who uses it]

## 2. Entity Catalogue
[From Steps 2 and 4: every entity with properties, types, relationships]

### 2.1 {Entity Name}
- Properties: ...
- Relationships: ...
- Business rules: ...
- Status transitions: ...

## 3. Capability Map
[From Steps 3 and 6: what the system does, mapped to tri-nature]

## 4. Business Rules
[From Step 4: every validation, calculation, status transition]

## 5. External Dependencies
[From Step 5: every broker needed]

## 6. Architecture Sketch
[From Step 5: projects, layer depths, entity groupings]

## 7. Prior Art Notes
[From Step 4: what transfers from old code, what gets rebuilt]

## 8. Unknowns and Open Questions
[From Steps 1 and 3: everything that needs clarification]

## 9. Nice-to-Haves (Deferred)
[From Step 3: features that are not must-haves]
```

**Output:** The synthesis document, saved and committed.

## Deliverable

Save the synthesis document to: `docs/superpowers/specs/YYYY-MM-DD-project-synthesis.md`

This document feeds into `standardpowers:brainstorming` as pre-design input. When `standardpowers:codebase-analysis` also ran (parallel input), both documents are provided to brainstorming together.

## Key Principles

- **Comprehension, not design** — Understand the domain. Don't decide the architecture yet. Architecture decisions happen in brainstorming.
- **Nothing gets lost** — Every requirement, rule, and constraint from every document must appear in the synthesis. If it's not in the synthesis, it doesn't exist.
- **Conflicts are flagged, not resolved** — When documents disagree, note both positions. Resolution happens with the user during brainstorming.
- **Unknowns are explicit** — Mark anything unclear as "NEEDS CLARIFICATION." Don't guess. Don't fill in gaps with assumptions.
- **Domain language preserved** — Use the user's terminology, not your own. If they call it a "WorkOrder," don't rename it to "Job" because you think that's cleaner.
- **Newer overrides older** — When documents from different dates conflict, the newer one is assumed to be more accurate (unless the user says otherwise).
- **Entities, not features** — Think in terms of domain entities and their behaviours, not in terms of features and user stories. Features emerge from entities.

## Anti-Patterns

| Anti-Pattern | Correct Approach |
|-------------|-----------------|
| "Let me design the architecture now" | No. Synthesis only. Design is brainstorming's job. |
| "This doc is old, skip it" | Read it. Old docs contain domain rules that haven't changed. |
| "These two docs disagree, I'll pick the one that makes more sense" | Flag the conflict. Let the user decide during brainstorming. |
| "I'll assume this requirement means X" | Mark it as NEEDS CLARIFICATION. Assumptions become bugs. |
| "Features: 1. Student management 2. Grade tracking" | Entities: Student (properties: ..., rules: ...) Grade (properties: ..., rules: ...). Entity-first, not feature-first. |
| "I'll reorganize the terminology to be consistent" | Preserve the user's language. Note inconsistencies but don't rename. |
| "This requirement is obvious, no need to write it down" | Write it down. Obvious requirements are the ones that get forgotten. |

## Related Skills

- **`standardpowers:codebase-analysis`** — Runs in parallel when existing code is also provided
- **`standardpowers:brainstorming`** — Receives this skill's output as pre-design input
- **`standardpowers:layer-navigation`** — Reference during Step 5 for layer placement
- **`standardpowers:exception-mapping`** — Reference during Step 5 for exception strategy sketch
