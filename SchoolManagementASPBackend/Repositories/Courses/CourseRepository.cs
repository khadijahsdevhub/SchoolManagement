using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.Curricula;

namespace SchoolManagementASPBackend.Repositories.Courses
{
    public class CourseRepository : ICourseRepository
    {
        private readonly SchoolDbContext _context;

        public CourseRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<Course> CreateAsync(Course course)
        {
            await _context.Courses.AddAsync(course);
            await _context.SaveChangesAsync();

            return await _context.Courses
                .Include(c => c.Department)
                .FirstAsync(c => c.Id == course.Id);
        }


        private static readonly PageSorting<Course> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["name"] = x => x.Name,
                ["code"] = x => x.Code,
                ["creditUnits"] = x => x.CreditUnits,
                ["departmentId"] = x => x.DepartmentId,
                ["departmentName"] = x => x.Department.Name,
            },
            x => x.Id);

        public async Task<(List<Course> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int? departmentId = null)
        {
            IQueryable<Course> query = _context.Courses
                .Include(c => c.Department);
            if (departmentId.HasValue)
                query = query.Where(course => course.DepartmentId == departmentId.Value);
            return await Sorting.ReadAsync(
                query, pageQuery, "name", cancellationToken);
        }

        public async Task<Course?> GetByIdAsync(int id)
        {
            return await _context.Courses
                .Include(c => c.Department)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Course?> GetByCodeAsync(string code)
        {
            return await _context.Courses
                .FirstOrDefaultAsync(c => c.Code == code);
        }

        public Task<Course> UpdateAsync(Course course) =>
            CurriculumWriteLock.ExecuteAsync(_context, async () =>
        {
            if (await _context.CurriculumCourses.AnyAsync(placement =>
                    placement.CourseId == course.Id && placement.Curriculum.Programme.DepartmentId != course.DepartmentId))
                throw new ResourceHasActiveRecords("Moving this course would invalidate its curriculum placements.");

            await _context.SaveChangesAsync();

            return course;
        });

        public Task<bool> DeleteAsync(Course course) =>
            CurriculumWriteLock.ExecuteAsync(_context, async () =>
        {
            if (await _context.CurriculumCourses.AnyAsync(placement => placement.CourseId == course.Id))
                throw new ResourceHasActiveRecords("Remove this course's curriculum placements before deleting it.");

            _context.Courses.Remove(course);

            return await _context.SaveChangesAsync() > 0;
        });

        public async Task<bool> DepartmentExistsAsync(int departmentId)
        {
            return await _context.Departments
                .AnyAsync(d => d.Id == departmentId);
        }

        public async Task<bool> HasCourseOfferingsAsync(int courseId)
        {
            return await _context.CourseOfferings
                .AnyAsync(co => co.CourseId == courseId);
        }
    }
}
