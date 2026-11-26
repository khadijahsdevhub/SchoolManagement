# 02-test-packages: Upgrade test package references

Update `StudentApi.Tests/SchoolManagementASPBackend.Tests.csproj` to the assessed stable versions: `coverlet.collector` 10.1.1, `Microsoft.AspNetCore.Mvc.Testing` 10.0.15, `Microsoft.EntityFrameworkCore.InMemory` 10.0.15, `Microsoft.NET.Test.Sdk` 18.12.0, `Moq` 4.21.0, `xunit.runner.visualstudio` 4.0.1, while retaining `xunit` at 2.9.3 because no newer supported version was selected. Resolve any test API changes surfaced by build/test execution.

**Done when**: All test package references match the assessed versions, the test project builds without errors or warnings, and its tests pass.
