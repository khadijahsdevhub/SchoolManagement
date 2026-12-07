using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using System.Data;

namespace SchoolManagementASPBackend.Repositories.Students
{
    public class StudentRepository : IStudentRepository
    {
        private readonly SchoolDbContext _context;

        public StudentRepository(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<int> CreateStudentAsync(Student student, CancellationToken cancellationToken)
        {

            var programme = await _context.Programmes.FirstOrDefaultAsync(p => p.Id == student.ProgrammeId, cancellationToken);

            if (programme == null)
            {
                throw new ArgumentException($"Programme with ID {student.ProgrammeId} does not exist.");
            }

            student.MatricNumber = await GenerateMatricNumber(student.ProgrammeId, student.AdmissionYear, cancellationToken);

            _context.Students.Add(student);

            await _context.SaveChangesAsync(cancellationToken);

            return student.Id;
        }

        public async Task<Student?> GetStudentByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _context.Students
                .AsNoTracking()
                .Include(s => s.User)
                .Include(s => s.Programme)
                .FirstOrDefaultAsync(
                    s => s.Id == id,
                    cancellationToken);
        }

        public Task<Student?> GetAdminStudentByIdAsync(int id, bool trackChanges, CancellationToken cancellationToken)
        {
            var query = _context.Students
                .Include(student => student.User)
                .Include(student => student.Programme)
                    .ThenInclude(programme => programme.Department)
                        .ThenInclude(department => department.Faculty);
            return (trackChanges ? query.AsTracking() : query.AsNoTracking())
                .SingleOrDefaultAsync(student => student.Id == id, cancellationToken);
        }

        public Task<bool> EmailInUseAsync(string email, int userId, CancellationToken cancellationToken) =>
            _context.Users.AnyAsync(user => user.Id != userId && user.Email == email, cancellationToken);

        public async Task SaveProfileAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (SqlServerConstraint.IsDuplicate(exception, "IX_Users_Email"))
            {
                throw new DuplicateResourceException("Email is already registered.");
            }
        }

        public async Task<bool> SetAccountStatusAsync(
            int studentId, bool isActive, int adminUserId, CancellationToken cancellationToken)
        {
            DateTime? deactivatedAt = isActive ? null : DateTime.UtcNow;
            int? deactivatedBy = isActive ? null : adminUserId;
            var affected = await _context.Users
                .Where(user => user.IsActive != isActive &&
                    _context.Students.Any(student => student.Id == studentId && student.UserId == user.Id))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(user => user.IsActive, isActive)
                    .SetProperty(user => user.DeactivatedAtUtc, deactivatedAt)
                    .SetProperty(user => user.DeactivatedByUserId, deactivatedBy), cancellationToken);
            return affected == 1;
        }

        public async Task<Student?> UpdateStudentAsync(Student student, CancellationToken cancellationToken)
        {
            var studentToUpdate = await _context.Students
                .Include(s => s.User)
                .Include(s => s.Programme)
                .FirstOrDefaultAsync(s => s.Id == student.Id, cancellationToken);

            if (studentToUpdate == null)
            {
                return null;
            }

            if (studentToUpdate.ProgrammeId != student.ProgrammeId)
            {
                studentToUpdate.ProgrammeId = student.ProgrammeId;

                studentToUpdate.MatricNumber = await GenerateMatricNumber(student.ProgrammeId, studentToUpdate.AdmissionYear, cancellationToken);
            }
            studentToUpdate.Level = student.Level;

            await _context.SaveChangesAsync(cancellationToken);

            return studentToUpdate;

        }

        public Task<(List<Student> Students, int TotalCount)> GetStudentsAsync(
            StudentQueryParameters parameters, CancellationToken cancellationToken) =>
            ReadStudentsAsync(parameters, applyAdminFilters: false, cancellationToken);

        public Task<(List<Student> Students, int TotalCount)> GetAdminStudentsAsync(
            StudentQueryParameters parameters, CancellationToken cancellationToken) =>
            ReadStudentsAsync(parameters, applyAdminFilters: true, cancellationToken);

        private async Task<(List<Student> Students, int TotalCount)> ReadStudentsAsync(
       StudentQueryParameters studentQueryParameters,
       bool applyAdminFilters,
       CancellationToken cancellationToken)
        {
            IQueryable<Student> query = _context.Students
                .AsNoTracking()
                .Include(s => s.User)
                .Include(s => s.Programme);


            if (!string.IsNullOrWhiteSpace(studentQueryParameters.SearchTerm))
            {
                string searchTerm = studentQueryParameters.SearchTerm.Trim();

                query = query.Where(s =>
                    s.MatricNumber.Contains(searchTerm) ||
                    s.User.FirstName.Contains(searchTerm) ||
                    s.User.LastName.Contains(searchTerm) ||
                    (s.User.FirstName + " " + s.User.LastName).Contains(searchTerm) ||
                    (s.User.Email != null && s.User.Email.Contains(searchTerm)));
            }

            if (applyAdminFilters)
            {
                if (studentQueryParameters.ProgrammeId is int programmeId)
                    query = query.Where(student => student.ProgrammeId == programmeId);
                if (studentQueryParameters.Level is int level)
                    query = query.Where(student => student.Level == level);
                if (studentQueryParameters.AdmissionYear is int admissionYear)
                    query = query.Where(student => student.AdmissionYear == admissionYear);
                if (studentQueryParameters.IsActive is bool isActive)
                    query = query.Where(student => student.User.IsActive == isActive);
            }

            if (!string.IsNullOrWhiteSpace(studentQueryParameters.SortBy))
            {
                if (studentQueryParameters.SortBy.Equals(
                    "firstname",
                    StringComparison.OrdinalIgnoreCase))
                {
                    query = studentQueryParameters.SortDescending
                        ? query.OrderByDescending(s => s.User.FirstName).ThenBy(s => s.Id)
                        : query.OrderBy(s => s.User.FirstName).ThenBy(s => s.Id);
                }
                else if (studentQueryParameters.SortBy.Equals(
                    "lastname",
                    StringComparison.OrdinalIgnoreCase))
                {
                    query = studentQueryParameters.SortDescending
                        ? query.OrderByDescending(s => s.User.LastName).ThenBy(s => s.Id)
                        : query.OrderBy(s => s.User.LastName).ThenBy(s => s.Id);
                }
                else if (studentQueryParameters.SortBy.Equals(
                    "matricnumber",
                    StringComparison.OrdinalIgnoreCase))
                {
                    query = studentQueryParameters.SortDescending
                        ? query.OrderByDescending(s => s.MatricNumber).ThenBy(s => s.Id)
                        : query.OrderBy(s => s.MatricNumber).ThenBy(s => s.Id);
                }
                else if (studentQueryParameters.SortBy.Equals(
                    "level",
                    StringComparison.OrdinalIgnoreCase))
                {
                    query = studentQueryParameters.SortDescending
                        ? query.OrderByDescending(s => s.Level).ThenBy(s => s.Id)
                        : query.OrderBy(s => s.Level).ThenBy(s => s.Id);
                }
                else
                {
                    query = query.OrderBy(s => s.Id);
                }
            }
            else
            {
                query = query.OrderBy(s => s.Id);
            }

            int totalCount = await query.CountAsync(cancellationToken);

            var offset = (studentQueryParameters.Page - 1L) * studentQueryParameters.PageSize;
            if (offset >= totalCount)
                return ([], totalCount);

            var students = await query
                .Skip((int)offset)
                .Take(studentQueryParameters.PageSize)
                .ToListAsync(cancellationToken);

            return (students, totalCount);
        }

        private async Task<string> GenerateMatricNumber(int programmeId, int admissionYear, CancellationToken cancellationToken)
        {
            var programme = await _context.Programmes.FirstOrDefaultAsync(p => p.Id == programmeId, cancellationToken);
            if (programme == null)
            {
                throw new ArgumentException($"Programme with ID {programmeId} does not exist.");
            }
            string prefix = programme.StudyType switch
            {
                "Undergraduate" => "U",
                "Postgraduate" => "P",
                _ => throw new InvalidOperationException("The programme has an unsupported study type.")
            };
            var sequence = await _context.StudentMatricSequences
                .FirstOrDefaultAsync(s => s.ProgrammeId == programmeId && s.Year == admissionYear, cancellationToken);
            if (sequence == null)
            {
                sequence = new StudentMatricSequence
                {
                    ProgrammeId = programmeId,
                    Year = admissionYear,
                    LastNumber = 1
                };
                _context.StudentMatricSequences.Add(sequence);
            }
            else
            {
                sequence.LastNumber++;
            }
            return $"{prefix}-{programme.Code}/{admissionYear}/{sequence.LastNumber:D4}";
        }

        public Task<bool> UserExistsAsync(
          int userId,
          CancellationToken cancellationToken) =>
          _context.Users.AnyAsync(
              u => u.Id == userId,
              cancellationToken);

        public Task<bool> ProgrammeExistsAsync(
            int programmeId,
            CancellationToken cancellationToken) =>
            _context.Programmes.AnyAsync(
                p => p.Id == programmeId,
                cancellationToken);

        public Task<bool> StudentProfileExistsAsync(
            int userId,
            CancellationToken cancellationToken) =>
            _context.Students.AnyAsync(
                s => s.UserId == userId,
                cancellationToken);


    }
}
