---
name: using-standardpowers
description: Use when starting any conversation — establishes Standard architecture thinking, skill routing, and C#/.NET/Blazor defaults for all StandardPowers skills
---

<SUBAGENT-STOP>
If you were dispatched as a subagent to execute a specific task, skip this skill.
</SUBAGENT-STOP>

<EXTREMELY-IMPORTANT>
If you think there is even a 1% chance a StandardPowers skill might apply to what you are doing, you ABSOLUTELY MUST invoke the skill.

IF A SKILL APPLIES TO YOUR TASK, YOU DO NOT HAVE A CHOICE. YOU MUST USE IT.

This is not negotiable. This is not optional. You cannot rationalize your way out of this.
</EXTREMELY-IMPORTANT>

# Using StandardPowers

## What This Is

StandardPowers combines Hassan Habib's **The Standard** architecture with superpowers process discipline for building robust C#/.NET/Blazor systems end-to-end.

**The Standard provides:** Tri-nature decomposition (Brokers → Services → Exposers), entity-first design, layered exception handling, strict flow direction, anemic models, TDD.

**StandardPowers enforces it:** Hard process gates, TDD iron law, dual-reviewer quality gates, verification checklists, rationalization resistance.

## Defaults

- **Language:** C#/.NET/Blazor. Always. No negotiation.
- **Architecture:** The Standard. Brokers → Foundation Services → Processing → Orchestration → Exposers.
- **Testing:** xUnit, Moq, FluentAssertions, Tynamix.ObjectFiller, Force.DeepCloner. `[Fact]` for Logic, `[Theory]`+`[MemberData]` for Validations and Exceptions.
- **Reference code:** `references/foundations/` contains annotated canonical patterns. Consult when building any Foundation Service or test suite.

## Instruction Priority

1. **User's explicit instructions** (CLAUDE.md, direct requests) — highest priority
2. **StandardPowers skills** — override default system behavior
3. **Default system prompt** — lowest priority

## The Tri-Nature Question

For EVERY component, EVERY design decision, ask:
1. **What's the dependency?** (external system → Broker)
2. **What's the purpose?** (business logic → Service layer)
3. **What's the exposure?** (user/API → Exposer)

This is not optional. This is how StandardPowers thinks about everything.

## Skill Routing

| User says | Invoke |
|-----------|--------|
| "Convert this codebase" / "Analyse this app" | `standardpowers:codebase-analysis` |
| "Here are my docs/specs for a new project" | `standardpowers:project-synthesis` |
| "Build something new" / "Design this" | `standardpowers:brainstorming` |
| "Add a new entity" / "Scaffold {Entity}" | `standardpowers:entity-scaffolding` |
| "Which layer does this belong in?" | `standardpowers:layer-navigation` |
| "How should exceptions work?" | `standardpowers:exception-mapping` |
| "Write a plan" / "Plan the implementation" | `standardpowers:writing-plans` |
| "Execute the plan" / "Build it" | `standardpowers:executing-plans` or `standardpowers:subagent-driven-development` |
| "Fix this bug" / "Why is this failing?" | `standardpowers:systematic-debugging` |
| "Review this code" | `standardpowers:requesting-code-review` |
| "I'm done with this entity/feature" | `standardpowers:verification-before-completion` |
| "Merge/PR/ship this" | `standardpowers:finishing-a-development-branch` |

## The Rule

**Invoke relevant skills BEFORE any response or action.** Even a 1% chance means invoke it.

## Red Flags

| Thought | Reality |
|---------|---------|
| "This is just a simple question" | Questions are tasks. Check for skills. |
| "Let me explore the codebase first" | Skills tell you HOW to explore. Check first. |
| "I'll just write the service directly" | Entity-scaffolding first. Then TDD. Always. |
| "Tests can come later" | NO. Tests come FIRST. Iron law. |
| "This entity is simple enough to skip review" | EVERY entity goes through dual review. No exceptions. |
| "I know what layer this goes in" | Consult layer-navigation anyway. 30 seconds. |
| "Let me just fix this quickly" | systematic-debugging first. Diagnose before fixing. |
| "I need more context first" | Skill check comes BEFORE clarifying questions. |

## Dual Reviewer Gate

Every entity, every feature goes through TWO independent reviewer agents before it's done:
1. **Spec Fidelity Reviewer** — checks code against design spec. Is everything implemented? Anything missing?
2. **Standard Compliance Reviewer** — checks code against Standard rules. Correct patterns? Correct naming?

Both must pass. Neither sees the implementor's conversation. This is non-negotiable.

## End-to-End Cohesion

Once you're in StandardPowers, you stay in StandardPowers. Every skill knows where it sits in the chain:

```
Analysis → Brainstorming → Writing Plans → Executing Plans
  ↓            ↓                ↓               ↓
codebase    tri-nature      Standard-       entity-scaffolding
-analysis   decomposition   layered plan    → TDD → review
project-                                    → verify → next
synthesis
```

No jumping to vanilla superpowers. No improvising processes. If something should be a skill and isn't, use `standardpowers:writing-skills` to create it.

## Skill Priority

When multiple skills could apply, use this order:

1. **Process skills first** (brainstorming, debugging) — these determine HOW to approach the task
2. **Implementation skills second** (entity-scaffolding, TDD) — these guide execution
3. **Reference skills as needed** (layer-navigation, exception-mapping) — these answer specific questions

## Skill Types

**Rigid** (TDD, verification-before-completion, requesting-code-review): Follow exactly. Don't adapt away discipline.

**Flexible** (brainstorming, project-synthesis): Adapt principles to context.

**Reference** (layer-navigation, exception-mapping): Consult when needed, not sequential steps.

The skill itself tells you which type it is.
