using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Results
{
    public class ResultRepository : IResultRepository
    {
        private readonly SchoolDbContext _context;

        public ResultRepository(SchoolDbContext context)
        {
            _context = context;
        }

        private IQueryable<Result> ResultsWithDetails()
        {
            return _context.Results
                .Include(r => r.Enrollment)
                    .ThenInclude(e => e.Student)
                .Include(r => r.Enrollment)
                    .ThenInclude(e => e.CourseOffering)
                        .ThenInclude(co => co.Course)
                .Include(r => r.Enrollment)
                    .ThenInclude(e => e.CourseOffering)
                        .ThenInclude(co => co.Semester);
        }

        public Task<Enrollment?> GetEnrollmentAsync(
            int enrollmentId, CancellationToken ct)
        {
            return _context.Enrollments
                .Include(e => e.CourseOffering)
                .FirstOrDefaultAsync(
                    e => e.Id == enrollmentId, ct);
        }

        public Task<Result?> GetByIdAsync(
            int resultId, CancellationToken ct)
        {
            return ResultsWithDetails()
                .FirstOrDefaultAsync(r => r.Id == resultId, ct);
        }

        public Task<Result?> GetByEnrollmentIdAsync(
            int enrollmentId, CancellationToken ct)
        {
            return ResultsWithDetails()
                .FirstOrDefaultAsync(
                    r => r.EnrollmentId == enrollmentId, ct);
        }

        public Task<List<Result>> GetTeacherResultsAsync(
            int userId, CancellationToken ct)
        {
            return ResultsWithDetails()
                .AsNoTracking()
                .Where(r =>
                    r.Enrollment.CourseOffering.Teacher.UserId
                        == userId)
                .OrderBy(r => r.Enrollment.CourseOffering.SemesterId)
                .ThenBy(r => r.Enrollment.Student.MatricNumber)
                .ToListAsync(ct);
        }

        public Task<List<Result>> GetSubmittedResultsAsync(
            CancellationToken ct)
        {
            return ResultsWithDetails()
                .AsNoTracking()
                .Where(r => r.Status == "Submitted")
                .OrderBy(r => r.SubmittedAtUtc)
                .ToListAsync(ct);
        }

        public Task<List<Result>> GetStudentPublishedResultsAsync(
            int studentId, CancellationToken ct)
        {
            return ResultsWithDetails()
                .AsNoTracking()
                .Where(r =>
                    r.Enrollment.StudentId == studentId &&
                    r.Status == "Published")
                .OrderBy(r => r.Enrollment.CourseOffering.SemesterId)
                .ThenBy(r => r.Enrollment.CourseOffering.Course.Code)
                .ToListAsync(ct);
        }

        public Task<List<Enrollment>> GetStudentEnrollmentsAsync(
            int studentId, CancellationToken ct)
        {
            return _context.Enrollments
                .AsNoTracking()
                .Include(e => e.CourseOffering)
                    .ThenInclude(co => co.Course)
                .Include(e => e.CourseOffering)
                    .ThenInclude(co => co.Semester)
                .Where(e => e.StudentId == studentId)
                .ToListAsync(ct);
        }

        public Task<int?> GetStudentIdByUserIdAsync(
            int userId, CancellationToken ct)
        {
            return _context.Students
                .Where(s => s.UserId == userId)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync(ct);
        }

        public Task<bool> IsAssignedTeacherAsync(
            int courseOfferingId,
            int userId,
            CancellationToken ct)
        {
            return _context.CourseOfferings.AnyAsync(
                co => co.Id == courseOfferingId &&
                      co.Teacher.UserId == userId,
                ct);
        }

        public async Task AddAsync(
            Result result, CancellationToken ct)
        {
            await _context.Results.AddAsync(result, ct);
        }

        public async Task AddAuditAsync(
            ResultAudit audit, CancellationToken ct)
        {
            await _context.ResultAudits.AddAsync(audit, ct);
        }

        public async Task SaveChangesAsync(CancellationToken ct)
        {
            await _context.SaveChangesAsync(ct);
        }
    }
}
