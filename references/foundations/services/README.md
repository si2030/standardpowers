# Foundation Service Reference — StandardPowers

These files are annotated copies of a production Foundation Service from a Standard-compliant application. They serve as structural references for code generation.

## How to Use These References

1. **Pattern, not content** — Carry forward the structural patterns (TryCatch wrapping, ProcessValidations, partial class decomposition, validation phase ordering). Do NOT copy entity names, property names, or specific validation rules.
2. **Read the annotations** — Every file has a comment block at the top explaining exactly which patterns it demonstrates and what to carry forward.
3. **Follow the dot-notation naming** — File names encode responsibility: `Service.Exceptions.cs`, `Service.Validations.Register.cs`, etc.

## File Index

| File | Purpose | Key Patterns |
|------|---------|-------------|
| `IUserService.cs` | Interface contract | Standard verb naming (Register, RetrieveAll, RetrieveById, Modify, Remove), `ValueTask<T>` returns, pagination signature |
| `UserService.cs` | Main partial class | Constructor DI, TryCatch-wrapped public methods, validation-before-work, server-side timestamp/status, reflection-based change detection |
| `UserService.Exceptions.cs` | TryCatch exception boundary | Delegate types, exception mapping by specificity, SQL error code switch, three severity levels (validation/dependency/critical) |
| `UserService.Validations.cs` | ProcessValidations engine | Reusable validation loop, dynamic Rule `{Condition, Message}` shape, accumulate-then-throw via `ThrowIfContainsErrors()` |
| `UserService.Validations.Register.cs` | Register (Add) validation | Null circuit-breaker, two-phase validation (field + audit), ID-must-be-default, audit defaults for new entities |
| `UserService.Validations.Modify.cs` | Modify (Update) validation | Three-phase validation (field + audit + storage), temporal consistency checks, optimistic concurrency via date matching |
| `UserService.Validations.Retrieve.cs` | Retrieve validation | Two-step retrieve (ID + storage null), pagination parameter validation, optional-parameter-valid-or-null, instance-level config in rules |
| `UserService.Validations.Delete.cs` | Delete validation | Minimal two-check pattern, direct throw (no accumulation), NotFoundModelException for missing entities |

## Architecture Summary

A Foundation Service follows this structure:

```
IEntityService.cs                          — Interface (5 Standard verbs)
EntityService.cs                           — Main class: DI, public methods, helpers
EntityService.Exceptions.cs                — TryCatch boundary (ALL exceptions handled here)
EntityService.Validations.cs               — ProcessValidations reusable engine
EntityService.Validations.Register.cs      — Add/Create validation rules
EntityService.Validations.Modify.cs        — Update validation rules
EntityService.Validations.Retrieve.cs      — Get/List validation rules
EntityService.Validations.Delete.cs        — Remove validation rules
```

Every public method follows the same flow:
```
Public Method → TryCatch wraps → Validate → Broker call → Log → Return
                     ↓ on failure
              Exception mapping → Log → Throw typed exception
```

Validation phases per verb:
- **Register**: null check (circuit break) → field rules → audit rules
- **Modify**: null check → field rules → audit rules → storage existence → storage consistency
- **Retrieve**: ID validation → storage null check (single); pagination + filter rules (list)
- **Delete**: ID validation → storage null check
