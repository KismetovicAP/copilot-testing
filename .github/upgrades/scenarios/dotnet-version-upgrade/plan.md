# .NET 9 to .NET 10 Upgrade Plan

## Overview

**Target**: GloboticketWeb.csproj (ASP.NET Core Razor Pages)
**Scope**: Single project, ~1.2k LOC, SDK-style, 2 packages to upgrade

## Tasks

### 01-prerequisites: Validate environment and backup

Verify .NET 10 SDK installed, solution builds cleanly on .NET 9, all tests pass. Create restore point.

**Done when**: .NET 10 SDK confirmed available, solution builds without errors, all tests pass, git commit created as baseline.

---

### 02-update-tfm-and-packages: Update target framework and packages

Update project file TFM from net9.0 to net10.0. Upgrade EF Core packages (Design & SQLite) from 9.0.2 to 10.0.8.

**Done when**: Project targets net10.0, all packages upgraded to 10.x versions, project file saved.

---

### 03-fix-behavioral-changes: Address API behavioral changes

Review and test `UseExceptionHandler` behavioral change. Verify exception handling middleware works as expected in .NET 10.

**Done when**: Exception handling tested and verified working, no unexpected behavior in error scenarios.

---

### 04-validate: Build and test solution

Full solution build with all warnings fixed. Run all tests and verify application functionality.

**Done when**: Solution builds with zero errors and zero warnings, all tests pass, application runs successfully.
