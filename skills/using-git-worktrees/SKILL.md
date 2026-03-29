---
name: using-git-worktrees
description: Use when starting feature work that needs isolation from current workspace or before executing Standard implementation plans — creates isolated git worktrees with safety verification
---

# Using Git Worktrees

## Overview

Git worktrees create isolated workspaces sharing the same repository, allowing work on multiple branches simultaneously without switching.

**Core principle:** Systematic directory selection + safety verification + Standard project validation = reliable isolation.

**Announce at start:** "I am using the using-git-worktrees skill to set up an isolated workspace."

## Branch Naming Convention

Standard projects use consistent branch naming:

| Scope | Pattern | Example |
|-------|---------|---------|
| Single entity | `feature/{entity-name}` | `feature/student` |
| Multi-entity capability | `feature/{capability-name}` | `feature/enrollment-system` |
| Bug fix | `fix/{entity-or-issue}` | `fix/student-validation` |
| Refactor | `refactor/{what}` | `refactor/broker-partial-split` |

Entity names are lowercase, singular. Capability names describe the feature, not the entities.

## Directory Selection Process

### 1. Check Existing Directories

```bash
ls -d .worktrees 2>/dev/null     # Preferred (hidden)
ls -d worktrees 2>/dev/null      # Alternative
```

**If found:** Use that directory. If both exist, `.worktrees` wins.

### 2. Check CLAUDE.md

```bash
grep -i "worktree.*director" CLAUDE.md 2>/dev/null
```

**If preference specified:** Use it without asking.

### 3. Ask User

If no directory exists and no CLAUDE.md preference:

```
No worktree directory found. Where should I create worktrees?

1. .worktrees/ (project-local, hidden)
2. ~/worktrees/<project-name>/ (global location)

Which would you prefer?
```

## Safety Verification

### For Project-Local Directories (.worktrees or worktrees)

**MUST verify directory is ignored before creating worktree:**

```bash
git check-ignore -q .worktrees 2>/dev/null || git check-ignore -q worktrees 2>/dev/null
```

**If NOT ignored:**

1. Add appropriate line to .gitignore
2. Commit the change
3. Proceed with worktree creation

**Why critical:** Prevents accidentally committing worktree contents to repository.

### For Global Directory

No .gitignore verification needed — outside project entirely.

## Creation Steps

### 1. Detect Project Name

```bash
project=$(basename "$(git rev-parse --show-toplevel)")
```

### 2. Create Worktree

```bash
# Determine branch name
BRANCH_NAME="feature/{entity-or-capability}"

# Determine full path
path=".worktrees/$BRANCH_NAME"
# or: path="~/worktrees/$project/$BRANCH_NAME"

# Create worktree with new branch
git worktree add "$path" -b "$BRANCH_NAME"
cd "$path"
```

### 3. Verify Standard Solution Structure

After creating the worktree, verify the expected Standard project layout exists:

```bash
# Check main project
ls *.sln 2>/dev/null || echo "WARNING: No solution file"

# Check expected project structure
for dir in "Models" "Brokers" "Services"; do
    ls -d */$dir 2>/dev/null || echo "WARNING: No $dir directory found"
done

# Check test project
ls -d *.Tests.Unit 2>/dev/null || echo "WARNING: No unit test project"
```

**If structure looks wrong:** Report to user — may be in the wrong directory or solution has different layout.

### 4. Run Project Build

For .NET Standard projects:

```bash
dotnet restore
dotnet build
```

**If NuGet packages are missing:** `dotnet restore` before build.

### 5. Run Tests for Clean Baseline

```bash
dotnet test
```

**If tests fail:** Report failures, ask whether to proceed or investigate. Pre-existing failures must be noted before starting new work.

**If tests pass:** Report ready.

### 6. Report Location

```
Worktree ready at <full-path>
Branch: <branch-name>
Solution structure verified: <project-count> projects found
Tests passing (<N> tests, 0 failures)
Ready to implement <feature-name>
```

## Quick Reference

| Situation | Action |
|-----------|--------|
| `.worktrees/` exists | Use it (verify ignored) |
| `worktrees/` exists | Use it (verify ignored) |
| Both exist | Use `.worktrees/` |
| Neither exists | Check CLAUDE.md then ask user |
| Directory not ignored | Add to .gitignore + commit |
| Tests fail during baseline | Report failures + ask |
| Solution structure unexpected | Report to user before proceeding |
| Single entity work | Branch: `feature/{entity-name}` |
| Multi-entity work | Branch: `feature/{capability-name}` |

## Common Mistakes

### Skipping ignore verification

- **Problem:** Worktree contents get tracked, pollute git status
- **Fix:** Always use `git check-ignore` before creating project-local worktree

### Assuming directory location

- **Problem:** Creates inconsistency, violates project conventions
- **Fix:** Follow priority: existing > CLAUDE.md > ask

### Proceeding with failing tests

- **Problem:** Cannot distinguish new bugs from pre-existing issues
- **Fix:** Report failures, get explicit permission to proceed

### Not verifying solution structure

- **Problem:** Start working in wrong directory or with missing projects
- **Fix:** Check for .sln, Models/, Brokers/, Services/, Tests.Unit/ after creation

## Red Flags

**Never:**
- Create worktree without verifying it is ignored (project-local)
- Skip baseline test verification
- Proceed with failing tests without asking
- Assume directory location when ambiguous
- Skip CLAUDE.md check
- Start implementation before confirming solution structure

**Always:**
- Follow directory priority: existing > CLAUDE.md > ask
- Verify directory is ignored for project-local
- Run build + tests for clean baseline
- Report location and status clearly
- Use Standard branch naming conventions

## Integration

**Called by:**
- `standardpowers:executing-plans` — set up isolated workspace before execution
- `standardpowers:subagent-driven-development` — set up workspace before dispatching
- `standardpowers:brainstorming` — when design is approved and implementation follows

**Pairs with:**
- `standardpowers:finishing-a-development-branch` — cleanup after work complete
