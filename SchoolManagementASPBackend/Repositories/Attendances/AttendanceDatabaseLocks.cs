using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Attendances;

internal static class AttendanceDatabaseLocks
{
    public static async Task<IDbContextTransaction?> BeginSessionAsync(
        SchoolDbContext context, int sessionId, CancellationToken ct)
    {
        if (!context.Database.IsSqlServer())
            return null;

        var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var resource = $"SchoolMS:Attendance:Session:{sessionId}";
            await context.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction', @LockTimeout = 10000;
                IF @result < 0 THROW 51000, 'Could not acquire attendance session lock.', 1;
                """, ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public static Task LockEligibilityHistoryAsync(SchoolDbContext context, CancellationToken ct) =>
        context.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'SchoolMS:Attendance:Eligibility', @LockMode = 'Shared',
                @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 51000, 'Could not acquire attendance eligibility lock.', 1;
            """, ct);
}
