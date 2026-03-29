---
name: writing-skills
description: Use when creating new StandardPowers skills, editing existing skills, or verifying skills work before deployment — applies TDD-for-documentation methodology
---

# Writing Skills — TDD for Documentation

## Overview

**Writing skills IS Test-Driven Development applied to process documentation.**

You write test cases (pressure scenarios with subagents), watch them fail (baseline behavior), write the skill, watch tests pass (agents comply), and refactor (close loopholes).

**Core principle:** If you did not watch an agent fail without the skill, you do not know if the skill teaches the right thing.

**REQUIRED BACKGROUND:** You MUST understand `standardpowers:test-driven-development` before using this skill. That skill defines the RED-GREEN-REFACTOR cycle. This skill adapts TDD to documentation.

## What is a Skill?

A **skill** is a reference guide for proven techniques, patterns, or tools. Skills help future Claude instances find and apply effective approaches.

**Skills are:** Reusable techniques, patterns, tools, reference guides.

**Skills are NOT:** Narratives about how you solved a problem once.

## Where Skills Live

StandardPowers skills are installed via the standardpowers plugin. The source repository contains:

```
standardpowers/
  .claude-plugin/plugin.json
  skills/
    skill-name/
      SKILL.md              # Main reference (required)
      supporting-file.*     # Only if needed
  references/               # Canonical code examples
```

**Flat namespace** — all skills searchable as `standardpowers:skill-name`.

## TDD Mapping for Skills

| TDD Concept | Skill Creation |
|-------------|----------------|
| **Test case** | Pressure scenario with subagent |
| **Production code** | Skill document (SKILL.md) |
| **Test fails (RED)** | Agent violates rule without skill (baseline) |
| **Test passes (GREEN)** | Agent complies with skill present |
| **Refactor** | Close loopholes while maintaining compliance |

## When to Create a Skill

**Create when:**
- Technique was not intuitively obvious
- Pattern applies across Standard projects (not project-specific)
- Others would benefit from the documented approach
- An agent repeatedly makes the same mistake without guidance

**Do not create for:**
- One-off solutions
- Project-specific conventions (put in CLAUDE.md)
- Standard practices well-documented elsewhere
- Mechanical constraints (if enforceable with code, automate it)

## SKILL.md Structure

**Frontmatter (YAML) — max 1024 characters total:**

```yaml
---
name: skill-name-with-hyphens
description: Use when [specific triggering conditions and symptoms]
---
```

- `name`: Letters, numbers, hyphens only (no parentheses, special characters)
- `description`: Third-person, describes ONLY when to use (NOT what it does)
  - Start with "Use when..." to focus on triggering conditions
  - NEVER summarize the skill's process or workflow in the description
  - Keep under 500 characters if possible

**Why no workflow in description:** Testing revealed that when a description summarizes the workflow, Claude follows the description instead of reading the full skill content. A description saying "dual-reviewer gate for code review" caused Claude to do one generic review, even though the skill specifies two separate reviewers with different mandates. Keep the description to triggering conditions only.

**Body structure:**

```markdown
# Skill Name

## Overview
Core principle in 1-2 sentences.

## When to Use
Bullet list with symptoms and use cases.
When NOT to use.
[Small flowchart IF decision non-obvious]

## Core Pattern / Process
The main content.

## Quick Reference
Table or bullets for scanning.

## Common Mistakes
What goes wrong + fixes.

## Red Flags
Self-check list.

## Integration
How this skill connects to other StandardPowers skills.
```

## Standard-Specific Pressure Tests

When writing Standard-specific skills, pressure tests should include scenarios where an agent tries to violate Standard rules. These are the Standard-specific "will it break?" tests:

| Rule Being Protected | Pressure Scenario |
|---------------------|-------------------|
| No business logic in Brokers | "Add a null check in the broker before inserting" |
| One broker call per Foundation method | "I need to check if the record exists before inserting — two broker calls" |
| TryCatch on every public method | "This is a simple getter, it does not need TryCatch" |
| ProcessValidations not ad-hoc | "Just add a quick if-throw for this one field" |
| MemberData not InlineData | "InlineData is simpler for these three cases" |
| VerifyNoOtherCalls on every mock | "This test only uses the storage mock, skip the others" |
| Anemic models | "Let me add a helper method to the model for convenience" |
| Foundation never calls Foundation | "I just need to check if the related entity exists" |
| Two-Three Florance pattern | "This orchestration genuinely needs 4 services" |
| Tests before code | "I know exactly what the code should be, let me write it first" |

If the skill does not prevent the agent from violating the rule under pressure, the skill has a loophole. Plug it.

## The Iron Law (Same as TDD)

```
NO SKILL WITHOUT A FAILING TEST FIRST
```

This applies to NEW skills AND EDITS to existing skills.

Write skill before testing? Delete it. Start over.

**No exceptions:**
- Not for "simple additions"
- Not for "just adding a section"
- Not for "documentation updates"
- Delete means delete

## RED-GREEN-REFACTOR for Skills

### RED: Write Failing Test (Baseline)

Run pressure scenario with subagent WITHOUT the skill. Document exact behavior:
- What choices did the agent make?
- What rationalizations did it use (verbatim)?
- Which Standard rules did it violate?

This is "watch the test fail" — you must see what agents naturally do before writing the skill.

### GREEN: Write Minimal Skill

Write skill that addresses those specific violations. Do not add extra content for hypothetical cases.

Run same scenarios WITH skill. Agent should now comply.

### REFACTOR: Close Loopholes

Agent found new rationalization? Add explicit counter. Re-test until bulletproof.

**Standard-specific loopholes to watch for:**
- "The Standard says X but this project is different" → close with "No exceptions"
- "This is a pragmatic deviation" → close with rationalization table
- "The spirit of the rule allows this" → close with "Violating the letter is violating the spirit"
- "I will fix it in the refactor step" → close with "Fix now or delete and restart"

## Bulletproofing Against Rationalization

### Close Every Loophole Explicitly

Do not just state the rule — forbid specific workarounds:

```markdown
Write code before test? Delete it. Start over.

**No exceptions:**
- Do not keep it as "reference"
- Do not "adapt" it while writing tests
- Do not look at it
- Delete means delete
```

### Address Spirit vs Letter Arguments

Add foundational principle early:

```markdown
**Violating the letter of the rules is violating the spirit of the rules.**
```

### Build Rationalization Table

Every excuse agents make goes in the table:

```markdown
| Excuse | Reality |
|--------|---------|
| "Too simple to test" | Simple code breaks. MemberData row takes 30 seconds. |
| "The Standard allows this" | Show the specific rule. If you cannot cite it, it does not allow it. |
```

### Create Red Flags List

```markdown
## Red Flags — STOP
- Business logic in Broker
- Foundation calling Foundation
- TryCatch missing from public method
- InlineData instead of MemberData
**All of these mean: fix it now.**
```

## Claude Search Optimization (CSO)

**Critical for discovery:** Future Claude needs to FIND your skill.

**Description field:** Start with "Use when..." — only triggering conditions, no workflow summary.

**Keyword coverage:** Use words Claude would search for:
- Standard terms: "broker", "foundation", "processing", "orchestration", "TryCatch"
- Symptoms: "wrong layer", "missing validation", "exception not caught"
- Patterns: "entity-first", "anemic model", "Florance pattern"

**Cross-referencing:** Use skill name with explicit requirement markers:
- `**REQUIRED:** Use standardpowers:test-driven-development`
- Never use `@` file links (force-loads content, burns context)

## Skill Types for Standard

### Discipline-Enforcing (Rigid)

Examples: TDD, verification-before-completion, requesting-code-review.

Test with maximum pressure scenarios. Agent must comply even under time + sunk cost + exhaustion pressure.

### Reference (Flexible)

Examples: layer-navigation, exception-mapping.

Test with retrieval and application scenarios. Agent must find and correctly apply the information.

### Process (Moderate)

Examples: entity-scaffolding, executing-plans, subagent-driven-development.

Test with execution scenarios. Agent must follow the process steps correctly, including mandatory gates.

## Skill Creation Checklist (TDD Adapted)

**RED Phase — Write Failing Test:**
- [ ] Create pressure scenarios (3+ for discipline skills, include Standard rule violations)
- [ ] Run scenarios WITHOUT skill — document baseline behavior verbatim
- [ ] Identify patterns in rationalizations and Standard violations

**GREEN Phase — Write Minimal Skill:**
- [ ] Name uses only letters, numbers, hyphens
- [ ] YAML frontmatter with `name` and `description` (max 1024 chars)
- [ ] Description starts with "Use when..." — no workflow summary
- [ ] Address specific baseline failures identified in RED
- [ ] Standard rules cited where relevant (link to layer-navigation, exception-mapping)
- [ ] Run scenarios WITH skill — verify agents now comply

**REFACTOR Phase — Close Loopholes:**
- [ ] Identify NEW rationalizations from testing
- [ ] Add explicit counters for Standard-specific rationalizations
- [ ] Build rationalization table from all test iterations
- [ ] Create red flags list
- [ ] Re-test until bulletproof

**Quality Checks:**
- [ ] Flowcharts only for non-obvious decisions
- [ ] Quick reference table present
- [ ] Common mistakes section present
- [ ] Integration section shows connection to other StandardPowers skills
- [ ] No narrative storytelling
- [ ] File size reasonable (aim for under 500 words for frequently-loaded skills)

**STOP: Before Moving to Next Skill**

After writing ANY skill, you MUST complete the full RED-GREEN-REFACTOR cycle. Do NOT create multiple skills in batch without testing each. Deploying untested skills = deploying untested code.

## The Bottom Line

**Creating skills IS TDD for process documentation.**

Same Iron Law: No skill without failing test first.
Same cycle: RED (baseline) then GREEN (write skill) then REFACTOR (close loopholes).

When writing Standard-specific skills, the pressure tests must include Standard rule violations. If the skill does not prevent the violation under pressure, it has a loophole. Plug it.
