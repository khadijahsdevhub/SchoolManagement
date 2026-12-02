using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SchoolManagementASPBackend.Repositories;

internal static class SqlServerConstraint
{
    public static bool IsDuplicate(DbUpdateException exception, string indexName) =>
        exception.InnerException is SqlException sql && sql.Errors.Cast<SqlError>().Any(error =>
            error.Number is 2601 or 2627 && References(error, indexName));

    public static bool IsForeignKeyViolation(DbUpdateException exception, string constraintName) =>
        exception.InnerException is SqlException sql && sql.Errors.Cast<SqlError>().Any(error =>
            error.Number == 547 && References(error, constraintName));

    private static bool References(SqlError error, string name) =>
        error.Message.Contains($"'{name}'", StringComparison.OrdinalIgnoreCase) ||
        error.Message.Contains($"\"{name}\"", StringComparison.OrdinalIgnoreCase);
}
