using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Repositories.CourseOfferings
{
    public class CourseOfferingRepository : ICourseOfferingRepository
    {
        private readonly SchoolDbContext _context;
        public CourseOfferingRepository(SchoolDbContext context)
        {
            _context = context;
        }
        private static readonly PageSorting<CourseOffering> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["courseId"] = x => x.CourseId,
                ["courseName"] = x => x.Course.Name,
                ["teacherId"] = x => x.TeacherId,
                ["teacherName"] = x => x.Teacher.User.FirstName + " " + x.Teacher.User.LastName,
                ["semesterId"] = x => x.SemesterId,
                ["semesterName"] = x => x.Semester.Name,
            },
            x => x.Id);

        public async Task<(List<CourseOffering> Items, int TotalCount)> GetAllCourseOfferingsAsync(PageQuery pageQuery, CancellationToken cancellationToken)
        {
            var query = _context.CourseOfferings
                .AsNoTracking()
                .Include(co => co.Course)
                .Include(co => co.Teacher)
                .ThenInclude(t => t.User)
                .Include(co => co.Semester);
            return await Sorting.ReadAsync(
                query, pageQuery, "courseName", cancellationToken);
        }

        public async Task<CourseOffering?> GetCourseOfferingByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _context.CourseOfferings
                .AsNoTracking()
                .Include(co => co.Course)
                .Include(co => co.Teacher)
                .ThenInclude(t => t.User)
                .Include(co => co.Semester)
                .FirstOrDefaultAsync(co => co.Id == id, cancellationToken);
           
        }

        public async Task<CourseOffering> CreateCourseOfferingAsync(CourseOffering courseOffering, CancellationToken cancellationToken)
        {
           
            _context.CourseOfferings.Add(courseOffering);
            await _context.SaveChangesAsync(cancellationToken);

            return await _context.CourseOfferings
                .AsNoTracking()
                .Include(co => co.Course)
                .Include(co => co.Teacher)
                .ThenInclude(t => t.User)
                .Include(co => co.Semester)
                .FirstAsync(co => co.Id == courseOffering.Id, cancellationToken);
        }

        public async Task UpdateCourseOfferingAsync(int id, CourseOffering courseOffering, CancellationToken cancellationToken)
        {

            var existing = await _context.CourseOfferings
                .FirstOrDefaultAsync(co => co.Id == id, cancellationToken);
            if (existing == null)
            {
                throw new ResourceNotFoundException("Course offering not found");
            }
            existing.CourseId = courseOffering.CourseId;
            existing.TeacherId = courseOffering.TeacherId;
            existing.SemesterId = courseOffering.SemesterId;
       

            await _context.SaveChangesAsync(cancellationToken);
        
        }

        public async Task DeleteCourseOfferingAsync(int id, CancellationToken cancellationToken)
        {
            var existing = await _context.CourseOfferings
                .FirstOrDefaultAsync(co => co.Id == id, cancellationToken);
            if (existing == null)
            {
                throw new ResourceNotFoundException("Course offering not found");
            }
            _context.CourseOfferings.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> ExistsForCourseAndSemesterAsync(int courseId, int semesterId, int? excludeId, CancellationToken cancellationToken)
        {
            return await _context.CourseOfferings
                .AnyAsync(co =>
                    co.CourseId == courseId &&
                    co.SemesterId == semesterId &&
                    (!excludeId.HasValue || co.Id != excludeId.Value),
                    cancellationToken);
        }

      
        
    }

  
}
