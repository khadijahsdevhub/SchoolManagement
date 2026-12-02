using Microsoft.EntityFrameworkCore;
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

        public async Task<(List<Enrollment> Items, int TotalCount)> GetByStudentIdAsync(PageQuery pageQuery, int studentId, CancellationToken cancellationToken)
        {
            var query = WithDetails()
                .AsNoTracking()
                .Where(e => e.StudentId == studentId);
            return await Sorting.ReadAsync(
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
            PageQuery pageQuery, CancellationToken cancellationToken, int? courseOfferingId = null)
        {
            var query = WithDetails().AsNoTracking();
            if (courseOfferingId.HasValue)
                query = query.Where(enrollment => enrollment.CourseOfferingId == courseOfferingId.Value);
            return await Sorting.ReadAsync(
                query, pageQuery, "enrollmentDate", cancellationToken, defaultDescending: true);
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
