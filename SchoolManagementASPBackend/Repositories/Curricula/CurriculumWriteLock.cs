using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Curricula;

internal static class CurriculumWriteLock
{
    internal static async Task<T> ExecuteAsync<T>(
        SchoolDbContext context, Func<Task<T>> write, CancellationToken cancellationToken = default)
    {
        if (!context.Database.IsSqlServer())
            return await write();

        // Placement writes and catalogue ownership changes must observe each other's committed state.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = new Microsoft.Data.SqlClient.SqlParameter("@result", System.Data.SqlDbType.Int)
        {
            Direction = System.Data.ParameterDirection.Output
        };
        await context.Database.ExecuteSqlRawAsync(
            "EXEC @result = sys.sp_getapplock @Resource = N'SchoolMS.CurriculumWrites', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000",
            [result], cancellationToken);
        if ((int)result.Value < 0)
            throw new ResourceHasActiveRecords("Another curriculum change is in progress. Retry the request.");

        var value = await write();
        await transaction.CommitAsync(cancellationToken);
        return value;
    }
}
