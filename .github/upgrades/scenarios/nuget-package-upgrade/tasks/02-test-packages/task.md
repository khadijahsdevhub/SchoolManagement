# 02-test-packages: Upgrade test package references

Update `StudentApi.Tests/SchoolManagementASPBackend.Tests.csproj` to the assessed stable versions: `coverlet.collector` 10.1.1, `Microsoft.AspNetCore.Mvc.Testing` 10.0.15, `Microsoft.EntityFrameworkCore.InMemory` 10.0.15, `Microsoft.NET.Test.Sdk` 18.12.0, `Moq` 4.21.0, `xunit.runner.visualstudio` 4.0.1, while retaining `xunit` at 2.9.3 because no newer supported version was selected. Resolve any test API changes surfaced by build/test execution.

## Research Findings

- **Project affected**: `StudentApi.Tests/SchoolManagementASPBackend.Tests.csproj`, an SDK-style `net10.0` xUnit test project referencing the production project.
- **Package management**: Central Package Management is not enabled; versions are directly defined in this project file.
- **Current to assessed versions**:
  - `coverlet.collector`: 6.0.4 -> 10.1.1
  - `Microsoft.AspNetCore.Mvc.Testing`: 10.0.11 -> 10.0.15 (already aligned during the production task to avoid NU1605)
  - `Microsoft.EntityFrameworkCore.InMemory`: 10.0.7 -> 10.0.15
  - `Microsoft.NET.Test.Sdk`: 17.14.1 -> 18.12.0
  - `Moq`: 4.20.72 -> 4.21.0
  - `xunit`: retain 2.9.3
  - `xunit.runner.visualstudio`: 3.1.4 -> 4.0.1
- **Assessment**: All target versions are unified and compatible with .NET 10; quick API diffs reported no breaking changes.
- **Prior validation**: The full solution build passed after the MVC testing alignment. A test run had 37 passes and 7 behavioral failures unrelated to package restore/compilation; re-run after these updates.

**Done when**: All test package references match the assessed versions, the test project builds without errors or warnings, and its tests pass.
