# StandardPowers

The Standard architecture skills for Claude Code. End-to-end C#/.NET/Blazor development combining Hassan Habib's "The Standard" with superpowers process discipline.

## Install

```bash
claude plugins add /path/to/standardpowers
```

## What This Does

StandardPowers guides Claude through the complete lifecycle of building Standard-compliant C# systems:

1. **Analyse** existing codebases and docs to extract entities, business rules, UI structure
2. **Design** using tri-nature decomposition: Brokers, Services, Exposers
3. **Plan** entity-by-entity, layer-by-layer, front-end first
4. **Build** with TDD (Logic, Validation, Exception per entity)
5. **Review** via dual independent agents (spec fidelity + standard compliance)
6. **Verify** with Standard-specific checklists
7. **Ship** with confidence

## Skills (19)

| Group | Skills |
|-------|--------|
| Bootstrap | using-standardpowers |
| Pre-Design | codebase-analysis, project-synthesis |
| Design | brainstorming, writing-plans, executing-plans |
| Standard Architecture | entity-scaffolding, layer-navigation, exception-mapping |
| TDD and Quality | test-driven-development, systematic-debugging, requesting-code-review, receiving-code-review, verification-before-completion |
| Execution | dispatching-parallel-agents, subagent-driven-development, using-git-worktrees, finishing-a-development-branch |
| Meta | writing-skills |

## Review Agents (2)

- **spec-fidelity-reviewer** — checks code against design spec
- **standard-compliance-reviewer** — checks code against Standard rules

## Reference Code

`references/` contains annotated Foundation Service and test examples from a production Standard-compliant application. These are pattern examples only. Entity names and properties come from your project's spec.

## Credits

- **The Standard** by Hassan Habib — https://github.com/hassanhabib/the-standard
- **Superpowers** by Jesse Vincent — https://github.com/obra/superpowers
