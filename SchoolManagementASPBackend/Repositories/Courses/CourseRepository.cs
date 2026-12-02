using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.Curricula;
using SchoolManagementASPBackend.DTOs.Courses;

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
            await SaveCourseAsync(course.Code);

            return await CourseDetails().FirstAsync(c => c.Id == course.Id);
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

        private IQueryable<Course> CourseDetails() =>
            _context.Courses.AsNoTracking().Include(course => course.Department).ThenInclude(department => department.Faculty);

        private static IQueryable<Course> InScope(IQueryable<Course> query, int? departmentId, int? facultyId)
        {
            if (departmentId.HasValue)
                query = query.Where(course => course.DepartmentId == departmentId.Value);
            if (facultyId.HasValue)
                query = query.Where(course => course.Department.FacultyId == facultyId.Value);
            return query;
        }

        public Task<(List<Course> Items, int TotalCount)> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken,
            int[]? departmentIds = null, int? facultyId = null, string? searchTerm = null)
        {
            var query = InScope(CourseDetails(), null, facultyId);
            if (departmentIds is { Length: > 0 })
                query = query.Where(course => departmentIds.Contains(course.DepartmentId));
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLowerInvariant();
                query = query.Where(course => course.Name.ToLower().Contains(term) ||
                    course.Code.ToLower().Contains(term) || course.Department.Name.ToLower().Contains(term));
            }
            return Sorting.ReadAsync(query, pageQuery, "name", cancellationToken);
        }

        public async Task<CourseOverviewResponse> GetOverviewAsync(CourseOverviewScope scope, CancellationToken cancellationToken)
        {
            if (scope.SemesterId is int semesterId &&
                !await _context.Semesters.AnyAsync(semester => semester.Id == semesterId, cancellationToken))
                throw new ResourceNotFoundException($"Semester with ID {semesterId} was not found.");

            var courses = InScope(_context.Courses.AsNoTracking(), scope.DepartmentId, scope.FacultyId);
            var buckets = await courses.GroupBy(course => new { course.DepartmentId, DepartmentName = course.Department.Name, course.CreditUnits })
                .Select(group => new { group.Key.DepartmentId, group.Key.DepartmentName, group.Key.CreditUnits, CourseCount = group.Count() })
                .ToListAsync(cancellationToken);
            var byDepartment = buckets.GroupBy(row => (row.DepartmentId, row.DepartmentName))
                .OrderBy(group => group.Key.DepartmentName).ThenBy(group => group.Key.DepartmentId)
                .Select(group => new CourseDepartmentBreakdown(group.Key.DepartmentId, group.Key.DepartmentName,
                    group.Sum(row => row.CourseCount))).ToArray();
            var byCreditUnits = buckets.GroupBy(row => row.CreditUnits).OrderBy(group => group.Key)
                .Select(group => new CourseCreditUnitBreakdown(group.Key, group.Sum(row => row.CourseCount))).ToArray();
            int? offered = scope.SemesterId.HasValue
                ? await courses.CountAsync(course => course.CourseOfferings.Any(offering =>
                    offering.SemesterId == scope.SemesterId.Value), cancellationToken)
                : null;

            return new CourseOverviewResponse(scope,
                new CourseOverviewTotals(buckets.Sum(row => row.CourseCount), byDepartment.Length,
                    buckets.Sum(row => (long)row.CreditUnits * row.CourseCount), offered), byDepartment, byCreditUnits);
        }

        public async Task<Course?> GetByIdAsync(int id)
        {
            return await _context.Courses
                .Include(c => c.Department).ThenInclude(d => d.Faculty)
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
            if (_context.Entry(course).Property(item => item.DepartmentId).OriginalValue != course.DepartmentId &&
                await _context.CurriculumCourses.AnyAsync(placement =>
                    placement.CourseId == course.Id && placement.Curriculum.Programme.DepartmentId != course.DepartmentId))
                throw new ResourceHasActiveRecords("Moving this course would invalidate its curriculum placements.");

            await SaveCourseAsync(course.Code);

            return await CourseDetails().FirstAsync(item => item.Id == course.Id);
        });

        private async Task SaveCourseAsync(string code)
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (SqlServerConstraint.IsDuplicate(exception, "IX_Courses_Code"))
            {
                throw new DuplicateResourceException($"A course with code '{code}' already exists.");
            }
        }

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
