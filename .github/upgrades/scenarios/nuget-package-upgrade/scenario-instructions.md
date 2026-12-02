# NuGet Package Upgrade

## Strategy
Upgrade all package references in the solution to the latest stable versions supported by the .NET 10 target framework, then resolve API changes and validate the full solution.

## Preferences
- **Flow Mode**: Automatic
- **Package Scope**: All package references in the solution
- **Version Policy**: Latest stable supported versions
- **Commit Strategy**: After Each Task

## Source Control
- **Source Branch**: working_branch
- **Working Branch**: working_branch
- **Pending Changes**: Committed before initialization
- **Branch Sync**: Disabled (source and working branch are the same)

## Decisions
- Upgrade all package references explicitly listed in the solution projects; do not include unrelated transitive packages.
- Use the quick assessment by default; enable full source scan only if assessment findings require exact breaking-change locations.
- No version divergence or requested-version incompatibility was found; apply the unified assessed versions directly.
- Central Package Management is not enabled; update versions directly in each project file.
- Microsoft.AspNetCore.Authentication.JwtBearer: 10.0.15.
- Microsoft.AspNetCore.Mvc.Testing: 10.0.15.
- Microsoft.Data.SqlClient: 7.1.2.
- Microsoft.EntityFrameworkCore.Design: 10.0.15.
- Microsoft.EntityFrameworkCore.InMemory: 10.0.15.
- Microsoft.EntityFrameworkCore.SqlServer: 10.0.15.
- Microsoft.EntityFrameworkCore.Tools: 11.0.0.
- Microsoft.NET.Test.Sdk: 18.12.0.
- Moq: 4.21.0.
- Swashbuckle.AspNetCore.Swagger, Swashbuckle.AspNetCore.SwaggerGen, and Swashbuckle.AspNetCore.SwaggerUI: 11.0.1.
- coverlet.collector: 10.1.1.
- xunit: retain 2.9.3.
- xunit.runner.visualstudio: 4.0.1.
