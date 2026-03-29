---
name: finishing-a-development-branch
description: Use when all entities are complete, all tests pass, both reviewers passed, and you need to decide how to integrate the work — guides merge, PR, or cleanup
---

# Finishing a Development Branch

## Overview

Guide completion of Standard development work by verifying all quality gates, presenting clear options, and handling the chosen workflow.

**Core principle:** Verify tests + verify both reviewers passed + present options + execute choice + clean up.

**Announce at start:** "I am using the finishing-a-development-branch skill to complete this work."

## The Process

### Step 1: Pre-Merge Verification

**Before presenting options, verify ALL of these:**

```bash
# 1. Full test suite passes
dotnet test

# 2. Build clean (zero warnings)
dotnet build

# 3. Confirm both reviewers passed for every entity in the branch
# (Check your review records — each entity must have both PASS results)
```

**If tests fail:**
```
Tests failing (<N> failures). Must fix before completing:

[Show failures]

Cannot proceed with merge/PR until tests pass.
```

Stop. Do not proceed to Step 2.

**If build has warnings:**
```
Build has <N> warnings. Must resolve before completing:

[Show warnings]

Zero warnings required for Standard projects.
```

Stop. Fix warnings first.

**If any entity missing reviewer approval:**
```
Entity <name> has not passed dual review.
Must complete standardpowers:requesting-code-review before finishing.
```

Stop. Complete the review gate.

### Step 2: Determine Base Branch

```bash
git merge-base HEAD main 2>/dev/null || git merge-base HEAD master 2>/dev/null
```

Or ask: "This branch split from main — is that correct?"

### Step 3: Present Options

Present exactly these 4 options:

```
Implementation complete. All tests pass. All entities reviewed. What would you like to do?

1. Merge back to <base-branch> locally
2. Push and create a Pull Request
3. Keep the branch as-is (I will handle it later)
4. Discard this work

Which option?
```

### Step 4: Execute Choice

#### Option 1: Merge Locally

```bash
git checkout <base-branch>
git pull
git merge <feature-branch>
dotnet test                    # Verify on merged result
git branch -d <feature-branch>
```

Then: Cleanup worktree (Step 5).

#### Option 2: Push and Create PR

```bash
git push -u origin <feature-branch>

gh pr create --title "<title>" --body "$(cat <<'EOF'
## Summary
<2-3 bullets describing what was built>

## Entities
<list of entities added/modified>

## Layers Touched
<Foundation / Processing / Orchestration / Exposer>

## Test Coverage
- Logic tests: <N> [Fact] tests
- Validation tests: <N> [Theory] tests across <N> MemberData cases
- Exception tests: <N> [Theory] tests across <N> MemberData cases
- Total: <N> tests, 0 failures

## Review Status
- Spec Fidelity Reviewer: PASS (all entities)
- Standard Compliance Reviewer: PASS (all entities)

## Verification
- Build: 0 errors, 0 warnings
- All tests passing
- Standard compliance verified per entity
EOF
)"
```

PR description includes Standard-specific information: entities, layers, test breakdown by type, and reviewer status. This makes the PR self-documenting for Standard projects.

Then: Cleanup worktree (Step 5).

#### Option 3: Keep As-Is

Report: "Keeping branch <name>. Worktree preserved at <path>."

**Do not cleanup worktree.**

#### Option 4: Discard

**Confirm first:**
```
This will permanently delete:
- Branch <name>
- All commits: <commit-list>
- Worktree at <path>

Type 'discard' to confirm.
```

Wait for exact confirmation.

If confirmed:
```bash
git checkout <base-branch>
git branch -D <feature-branch>
```

Then: Cleanup worktree (Step 5).

### Step 5: Cleanup Worktree

**For Options 1, 2, 4:**

Check if in worktree:
```bash
git worktree list | grep $(git branch --show-current)
```

If yes:
```bash
git worktree remove <worktree-path>
```

**For Option 3:** Keep worktree.

## Quick Reference

| Option | Merge | Push | Keep Worktree | Cleanup Branch |
|--------|-------|------|---------------|----------------|
| 1. Merge locally | Yes | No | No | Yes |
| 2. Create PR | No | Yes | Yes | No |
| 3. Keep as-is | No | No | Yes | No |
| 4. Discard | No | No | No | Yes (force) |

## Pre-Merge Checklist

All of these must be true before presenting options:

- [ ] All tests pass (fresh run, not cached)
- [ ] Build succeeds with zero warnings
- [ ] Every entity passed Spec Fidelity Review
- [ ] Every entity passed Standard Compliance Review
- [ ] `standardpowers:verification-before-completion` run for every entity
- [ ] No BLOCKED or NEEDS_CONTEXT status from any implementer

If any box is unchecked, do not present options. Fix the issue first.

## Common Mistakes

**Skipping pre-merge verification**
- **Problem:** Merge broken or non-Standard-compliant code
- **Fix:** Always verify before offering options

**PR description missing Standard details**
- **Problem:** Reviewer cannot assess Standard compliance from PR
- **Fix:** Include entities, layers, test breakdown, reviewer status

**Open-ended questions**
- **Problem:** "What should I do next?" is ambiguous
- **Fix:** Present exactly 4 structured options

**No confirmation for discard**
- **Problem:** Accidentally delete work
- **Fix:** Require typed "discard" confirmation

## Red Flags

**Never:**
- Proceed with failing tests
- Merge without verifying both reviewers passed for every entity
- Delete work without typed confirmation
- Force-push without explicit request
- Present options before verification is complete
- Merge with build warnings

**Always:**
- Verify tests + build + review status before offering options
- Present exactly 4 options
- Include Standard-specific PR description
- Get typed confirmation for Option 4
- Clean up worktree for Options 1 and 4 only

## Integration

**Called by:**
- `standardpowers:subagent-driven-development` — after all entities complete
- `standardpowers:executing-plans` — after all phases complete

**Pairs with:**
- `standardpowers:using-git-worktrees` — cleans up worktree created by that skill
