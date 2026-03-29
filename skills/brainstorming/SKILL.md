---
name: brainstorming
description: "You MUST use this before any creative work - creating features, building components, adding functionality, or modifying behavior in a Standard-compliant system. Explores user intent, requirements and design before implementation."
---

# Brainstorming Ideas Into Standard Designs

Help turn ideas into fully formed Standard-compliant designs and specs through natural collaborative dialogue.

Start by understanding the current project context, then ask questions one at a time to refine the idea. Once you understand what you're building, present the design and get user approval.

<HARD-GATE>
Do NOT invoke any implementation skill, write any code, scaffold any project, or take any implementation action until you have presented a design and the user has approved it. This applies to EVERY project regardless of perceived simplicity.
</HARD-GATE>

## Anti-Pattern: "This Is Too Simple To Need A Design"

Every project goes through this process. A single entity CRUD, a utility service, a config change — all of them. "Simple" projects are where unexamined assumptions cause the most wasted work. The design can be short (a few sentences for truly simple projects), but you MUST present it and get approval.

## Pre-Design Input

When receiving merged output from `standardpowers:codebase-analysis` and/or `standardpowers:project-synthesis`, start from that context. The entity catalogue, business rules, architecture sketch, and unknowns have already been extracted. Skip re-discovery and begin with the first design question.

If the synthesis documents have UNRESOLVED conflicts or NEEDS CLARIFICATION items, resolve those FIRST (one at a time) before proceeding to design questions.

## Checklist

You MUST complete these items in order:

1. **Explore project context** — check files, docs, recent commits, synthesis documents if available
2. **Offer visual companion** (if topic will involve visual questions) — this is its own message, not combined with a clarifying question. See the Visual Companion section below.
3. **Ask the tri-nature question first** — for the overall system, then per component
4. **Ask clarifying questions** — one at a time, entity-first, understand purpose/constraints/success criteria
5. **Propose 2-3 approaches** — with trade-offs and your recommendation
6. **Present design** — in sections scaled to their complexity, get user approval after each section
7. **Write design doc** — save to `docs/superpowers/specs/YYYY-MM-DD-<topic>-design.md` and commit
8. **Spec self-review** — quick inline check for placeholders, contradictions, ambiguity, scope (see below)
9. **User reviews written spec** — ask user to review the spec file before proceeding

**Terminal state:** Invoke `standardpowers:writing-plans` to create the implementation plan. Do NOT invoke any other skill. writing-plans is the ONLY next step.

## Process Flow

```dot
digraph brainstorming {
    "Explore context\n(+ synthesis docs)" [shape=box];
    "Visual questions ahead?" [shape=diamond];
    "Offer Visual Companion\n(own message)" [shape=box];
    "Resolve unknowns from synthesis" [shape=box];
    "Tri-nature question\n(system level)" [shape=box];
    "Entity-first questions\n(one at a time)" [shape=box];
    "Portal vs Server?" [shape=box];
    "Propose 2-3 approaches" [shape=box];
    "Present design sections" [shape=box];
    "User approves design?" [shape=diamond];
    "Write design doc" [shape=box];
    "Spec self-review\n(fix inline)" [shape=box];
    "User reviews spec?" [shape=diamond];
    "Invoke writing-plans" [shape=doublecircle];

    "Explore context\n(+ synthesis docs)" -> "Visual questions ahead?";
    "Visual questions ahead?" -> "Offer Visual Companion\n(own message)" [label="yes"];
    "Visual questions ahead?" -> "Resolve unknowns from synthesis" [label="no"];
    "Offer Visual Companion\n(own message)" -> "Resolve unknowns from synthesis";
    "Resolve unknowns from synthesis" -> "Tri-nature question\n(system level)";
    "Tri-nature question\n(system level)" -> "Portal vs Server?";
    "Portal vs Server?" -> "Entity-first questions\n(one at a time)";
    "Entity-first questions\n(one at a time)" -> "Propose 2-3 approaches";
    "Propose 2-3 approaches" -> "Present design sections";
    "Present design sections" -> "User approves design?";
    "User approves design?" -> "Present design sections" [label="no, revise"];
    "User approves design?" -> "Write design doc" [label="yes"];
    "Write design doc" -> "Spec self-review\n(fix inline)";
    "Spec self-review\n(fix inline)" -> "User reviews spec?";
    "User reviews spec?" -> "Write design doc" [label="changes requested"];
    "User reviews spec?" -> "Invoke writing-plans" [label="approved"];
}
```

## The Process

### Understanding the Idea

- Check out the current project state first (files, docs, recent commits, synthesis documents)
- Before asking detailed questions, assess scope: if the request describes multiple independent subsystems (e.g., "build a platform with chat, file storage, billing, and analytics"), flag this immediately. Don't spend questions refining details of a project that needs to be decomposed first.
- If the project is too large for a single spec, help the user decompose into sub-projects: what are the independent pieces, how do they relate, what order should they be built? Then brainstorm the first sub-project through the normal design flow. Each sub-project gets its own spec, plan, and implementation cycle.

### Tri-Nature Is the FIRST Question

For EVERY component, EVERY design decision, ask:
1. **What's the dependency?** (external system = Broker)
2. **What's the purpose?** (business logic = Service layer)
3. **What's the exposure?** (user/API = Exposer)

This is not optional. This is how StandardPowers thinks about everything. Before asking "what fields does Student have?", ask "what external systems does Student Management touch? What business logic does it need? How does the user interact with it?"

### Entity-First Design (Not Feature-First)

Think in terms of entities, not features. The question is not "what features do we need?" but "what entities exist in the domain?"

**Wrong:** "Feature 1: Student Registration. Feature 2: Grade Tracking. Feature 3: Course Management."

**Right:** "Entity: Student (properties, rules, relationships). Entity: Grade (properties, rules, relationships). Entity: Course (properties, rules, relationships). Workflow: Enrollment orchestrates Student + Course."

Each entity gets its own Foundation Service. Workflows that combine entities get Orchestration. This decomposition drives everything.

### UI-Driven Property Discovery

When an existing front-end is available (from `standardpowers:codebase-analysis`), entity properties come FROM the UI:

- Every form field = entity property
- Every dropdown = enum or reference entity
- Every grid column = entity property
- Every conditional display = business rule

When building new with no existing front-end, offer UI prototyping early. A rough page layout reveals properties and workflows faster than abstract discussion. Even a text description of "the page has fields for Name, Email, Department dropdown, and an Enroll button" is enough.

### Layer Depth Assessment Per Entity

For each entity, assess how deep the service stack needs to go. YAGNI applies aggressively.

| Question | If Yes | If No |
|----------|--------|-------|
| Does this entity just need CRUD? | Foundation only | - |
| Does it need ensure-exists, upsert, or verify? | Add Processing | Foundation only |
| Does a workflow combine this with other entities? | Add Orchestration | No Orchestration |
| Could it MAYBE need Processing later? | Foundation only. Add Processing when needed. | - |

Never add layers "just in case." A Foundation Service with five CRUD methods is a complete, tested, production-ready unit. Processing and Orchestration are added when the requirements demand them, not preemptively.

### Florance Pattern Validation

Any proposed Orchestration with dependencies MUST be checked for Two-Three compliance:

- **2-3 dependencies:** Correct. Proceed.
- **1 dependency:** This is not Orchestration. It's Processing or Foundation. Reclassify.
- **4+ dependencies:** Florance violation. Must decompose. Options:
  - Full normalisation: split into two Orchestrations with a Coordination layer
  - Semi-normalisation: combine two related Foundations into a Processing

### Portal vs Server Decision

Early in the design, ask:

> "Are we building a single-project Blazor Server app or a separated Portal (Blazor) + API (Controllers) architecture?"

**Single Blazor Server:** Simpler for one-person or small team projects. Pages inject services directly. No API layer. Faster to build.

**Portal + API:** Better for multi-consumer scenarios (mobile app, third-party integration). Pages call API controllers. Controllers are the Exposer layer.

This affects the solution structure, so decide it early.

### Exploring Approaches

- Propose 2-3 different approaches with trade-offs
- Present options conversationally with your recommendation and reasoning
- Lead with your recommended option and explain why
- Frame approaches in Standard terms (which entities, which layers, which brokers)

### Presenting the Design

- Once you believe you understand what you're building, present the design
- Scale each section to its complexity: a few sentences if straightforward, up to 200-300 words if nuanced
- Ask after each section whether it looks right so far
- Cover: solution structure, entities (with ALL properties), layers, brokers, exposers, exception strategy, test strategy
- Be ready to go back and clarify if something doesn't make sense

### Design for Isolation and Clarity

- Break the system into entities that each have one clear purpose
- Each entity has its own Foundation Service, its own exceptions, its own tests
- Entities communicate through well-defined interfaces (IEntityService)
- Can someone understand an entity without reading other entities? Can you change one without breaking others? If not, the boundaries need work.
- Smaller, well-bounded entities are easier to build and test. When an entity grows complex, consider decomposition.

### Working in Existing Standard Codebases

- Explore the current structure before proposing changes. Follow existing patterns.
- Where existing code has problems that affect the work (e.g., a Foundation Service missing validations, an Orchestration with too many dependencies), include targeted improvements as part of the design.
- Don't propose unrelated refactoring. Stay focused on what serves the current goal.

## After the Design

### Spec Output Format

The design document MUST include these sections:

```markdown
# {Project Name} — Design Specification

## Solution Structure
[Projects, their purposes, dependency graph]

## Entity Catalogue
[Every entity with ALL properties — type, nullability, default]

### {Entity}
| Property | Type | Required | Notes |
|----------|------|----------|-------|
| Id | Guid | Yes | Primary key |
| Name | string | Yes | Max 200 chars |
| Status | EntityStatus | Yes | Default: Draft |
| CreatedDate | DateTimeOffset | Yes | Server-assigned |
| UpdatedDate | DateTimeOffset? | No | Server-assigned on modify |

## Layer Map
[Per entity: Foundation / +Processing / +Orchestration]

### Foundation Only
- Student — CRUD, validation, standard lifecycle
- Course — CRUD, validation

### Foundation + Processing
- Enrollment — EnsureStudentExists before enrolling

### Orchestration
- GradeSubmission — combines Student + Course + Grade

## Broker Inventory
[Every broker: type, operations, external system]

| Broker | Type | External System | Operations |
|--------|------|-----------------|------------|
| StorageBroker | Entity | SQL Server / SQLite | CRUD per entity |
| DateTimeBroker | Support | System clock | GetCurrentDateTime |
| LoggingBroker | Support | ILogger | Log at all levels |
| EmailBroker | Entity | SMTP / SendGrid | SendAsync |

## Exception Strategy
[Which exception types per entity, SQL error codes handled]

## Exposer Plan
[Every page/controller with route, entity, and purpose]

| Route | Page/Controller | Entity | Purpose |
|-------|----------------|--------|---------|
| /students | StudentsPage | Student | List + search |
| /students/{id} | StudentDetailPage | Student | View + edit |
| /enrollment | EnrollmentPage | Enrollment | Enroll student in course |

## Test Strategy
[xUnit + Moq + FluentAssertions + ObjectFiller + DeepCloner per entity]
[Logic: [Fact] per CRUD, Validations: [Theory]+[MemberData], Exceptions: [Theory]+[MemberData]]
```

### Documentation

- Write the validated design (spec) to `docs/superpowers/specs/YYYY-MM-DD-<topic>-design.md`
  - (User preferences for spec location override this default)
- Commit the design document to git

### Spec Self-Review

After writing the spec document, look at it with fresh eyes:

1. **Placeholder scan:** Any "TBD", "TODO", incomplete sections, or vague requirements? Fix them.
2. **Internal consistency:** Do any sections contradict each other? Does the layer map match the entity catalogue? Does the exposer plan reference entities that exist?
3. **Entity completeness:** Does every entity have ALL its properties listed? Every property has a type? No "etc." or "and other fields"?
4. **Scope check:** Is this focused enough for a single implementation plan, or does it need decomposition?
5. **Ambiguity check:** Could any requirement be interpreted two different ways? If so, pick one and make it explicit.
6. **Florance check:** Does any Orchestration have more than 3 dependencies? If so, decompose.
7. **YAGNI check:** Is every Processing/Orchestration layer justified? Remove speculative layers.

Fix any issues inline. No need to re-review — just fix and move on.

### User Review Gate

After the spec review loop passes, ask the user to review the written spec before proceeding:

> "Spec written and committed to `<path>`. Please review it and let me know if you want to make any changes before we start writing out the implementation plan."

Wait for the user's response. If they request changes, make them and re-run the spec review loop. Only proceed once the user approves.

### Implementation

- Invoke `standardpowers:writing-plans` to create a detailed implementation plan
- Do NOT invoke any other skill. writing-plans is the next step.

## Key Principles

- **One question at a time** — Don't overwhelm with multiple questions
- **Multiple choice preferred** — Easier to answer than open-ended when possible
- **Tri-nature first** — Before ANY design detail, ask what's the dependency, purpose, exposure
- **Entity-first** — Think in entities, not features. Features emerge from entities.
- **YAGNI ruthlessly** — Remove speculative layers, remove speculative entities, remove speculative properties
- **Explore alternatives** — Always propose 2-3 approaches before settling
- **Incremental validation** — Present design section by section, get approval before moving on
- **Be flexible** — Go back and clarify when something doesn't make sense
- **Properties from UI** — When a front-end exists, properties come from form fields

## Visual Companion

A browser-based companion for showing mockups, diagrams, and visual options during brainstorming. Available as a tool — not a mode. Accepting the companion means it's available for questions that benefit from visual treatment; it does NOT mean every question goes through the browser.

**Offering the companion:** When you anticipate that upcoming questions will involve visual content (mockups, layouts, diagrams), offer it once for consent:
> "Some of what we're working on might be easier to explain if I can show it to you in a web browser. I can put together mockups, diagrams, comparisons, and other visuals as we go. This feature is still new and can be token-intensive. Want to try it? (Requires opening a local URL)"

**This offer MUST be its own message.** Do not combine it with clarifying questions, context summaries, or any other content. Wait for the user's response before continuing. If they decline, proceed with text-only brainstorming.

**Per-question decision:** Even after the user accepts, decide FOR EACH QUESTION whether to use the browser or the terminal. The test: **would the user understand this better by seeing it than reading it?**

- **Use the browser** for: mockups, wireframes, layout comparisons, architecture diagrams, entity relationship diagrams, Standard layer visualizations
- **Use the terminal** for: requirements questions, conceptual choices, tradeoff lists, A/B/C/D text options, scope decisions, entity property lists

If they agree to the companion, read the detailed guide before proceeding:
`skills/brainstorming/visual-companion.md`

## Anti-Patterns

| Anti-Pattern | Correct Approach |
|-------------|-----------------|
| "Let me scaffold the project first, we'll design as we go" | HARD GATE: design first, approve, then implement. |
| "What features do we need?" | "What entities exist in the domain?" Features emerge from entities. |
| "Let me add Processing just in case" | YAGNI. Foundation first. Add Processing when a requirement demands it. |
| "This Orchestration needs 5 services" | Florance violation. Decompose into two smaller Orchestrations. |
| "The entity catalogue can be refined later" | No. Every property, every type, NOW. The catalogue is the contract. |
| "TBD" anywhere in the spec | Fix it now or mark it "NEEDS CLARIFICATION" with a concrete question. |
| "Similar to Entity X" | Write it out fully. The engineer reads tasks independently. |
| "Skip the UI discussion, focus on back-end" | The UI reveals properties and workflows. It is first-class input. |
| Asking 3 questions in one message | One question at a time. Always. |
| Jumping to writing-plans without user spec approval | User MUST review the written spec before implementation planning begins. |
