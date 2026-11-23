using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;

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

        private static readonly PageSorting<Result> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["enrollmentId"] = x => x.EnrollmentId,
                ["studentId"] = x => x.Enrollment.StudentId,
                ["matricNumber"] = x => x.Enrollment.Student.MatricNumber,
                ["courseOfferingId"] = x => x.Enrollment.CourseOfferingId,
                ["courseCode"] = x => x.Enrollment.CourseOffering.Course.Code,
                ["courseName"] = x => x.Enrollment.CourseOffering.Course.Name,
                ["creditUnits"] = x => x.Enrollment.CourseOffering.Course.CreditUnits,
                ["semesterId"] = x => x.Enrollment.CourseOffering.SemesterId,
                ["semesterName"] = x => x.Enrollment.CourseOffering.Semester.Name,
                ["score"] = x => x.Score,
                ["grade"] = x => x.Grade,
                ["gradePoint"] = x => x.GradePoint,
                ["status"] = x => x.Status,
                ["submittedAtUtc"] = x => x.SubmittedAtUtc,
                ["reviewedAtUtc"] = x => x.ReviewedAtUtc,
                ["publishedAtUtc"] = x => x.PublishedAtUtc,
            },
            x => x.Id);

        public Task<(List<Result> Items, int TotalCount)> GetTeacherResultsAsync(
            PageQuery pageQuery,
            int userId, CancellationToken ct)
        {
            var query = ResultsWithDetails()
                .AsNoTracking()
                .Where(r =>
                    r.Enrollment.CourseOffering.Teacher.UserId
                        == userId);
            return Sorting.ReadAsync(
                query, pageQuery, "semesterId", ct,
                defaultSecondary: x => x.Enrollment.Student.MatricNumber);
        }

        public Task<(List<Result> Items, int TotalCount)> GetSubmittedResultsAsync(
            PageQuery pageQuery,
            CancellationToken ct)
        {
            var query = ResultsWithDetails()
                .AsNoTracking()
                .Where(r => r.Status == "Submitted");
            return Sorting.ReadAsync(
                query, pageQuery, "submittedAtUtc", ct);
        }

        private IQueryable<Result> StudentPublishedResults(int studentId, int? semesterId)
        {
            var query = ResultsWithDetails()
                .AsNoTracking()
                .Where(r => r.Enrollment.StudentId == studentId && r.Status == "Published");

            return semesterId is int id
                ? query.Where(r => r.Enrollment.CourseOffering.SemesterId == id)
                : query;
        }

        public async Task<(int Count, int CreditUnits, int WeightedPoints)> GetPublishedSemesterTotalsAsync(
            int studentId, int semesterId, CancellationToken ct)
        {
            var totals = await StudentPublishedResults(studentId, semesterId)
                .GroupBy(r => r.Enrollment.CourseOffering.SemesterId)
                .Select(g => new
                {
                    Count = g.Count(),
                    CreditUnits = g.Sum(r => r.Enrollment.CourseOffering.Course.CreditUnits),
                    WeightedPoints = g.Sum(r => r.GradePoint * r.Enrollment.CourseOffering.Course.CreditUnits)
                })
                .SingleOrDefaultAsync(ct);

            return totals is null ? (0, 0, 0) : (totals.Count, totals.CreditUnits, totals.WeightedPoints);
        }

        public Task<List<Result>> GetStudentPublishedResultsAsync(
            int studentId, CancellationToken ct)
        {
            return StudentPublishedResults(studentId, null)
                .OrderBy(r => r.Enrollment.CourseOffering.SemesterId)
                .ThenBy(r => r.Enrollment.CourseOffering.Course.Code)
                .ToListAsync(ct);
        }

        public Task<(List<Result> Items, int TotalCount)> GetStudentPublishedResultsPageAsync(
            PageQuery pageQuery,
            int studentId, CancellationToken ct, int? semesterId = null)
        {
            var query = StudentPublishedResults(studentId, semesterId);
            return Sorting.ReadAsync(
                query, pageQuery, "semesterId", ct,
                defaultSecondary: x => x.Enrollment.CourseOffering.Course.Code);
        }

        public Task<List<Enrollment>> GetStudentEnrollmentsAsync(
            int studentId, CancellationToken ct, int? semesterId = null)
        {
            return _context.Enrollments
                .AsNoTracking()
                .Include(e => e.CourseOffering)
                    .ThenInclude(co => co.Course)
                .Include(e => e.CourseOffering)
                    .ThenInclude(co => co.Semester)
                .Where(e => e.StudentId == studentId &&
                    (!semesterId.HasValue || e.CourseOffering.SemesterId == semesterId.Value))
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
