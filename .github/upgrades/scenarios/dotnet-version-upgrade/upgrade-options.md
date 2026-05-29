# Upgrade Options — GloboticketWeb

Assessment: 1 project (net9.0 → net10.0), SDK-style, ASP.NET Core Razor Pages, 2 packages need upgrade, 1 behavioral change

---

## Strategy

### Upgrade Strategy

| Value | Description |
|-------|-------------|
| **All-at-Once** (selected) | Upgrade the project in a single atomic pass. With only one project and straightforward compatibility, this is the fastest approach. |

**Why**: Single project, SDK-style, modern .NET to modern .NET, no dependency graph to manage.

---

## Assessment Notes

- **Project**: GloboticketWeb (ASP.NET Core Razor Pages)
- **Current**: net9.0 → **Target**: net10.0
- **Packages**: 2 packages need upgrade (EF Core Design & SQLite: 9.0.2 → 10.0.8)
- **API Issues**: 1 behavioral change in `UseExceptionHandler` (low impact, requires testing)
- **Complexity**: 🟢 Low (1234 LOC, 26 code files, 2 files with incidents)

No other upgrade options are applicable — this is a straightforward modern .NET version bump with package updates.
