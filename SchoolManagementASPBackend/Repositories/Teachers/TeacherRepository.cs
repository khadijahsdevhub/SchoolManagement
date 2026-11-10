using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

namespace SchoolManagementASPBackend.Repositories.Teachers
{
    public class TeacherRepository : ITeacherRepository
    {
        private readonly SchoolDbContext _context;

        public TeacherRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<Teacher?> GetByIdAsync(int id)
        {
            return await _context.Teachers
                .AsNoTracking()
                .Include(t => t.User)
                .Include(t => t.Department)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<Teacher?> GetByUserIdAsync(int userId)
        {
            return await _context.Teachers
                .AsNoTracking()
                .Include(t => t.User)
                .Include(t => t.Department)
                .FirstOrDefaultAsync(t => t.UserId == userId);
        }

        public async Task<List<Teacher>> GetAllAsync()
        {
            return await _context.Teachers
                .AsNoTracking()
                .Include(t => t.User)
                .Include(t => t.Department)
                .OrderBy(t => t.User.FirstName)
                .ThenBy(t => t.User.LastName)
                .ToListAsync();
        }

        public async Task<List<Teacher>> GetByDepartmentIdAsync(int departmentId)
        {
            return await _context.Teachers
                .AsNoTracking()
                .Include(t => t.User)
                .Include(t => t.Department)
                .Where(t => t.DepartmentId == departmentId)
                .OrderBy(t => t.User.FirstName)
                .ThenBy(t => t.User.LastName)
                .ToListAsync();
        }


        public async Task<Teacher> UpdateAsync(Teacher teacher)
        {
            var existingTeacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.Id == teacher.Id);

            if (existingTeacher == null)
            {
                throw new ResourceNotFoundException(
                    "The teacher could not be found.");
            }

            existingTeacher.DepartmentId = teacher.DepartmentId;

            await _context.SaveChangesAsync();

            return await GetByIdAsync(existingTeacher.Id)
                ?? throw new ResourceNotFoundException(
                    "The teacher could not be retrieved after updating.");
        }

        public async Task<bool> DeleteAsync(Teacher teacher)
        {
            var existingTeacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.Id == teacher.Id);

            if (existingTeacher == null)
            {
                return false;
            }

            _context.Teachers.Remove(existingTeacher);

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Teachers
                .AnyAsync(t => t.Id == id);
        }

        public async Task<bool> ExistsByUserIdAsync(int userId)
        {
            return await _context.Teachers
                .AnyAsync(t => t.UserId == userId);
        }

        public async Task<bool> DepartmentExistsAsync(int departmentId)
        {
            return await _context.Departments
                .AnyAsync(d => d.Id == departmentId);
        }

        public async Task<bool> HasCourseOfferingsAsync(int teacherId)
        {
            return await _context.CourseOfferings
                .AnyAsync(co => co.TeacherId == teacherId);
        }

        public async Task UpdateAccountStatusAsync(
              int teacherId,
              bool isActive,
              int? adminUserId,
              CancellationToken cancellationToken = default)
        {
            var teacher = await _context.Teachers
                .Include(t => t.User)
                .FirstOrDefaultAsync(
                    t => t.Id == teacherId,
                    cancellationToken);

            if (teacher == null)
            {
                throw new ResourceNotFoundException(
                    "Teacher not found.");
            }

            teacher.User.IsActive = isActive;

            teacher.User.DeactivatedAtUtc =
                isActive ? null : DateTime.UtcNow;

            teacher.User.DeactivatedByUserId =
                isActive ? null : adminUserId;

            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}