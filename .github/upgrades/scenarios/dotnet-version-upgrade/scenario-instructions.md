# .NET Version Upgrade: .NET 9 → .NET 10

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: net10.0 (LTS)

## Source Control
- **Source Branch**: main
- **Working Branch**: main (working directly on main per user request)
- **Commit Strategy**: After Each Task

## Upgrade Options

### Strategy
**Upgrade Strategy**: All-at-Once

## Strategy
**Selected**: All-at-Once
**Rationale**: Single project, SDK-style, modern .NET to modern .NET, no dependency graph to manage.

### Execution Constraints
- Single atomic upgrade — all components updated together
- Validate full solution build after upgrade
- Package updates and TFM change in single task
