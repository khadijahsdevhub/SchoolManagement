using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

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

        public async Task<List<Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken)
        {
            return await WithDetails()
                .AsNoTracking()
                .Where(e => e.StudentId == studentId)
                .OrderByDescending(e => e.EnrollmentDate)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<Enrollment>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await WithDetails()
                .AsNoTracking()
                .OrderByDescending(e => e.EnrollmentDate)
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
