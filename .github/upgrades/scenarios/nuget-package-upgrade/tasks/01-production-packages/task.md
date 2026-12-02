# 01-production-packages: Upgrade production package references

Update the package references in `SchoolManagementASPBackend/SchoolManagementASPBackend.csproj` to the assessed stable versions: ASP.NET Core packages to 10.0.15, `Microsoft.Data.SqlClient` to 7.1.2, EF Core Design/SqlServer to 10.0.15, EF Core Tools to 11.0.0, and Swashbuckle packages to 11.0.1. Review the corresponding API-diff artifacts; the quick assessment found no breaking changes, so migrate only issues surfaced by restore/build.

## Research Findings

- **Project affected**: `SchoolManagementASPBackend/SchoolManagementASPBackend.csproj`, an SDK-style `net10.0` ASP.NET Core project.
- **Package management**: Central Package Management is not enabled. All versions are defined directly on `PackageReference` items in the project file.
- **Current to assessed versions**:
  - `Microsoft.AspNetCore.Authentication.JwtBearer`: 10.0.12 -> 10.0.15
  - `Microsoft.AspNetCore.Mvc.Testing`: 10.0.11 -> 10.0.15
  - `Microsoft.Data.SqlClient`: 7.0.2 -> 7.1.2
  - `Microsoft.EntityFrameworkCore.Design`: 10.0.11 -> 10.0.15
  - `Microsoft.EntityFrameworkCore.SqlServer`: 10.0.11 -> 10.0.15
  - `Microsoft.EntityFrameworkCore.Tools`: 10.0.11 -> 11.0.0
  - `Swashbuckle.AspNetCore.Swagger`, `SwaggerGen`, `SwaggerUI`: 10.2.3 -> 11.0.1
- **Assessment**: All versions are unified and compatible with the solution; quick API diffs reported no breaking changes and no heuristic API usage findings.
- **Validation**: Use `dotnet build` with restore for this SDK-style, modern .NET project; run the solution build before task completion because the test project consumes this project.

**Done when**: All production package references match the assessed versions, restore/build succeeds without errors or warnings, and no package API compatibility issue remains.
