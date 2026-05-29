# 02-update-tfm-and-packages: Update target framework and packages

Update project file TFM from net9.0 to net10.0. Upgrade EF Core packages (Design & SQLite) from 9.0.2 to 10.0.8.

**Done when**: Project targets net10.0, all packages upgraded to 10.x versions, project file saved.

## Research Findings

### Project Details
- File: GloboticketWeb/GloboticketWeb.csproj
- Current TFM: net9.0
- Target TFM: net10.0
- Package management: Standard (non-CPM)

### Packages to Update
1. Microsoft.EntityFrameworkCore.Design: 9.0.2 → 10.0.8
2. Microsoft.EntityFrameworkCore.Sqlite: 9.0.2 → 10.0.8

### Changes Required
1. Update `<TargetFramework>` from net9.0 to net10.0
2. Update both EF Core package versions to 10.0.8
