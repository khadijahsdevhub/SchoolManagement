using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.Enrollments
{
    public class EnrollmentRepository: IEnrollmentRepository
    {
        private readonly SchoolDbContext _context;

        public EnrollmentRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<Student?> GetStudentByUserIdAsync(int userId, CancellationToken cancellationToken)
        {
            return await _context.Students
                .AsNoTracking()
                .Include(s => s.User)
                .Include(s => s.Programme)
                .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        }

        public async Task<CourseOffering?> GetCourseOfferingByIdAsync(int courseOfferingId, CancellationToken cancellationToken)
        {
            return await _context.CourseOfferings
                .AsNoTracking()
                .Include(co => co.Course)
                .Include(co => co.Semester)
                .ThenInclude(co => co.AcademicSession)
                .FirstOrDefaultAsync(co => co.Id == courseOfferingId, cancellationToken);
        }

        public async Task<Enrollment?> GetByStudentAndOfferingAsync(int studentId, int courseOfferingId, CancellationToken cancellationToken)
        {
            return await WithDetails()
                .FirstOrDefaultAsync(e => e.StudentId == studentId && e.CourseOfferingId == courseOfferingId, cancellationToken);
        }

        public async Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await WithDetails()
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        }

        public Task<bool> StudentExistsAsync(int studentId, CancellationToken cancellationToken) =>
            _context.Students.AnyAsync(student => student.Id == studentId, cancellationToken);

        public Task<(List<Enrollment> Items, int TotalCount)> GetByStudentIdAsync(
            PageQuery pageQuery, int studentId, CancellationToken cancellationToken) =>
            GetStudentEnrollmentsAsync(studentId, pageQuery, null, null, cancellationToken);

        public Task<(List<Enrollment> Items, int TotalCount)> GetStudentEnrollmentsAsync(
            int studentId, PageQuery pageQuery, int? academicSessionId, int? semesterId,
            CancellationToken cancellationToken)
        {
            var query = WithDetails()
                .AsNoTracking()
                .Where(e => e.StudentId == studentId);
            if (academicSessionId.HasValue)
                query = query.Where(e => e.CourseOffering.Semester.AcademicSessionId == academicSessionId.Value);
            if (semesterId.HasValue)
                query = query.Where(e => e.CourseOffering.SemesterId == semesterId.Value);
            return Sorting.ReadAsync(
                query, pageQuery, "enrollmentDate", cancellationToken, defaultDescending: true);
        }

        private static readonly PageSorting<Enrollment> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["studentId"] = x => x.StudentId,
                ["matricNumber"] = x => x.Student.MatricNumber,
                ["courseOfferingId"] = x => x.CourseOfferingId,
                ["courseCode"] = x => x.CourseOffering.Course.Code,
                ["courseName"] = x => x.CourseOffering.Course.Name,
                ["semesterId"] = x => x.CourseOffering.SemesterId,
                ["semesterName"] = x => x.CourseOffering.Semester.Name,
                ["academicSessionName"] = x => x.CourseOffering.Semester.AcademicSession.Name,
                ["enrollmentDate"] = x => x.EnrollmentDate,
                ["status"] = x => x.Status,
            },
            x => x.Id);

        public async Task<(List<Enrollment> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery, CancellationToken cancellationToken, int? courseOfferingId = null, int? semesterId = null,
            string? status = null, string? searchTerm = null)
        {
            var query = WithDetails().AsNoTracking();
            if (courseOfferingId.HasValue)
                query = query.Where(enrollment => enrollment.CourseOfferingId == courseOfferingId.Value);
            if (semesterId.HasValue)
                query = query.Where(enrollment => enrollment.CourseOffering.SemesterId == semesterId.Value);
            if (status is not null)
            {
                var statusKey = status.ToUpperInvariant();
                query = query.Where(enrollment => enrollment.Status.ToUpper() == statusKey);
            }
            if (!string.IsNullOrEmpty(searchTerm))
            {
                var term = searchTerm.ToUpperInvariant();
                var fullNameTerm = Regex.Replace(term, @"\s+", " ");
                query = query.Where(enrollment =>
                    enrollment.Student.User.FirstName.ToUpper().Contains(term) ||
                    enrollment.Student.User.LastName.ToUpper().Contains(term) ||
                    (enrollment.Student.User.FirstName + " " + enrollment.Student.User.LastName)
                        .ToUpper().Contains(fullNameTerm) ||
                    enrollment.Student.MatricNumber.ToUpper().Contains(term));
            }
            return await Sorting.ReadAsync(
                query, pageQuery, "enrollmentDate", cancellationToken, defaultDescending: true);
        }

        public async Task<IReadOnlyList<EnrollmentOfferingBreakdown>?> GetSemesterBreakdownAsync(
            int semesterId, CancellationToken cancellationToken)
        {
            if (!await _context.Semesters.AnyAsync(semester => semester.Id == semesterId, cancellationToken))
                return null;

            return await _context.CourseOfferings.AsNoTracking()
                .Where(offering => offering.SemesterId == semesterId)
                .OrderBy(offering => offering.Course.Code)
                .ThenBy(offering => offering.Id)
                .SelectEnrollmentCounts()
                .ToListAsync(cancellationToken);
        }

        public async Task<Enrollment> CreateAsync(Enrollment enrollment, CancellationToken cancellationToken)
        {
            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync(cancellationToken);
            return await WithDetails()
                .AsNoTracking()
                .FirstAsync(e => e.Id == enrollment.Id, cancellationToken);
        }

        public async Task<Enrollment> UpdateAsync(
           Enrollment enrollment,
           CancellationToken cancellationToken)
        {
            await _context.SaveChangesAsync(cancellationToken);

            return await WithDetails()
                .AsNoTracking()
                .FirstAsync(
                    e => e.Id == enrollment.Id,
                    cancellationToken);
        }

        private IQueryable<Enrollment> WithDetails()
        {
            return _context.Enrollments
                .Include(e => e.Student)
                .ThenInclude(s => s.User)
                .Include(e => e.CourseOffering)
                .ThenInclude(co => co.Course)
                .Include(e => e.CourseOffering)
                .ThenInclude(co => co.Semester)
                .ThenInclude(s => s.AcademicSession)
                .Include(e => e.Result);
        }
    }
}
