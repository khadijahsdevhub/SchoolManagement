# NuGet Package Upgrade Plan

## Overview

**Target**: Fix NuGet vulnerabilities by upgrading all explicitly referenced packages to the latest stable versions supported by the .NET 10 solution.
**Scope**: Two projects: the ASP.NET Core application and its xUnit test project; no package version divergence or requested-version incompatibilities were found.

## Tasks

### 01-production-packages: Upgrade production package references

Update the package references in `SchoolManagementASPBackend/SchoolManagementASPBackend.csproj` to the assessed stable versions: ASP.NET Core packages to 10.0.15, `Microsoft.Data.SqlClient` to 7.1.2, EF Core Design/SqlServer to 10.0.15, EF Core Tools to 11.0.0, and Swashbuckle packages to 11.0.1. Review the corresponding API-diff artifacts; the quick assessment found no breaking changes, so migrate only issues surfaced by restore/build.

**Done when**: All production package references match the assessed versions, restore/build succeeds without errors or warnings, and no package API compatibility issue remains.

---

### 02-test-packages: Upgrade test package references

Update `StudentApi.Tests/SchoolManagementASPBackend.Tests.csproj` to the assessed stable versions: `coverlet.collector` 10.1.1, `Microsoft.AspNetCore.Mvc.Testing` 10.0.15, `Microsoft.EntityFrameworkCore.InMemory` 10.0.15, `Microsoft.NET.Test.Sdk` 18.12.0, `Moq` 4.21.0, `xunit.runner.visualstudio` 4.0.1, while retaining `xunit` at 2.9.3 because no newer supported version was selected. Resolve any test API changes surfaced by build/test execution.

**Done when**: All test package references match the assessed versions, the test project builds without errors or warnings, and its tests pass.

---

### 03-solution-validation: Validate the upgraded solution

Build the complete solution and run the test suite after both project package updates. Confirm the final package graph is restored, the vulnerability-fix scope is complete, and no regressions or warnings remain in either project.

**Done when**: The full solution builds warning-free, all tests pass, and the final package references are verified against the assessment.
