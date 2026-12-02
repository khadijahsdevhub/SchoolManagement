# NuGet package upgrade assessment

_Mode: **quick assessment** — package API diffs only; no per-project source scan was run._

## Recommended versions

- **coverlet.collector**: **10.1.1** (unified across 1 project(s)).
- **Microsoft.AspNetCore.Authentication.JwtBearer**: **10.0.15** (unified across 1 project(s)).
- **Microsoft.AspNetCore.Mvc.Testing**: **10.0.15** (unified across 2 project(s)).
- **Microsoft.Data.SqlClient**: **7.1.2** (unified across 1 project(s)).
- **Microsoft.EntityFrameworkCore.Design**: **10.0.15** (unified across 1 project(s)).
- **Microsoft.EntityFrameworkCore.InMemory**: **10.0.15** (unified across 1 project(s)).
- **Microsoft.EntityFrameworkCore.SqlServer**: **10.0.15** (unified across 1 project(s)).
- **Microsoft.EntityFrameworkCore.Tools**: **11.0.0** (unified across 1 project(s)).
- **Microsoft.NET.Test.Sdk**: **18.12.0** (unified across 1 project(s)).
- **Moq**: **4.21.0** (unified across 1 project(s)).
- **Swashbuckle.AspNetCore.Swagger**: **11.0.1** (unified across 1 project(s)).
- **Swashbuckle.AspNetCore.SwaggerGen**: **11.0.1** (unified across 1 project(s)).
- **Swashbuckle.AspNetCore.SwaggerUI**: **11.0.1** (unified across 1 project(s)).
- **xunit**: **2.9.3** (unified across 1 project(s)).
- **xunit.runner.visualstudio**: **4.0.1** (unified across 1 project(s)).

## Public API changes

> **Types moved (namespace changed) are not removals.** A moved type keeps its name and members;
> the fix is a `using`-directive change, not a rewrite. Do not treat a moved type as deleted.

- **Microsoft.AspNetCore.Authentication.JwtBearer**: no source-breaking public API changes detected — see [`apidiff/Microsoft.AspNetCore.Authentication.JwtBearer.apidiff.md`](apidiff/Microsoft.AspNetCore.Authentication.JwtBearer.apidiff.md).
- **Microsoft.AspNetCore.Mvc.Testing**: no source-breaking public API changes detected — see [`apidiff/Microsoft.AspNetCore.Mvc.Testing.apidiff.md`](apidiff/Microsoft.AspNetCore.Mvc.Testing.apidiff.md).
- **Microsoft.Data.SqlClient**: no source-breaking public API changes detected — see [`apidiff/Microsoft.Data.SqlClient.apidiff.md`](apidiff/Microsoft.Data.SqlClient.apidiff.md).
- **Microsoft.EntityFrameworkCore.Design**: no source-breaking public API changes detected — see [`apidiff/Microsoft.EntityFrameworkCore.Design.apidiff.md`](apidiff/Microsoft.EntityFrameworkCore.Design.apidiff.md).
- **Microsoft.EntityFrameworkCore.SqlServer**: no source-breaking public API changes detected — see [`apidiff/Microsoft.EntityFrameworkCore.SqlServer.apidiff.md`](apidiff/Microsoft.EntityFrameworkCore.SqlServer.apidiff.md).
- **Microsoft.EntityFrameworkCore.Tools**: no source-breaking public API changes detected — see [`apidiff/Microsoft.EntityFrameworkCore.Tools.apidiff.md`](apidiff/Microsoft.EntityFrameworkCore.Tools.apidiff.md).
- **Swashbuckle.AspNetCore.Swagger**: no source-breaking public API changes detected — see [`apidiff/Swashbuckle.AspNetCore.Swagger.apidiff.md`](apidiff/Swashbuckle.AspNetCore.Swagger.apidiff.md).
- **Swashbuckle.AspNetCore.SwaggerGen**: no source-breaking public API changes detected — see [`apidiff/Swashbuckle.AspNetCore.SwaggerGen.apidiff.md`](apidiff/Swashbuckle.AspNetCore.SwaggerGen.apidiff.md).
- **Swashbuckle.AspNetCore.SwaggerUI**: no source-breaking public API changes detected — see [`apidiff/Swashbuckle.AspNetCore.SwaggerUI.apidiff.md`](apidiff/Swashbuckle.AspNetCore.SwaggerUI.apidiff.md).
- **coverlet.collector**: no source-breaking public API changes detected — see [`apidiff/coverlet.collector.apidiff.md`](apidiff/coverlet.collector.apidiff.md).
- **Microsoft.EntityFrameworkCore.InMemory**: no source-breaking public API changes detected — see [`apidiff/Microsoft.EntityFrameworkCore.InMemory.apidiff.md`](apidiff/Microsoft.EntityFrameworkCore.InMemory.apidiff.md).
- **Microsoft.NET.Test.Sdk**: no source-breaking public API changes detected — see [`apidiff/Microsoft.NET.Test.Sdk.apidiff.md`](apidiff/Microsoft.NET.Test.Sdk.apidiff.md).
- **Moq**: no source-breaking public API changes detected — see [`apidiff/Moq.apidiff.md`](apidiff/Moq.apidiff.md).
- **xunit.runner.visualstudio**: no source-breaking public API changes detected — see [`apidiff/xunit.runner.visualstudio.apidiff.md`](apidiff/xunit.runner.visualstudio.apidiff.md).

## Breaking-change findings

- Version divergence findings (Pkg.0003): 0
- Requested-version-unsupported findings (Pkg.0002): 0

- Quick mode does not scan source, so there are no per-line `PkgApi` usage findings. Review the
  per-package API diffs above and rely on build errors during execution to pinpoint affected code.
- A full code scan can locate the exact source location of every breaking-change usage across the repo.
  It is opt-in and slower — re-run the assessment with `fullScan=true` only if the user requests it.

## Next steps

1. Proceed to planning to triage the API changes above and plan the code fixes (if any).

