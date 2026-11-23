
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.AcademicRecords;

public class AcademicRecordRepository : IAcademicRecordRepository
{
    private readonly SchoolDbContext _context;

    public AcademicRecordRepository(SchoolDbContext context)
    {
        _context = context;
    }

    public async Task<Student?> GetStudentWithAcademicRecordsAsync(
        int studentId,
        CancellationToken cancellationToken)
    {
        return await _context.Students
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.User)
            .Include(s => s.Programme)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Result)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.CourseOffering)
                    .ThenInclude(co => co.Course)
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.CourseOffering)
                    .ThenInclude(co => co.Semester)
                        .ThenInclude(se => se.AcademicSession)
            .FirstOrDefaultAsync(
                s => s.Id == studentId,
                cancellationToken);
    }

    public async Task<int?> GetStudentIdByUserIdAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        return await _context.Students
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
