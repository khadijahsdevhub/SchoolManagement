using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Students;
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

        public async Task<Student?> UpdateStudentAsync(Student student, CancellationToken cancellationToken)
        {
            var studentToUpdate = await _context.Students.FirstOrDefaultAsync(s => s.Id == student.Id, cancellationToken);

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

        public async Task<(List<Student> Students, int TotalCount)> GetStudentsAsync(
       StudentQueryParameters studentQueryParameters,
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
                    (s.User.Email != null && s.User.Email.Contains(searchTerm)));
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
