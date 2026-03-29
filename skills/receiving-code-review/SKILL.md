---
name: receiving-code-review
description: Use when receiving code review feedback from spec fidelity or standard compliance reviewers, before implementing suggestions — requires technical verification against Standard rules, not blind agreement
---

# Receiving Code Review

## Overview

Code review requires technical evaluation, not performative agreement or blind implementation.

**Core principle:** Verify before implementing. Reviewers can be wrong. Standard rules are the arbiter.

## The Response Pattern

```
WHEN receiving review feedback (from either reviewer):

1. READ: Complete feedback without reacting
2. VERIFY: Check each finding against the actual code and Standard rules
3. CLASSIFY: Real issue or false positive?
4. RESPOND: Fix real issues, push back on false positives with reasoning
5. IMPLEMENT: One item at a time, verify each fix
```

## Forbidden Responses

**NEVER say:**
- "You're absolutely right!"
- "Great catch!"
- "Let me implement that now" (before verification)

**INSTEAD:**
- Verify the finding against the code
- If real: fix it silently, or state briefly what changed
- If wrong: explain why with reference to Standard rules

## Verifying Against Standard Rules

Before assuming a reviewer is correct, check their finding against the authoritative sources:

**For Standard Compliance findings:**
Consult `standardpowers:layer-navigation` and `standardpowers:exception-mapping`. These are the definitive rules. If the reviewer's finding contradicts these skills, the reviewer is wrong.

**Common false positives from Standard Compliance Reviewer:**

| Reviewer Claims | Check This | May Be Wrong Because |
|-----------------|------------|----------------------|
| "Foundation has two broker calls" | Count STORAGE broker calls only | Support broker calls (IDateTimeBroker, ILoggingBroker) do not count. A method calling storageBroker.InsertAsync + dateTimeBroker.GetCurrentDateTime is valid. |
| "Processing has wrong dependencies" | Check if dependency is Foundation or support broker | Processing can have one Foundation + support brokers (DateTime, Logging). |
| "This logic belongs in Processing" | Check if the method does one broker call | If Foundation method does one storage operation with validation, it is correctly Foundation. Processing is for multi-step same-entity logic. |
| "Missing exception class" | Count all 11 against entity-scaffolding list | Some entities may not need InvalidReference if they have no FK relationships. |
| "Validation order wrong" | Check: null circuit-break, structural, logical, external | Reviewer may confuse structural and logical. String.IsNullOrWhiteSpace is structural. Date range check is logical. |
| "Model is not anemic — has constructor" | Check if it is a parameterless default | Implicit default constructor is fine. Explicit constructor with parameters is not. |

**For Spec Fidelity findings:**

| Reviewer Claims | Check This | May Be Wrong Because |
|-----------------|------------|----------------------|
| "Missing feature X" | Read the spec — was X actually specified? | Reviewer may be inferring requirements not in the spec. |
| "Extra code not in spec" | Check if it is infrastructure (TryCatch, ProcessValidations) | Standard infrastructure code is always required, even if not explicitly in the spec. |
| "Wrong property type" | Check spec vs implementation | Reviewer may not understand that Guid is the Standard choice for Id, DateTimeOffset for dates. |
| "Test coverage incomplete" | Count: Logic [Fact] + Validation [Theory] + Exception [Theory] per CRUD | Reviewer may expect integration tests, which are not part of Foundation TDD. |

## When Reviewer Is Right

Fix the issue. State what changed briefly. No performative gratitude.

```
Correct:  "Fixed. ValidateOnAdd was missing null circuit-break before ProcessValidations."
Correct:  [Just fix it — the code diff shows you heard the feedback]

Wrong:    "Great catch! You're absolutely right that..."
Wrong:    "Thanks for finding that!"
```

## When Reviewer Is Wrong

Push back with specific Standard rule references:

```
Correct:  "This Foundation method has one storage broker call (InsertAsync).
           The dateTimeBroker.GetCurrentDateTime() call is a support broker,
           which is allowed from any service layer per layer-navigation rules."

Correct:  "The spec does not specify a PurchaseDate validation. The reviewer
           is inferring a requirement. The model has PurchaseDate as nullable
           DateTimeOffset per the spec."

Wrong:    Silently implementing a change that makes the code non-Standard-compliant.
Wrong:    Accepting without checking because "the reviewer must know better."
```

## When Fix Requires Layer Restructuring

If a finding reveals code is in the wrong layer (e.g., "this business logic is in the Broker" or "this should be Processing, not Foundation"):

**Do NOT manually move files around.** Instead:

1. Verify the reviewer's layer assessment against `standardpowers:layer-navigation`
2. If confirmed, invoke `standardpowers:entity-scaffolding` to re-scaffold at the correct layer
3. Move the logic into the new scaffold following TDD (the tests may need restructuring too)
4. Delete the incorrectly-placed code

This prevents the common mistake of moving code without updating tests, exceptions, and naming.

## Implementation Order for Multiple Findings

```
FOR multi-item review feedback:
  1. Verify ALL findings first (classify: real issue or false positive)
  2. Push back on false positives with reasoning
  3. Then implement real fixes in this order:
     a. Exception handling gaps (safety first)
     b. Missing validations (correctness second)
     c. Missing tests (coverage third)
     d. Naming/structure issues (consistency last)
  4. Verify each fix individually (build + tests)
  5. After all fixes: full build + full test run
```

## Handling Contradictions Between Reviewers

If the Spec Fidelity reviewer says "add feature X" but the Standard Compliance reviewer says "feature X violates layer rules":

1. Check the spec — is X actually specified, or is the spec reviewer inferring?
2. Check the Standard rules — does X genuinely violate, or is the compliance reviewer over-applying?
3. If genuine contradiction: escalate to the user. Do not resolve architectural contradictions unilaterally.
4. If one reviewer is wrong: push back on that reviewer's finding with evidence.

## Gracefully Correcting Your Pushback

If you pushed back and the reviewer was actually right:

```
Correct:  "Verified — the TryCatch is missing the DbUpdateConcurrencyException catch.
           The exception mapping was incomplete. Fixed."

Wrong:    Long apology or over-explanation of why you pushed back.
```

State the correction factually and move on.

## Red Flags

| Mistake | Fix |
|---------|-----|
| Blindly implementing all findings | Verify each against Standard rules first |
| Performative agreement | Just fix it or push back technically |
| Ignoring findings because "I know better" | Always verify — you might be wrong |
| Implementing without checking Standard rules | Consult layer-navigation and exception-mapping |
| Partial implementation of findings | Address all confirmed findings before re-review |
| Accepting layer restructuring suggestion without verifying | Check layer-navigation — reviewer may misclassify |

## The Bottom Line

Reviewers are agents with focused mandates. They are usually right but not always. Standard rules documented in `standardpowers:layer-navigation` and `standardpowers:exception-mapping` are the arbiter.

Verify. Fix or push back. No performative agreement. Technical rigor always.
