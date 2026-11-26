using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Programmes;
using System.Linq.Expressions;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.Curricula;
using SchoolManagementASPBackend.Services.Curricula;

namespace SchoolManagementASPBackend.Repositories.Programmes
{
    public class ProgrammeRepository : IProgrammeRepository
    {
        private readonly SchoolDbContext _context;

        public ProgrammeRepository(SchoolDbContext context)
        {
            _context = context;
        }

        // Implement metthods defined in IProgrammeRepository

        public async Task<Programme> CreateAsync(Programme programme, CancellationToken cancellationToken)
        {
            _context.Programmes.Add(programme);
            await _context.SaveChangesAsync(cancellationToken);

            return await _context.Programmes
                .AsNoTracking()
                .Include(p => p.Department)
                .FirstAsync(p => p.Id == programme.Id, cancellationToken);

        }

        private static readonly PageSorting<ProgrammeReadResponse> Sorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = x => x.Id,
                ["name"] = x => x.Name,
                ["code"] = x => x.Code,
                ["studyType"] = x => x.StudyType,
                ["degreeType"] = x => x.DegreeType,
                ["durationInYears"] = x => x.DurationInYears,
                ["departmentId"] = x => x.DepartmentId,
                ["departmentName"] = x => x.DepartmentName,
                ["requiredCreditUnits"] = x => x.RequiredCreditUnits,
                ["studentCount"] = x => x.StudentCount,
            },
            x => x.Id);

        private static readonly Expression<Func<Programme, ProgrammeReadResponse>> ReadProjection =
            programme => new ProgrammeReadResponse
            {
                Id = programme.Id,
                Name = programme.Name,
                Code = programme.Code,
                StudyType = programme.StudyType,
                DegreeType = programme.DegreeType,
                DurationInYears = programme.DurationInYears,
                DepartmentId = programme.DepartmentId,
                DepartmentName = programme.Department.Name,
                RequiredCreditUnits = programme.RequiredCreditUnits,
                StudentCount = programme.Students.Count
            };

        public async Task<(List<ProgrammeReadResponse> Items, int TotalCount)> GetAllAsync(
            PageQuery pageQuery, int[] departmentIds, string? searchTerm, CancellationToken cancellationToken)
        {
            var query = InDepartments(departmentIds);
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLowerInvariant();
                query = query.Where(programme =>
                    programme.Name.ToLower().Contains(term) || programme.Code.ToLower().Contains(term));
            }

            return await Sorting.ReadAsync(
                query.Select(ReadProjection), pageQuery, "name", cancellationToken);
        }

        private IQueryable<Programme> InDepartments(int[] departmentIds)
        {
            var programmes = _context.Programmes.AsNoTracking();
            return departmentIds.Length == 0
                ? programmes
                : programmes.Where(programme => departmentIds.Contains(programme.DepartmentId));
        }

        public Task<List<ProgrammeReadResponse>> GetOverviewAsync(
            int[] departmentIds, CancellationToken cancellationToken) =>
            InDepartments(departmentIds).OrderBy(programme => programme.Name).ThenBy(programme => programme.Id)
                .Select(ReadProjection).ToListAsync(cancellationToken);

        public Task<int[]> GetExistingDepartmentIdsAsync(int[] departmentIds, CancellationToken cancellationToken) =>
            _context.Departments.Where(department => departmentIds.Contains(department.Id))
                .Select(department => department.Id).ToArrayAsync(cancellationToken);

        public async Task<ProgrammeDetailsResponse?> GetReadByIdAsync(int id, CancellationToken cancellationToken)
        {
            var programme = await _context.Programmes.AsNoTracking()
                .Where(programme => programme.Id == id)
                .Select(programme => new ProgrammeDetailsResponse
                {
                    Id = programme.Id,
                    Name = programme.Name,
                    Code = programme.Code,
                    StudyType = programme.StudyType,
                    DegreeType = programme.DegreeType,
                    DurationInYears = programme.DurationInYears,
                    DepartmentId = programme.DepartmentId,
                    DepartmentName = programme.Department.Name,
                    RequiredCreditUnits = programme.RequiredCreditUnits,
                    FacultyId = programme.Department.FacultyId,
                    FacultyName = programme.Department.Faculty.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (programme is null)
                return null;

            programme.StudentCountsByLevel = await ProgrammeStudents(id)
                .GroupBy(student => student.Level)
                .OrderBy(level => level.Key)
                .Select(level => new ProgrammeStudentLevelCount(level.Key, level.Count()))
                .ToListAsync(cancellationToken);
            return programme;
        }

        public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
            _context.Programmes.AnyAsync(programme => programme.Id == id, cancellationToken);

        private IQueryable<Student> ProgrammeStudents(int id) =>
            _context.Students.AsNoTracking().Where(student => student.ProgrammeId == id);

        private static readonly PageSorting<ProgrammeStudentResponse> StudentSorting = new(
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["firstName"] = student => student.FirstName,
                ["lastName"] = student => student.LastName,
                ["matricNumber"] = student => student.MatricNumber
            },
            student => student.Id);

        public Task<(List<ProgrammeStudentResponse> Items, int TotalCount)> GetStudentsAsync(
            int id, PageQuery pageQuery, int? level, int? admissionYear, CancellationToken cancellationToken)
        {
            var students = ProgrammeStudents(id);
            if (level.HasValue)
                students = students.Where(student => student.Level == level.Value);
            if (admissionYear.HasValue)
                students = students.Where(student => student.AdmissionYear == admissionYear.Value);

            var rows = students.Select(student => new ProgrammeStudentResponse
            {
                Id = student.Id,
                FirstName = student.User.FirstName,
                LastName = student.User.LastName,
                MatricNumber = student.MatricNumber,
                Level = student.Level,
                AdmissionYear = student.AdmissionYear
            });

            return StudentSorting.ReadAsync(rows, pageQuery, "matricNumber", cancellationToken);
        }

        public async Task<Programme?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _context.Programmes
                .AsNoTracking()
                .Include(p => p.Department)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        }

        public Task UpdateAsync(Programme programme, CancellationToken cancellationToken) =>
            CurriculumWriteLock.ExecuteAsync(_context, async () =>
        {
            var existing = await _context.Programmes
               .FirstOrDefaultAsync(d => d.Id == programme.Id, cancellationToken);
            if (existing == null)
            {
                throw new InvalidOperationException($"Programme with ID {programme.Id} not found.");
            }
            if (existing.DepartmentId != programme.DepartmentId &&
                await _context.CurriculumCourses.AnyAsync(placement =>
                    placement.Curriculum.ProgrammeId == programme.Id &&
                    placement.Course.DepartmentId != programme.DepartmentId, cancellationToken))
                throw new ResourceHasActiveRecords("Moving this programme would invalidate its curriculum placements.");

            if (existing.StudyType != programme.StudyType &&
                await _context.Curricula.AnyAsync(curriculum => curriculum.ProgrammeId == programme.Id &&
                    (curriculum.Courses.Any() || curriculum.StudySlots.Any()), cancellationToken))
                throw new ResourceHasActiveRecords("Clear the curriculum placements and configured plan before changing study type.");

            if (CurriculumSlotRules.IsUndergraduate(programme) && existing.DurationInYears != programme.DurationInYears)
            {
                var levels = CurriculumSlotRules.UndergraduateSlots(programme.DurationInYears)
                    .Select(slot => slot.Level).Distinct().ToArray();
                if (await _context.CurriculumCourses.AnyAsync(placement =>
                        placement.Curriculum.ProgrammeId == programme.Id && !levels.Contains(placement.Level), cancellationToken))
                    throw new ResourceHasActiveRecords("Changing this programme's duration would invalidate its curriculum placements.");
            }

            existing.Name = programme.Name;
            existing.Code = programme.Code;
            existing.StudyType = programme.StudyType;
            existing.DegreeType = programme.DegreeType;
            existing.DurationInYears = programme.DurationInYears;
            existing.DepartmentId = programme.DepartmentId;
            existing.RequiredCreditUnits = programme.RequiredCreditUnits;
            return await _context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        public Task DeleteAsync(Programme programme, CancellationToken cancellationToken) =>
            CurriculumWriteLock.ExecuteAsync(_context, async () =>
        {
            var existing = await _context.Programmes
                .FirstOrDefaultAsync(d => d.Id == programme.Id, cancellationToken);
            if (existing == null)
            {
                throw new InvalidOperationException($"Programme with ID {programme.Id} not found.");
            }
            var curriculum = await _context.Curricula.SingleOrDefaultAsync(
                curriculum => curriculum.ProgrammeId == programme.Id, cancellationToken);
            if (curriculum is not null)
            {
                if (await _context.CurriculumCourses.AnyAsync(placement =>
                        placement.CurriculumId == curriculum.Id, cancellationToken))
                    throw new ResourceHasActiveRecords("Remove this programme's curriculum placements before deleting it.");
                if (await _context.CurriculumStudySlots.AnyAsync(slot => slot.CurriculumId == curriculum.Id, cancellationToken))
                    throw new ResourceHasActiveRecords("Clear this programme's curriculum plan before deleting it.");
                _context.Curricula.Remove(curriculum);
            }
            _context.Programmes.Remove(existing);
            return await _context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);


        public async Task<bool> CodeExistsAsync(string code, int? excludeProgrammeId, CancellationToken cancellationToken)
        {
            return await _context.Programmes.AsNoTracking()
                .AnyAsync(p => p.Code == code && (!excludeProgrammeId.HasValue || p.Id != excludeProgrammeId.Value), cancellationToken);
        }
    }
}
