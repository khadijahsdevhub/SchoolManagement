using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.DTOs.Programmes;
using System.Linq.Expressions;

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
            PageQuery pageQuery, int? departmentId, CancellationToken cancellationToken)
        {
            var query = _context.Programmes.AsNoTracking();
            if (departmentId.HasValue)
                query = query.Where(programme => programme.DepartmentId == departmentId.Value);

            return await Sorting.ReadAsync(
                query.Select(ReadProjection), pageQuery, "name", cancellationToken);
        }

        public Task<ProgrammeReadResponse?> GetReadByIdAsync(int id, CancellationToken cancellationToken) =>
            _context.Programmes.AsNoTracking()
                .Where(programme => programme.Id == id)
                .Select(ReadProjection)
                .FirstOrDefaultAsync(cancellationToken);

        public async Task<Programme?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _context.Programmes
                .AsNoTracking()
                .Include(p => p.Department)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        }

        public async Task UpdateAsync(Programme programme, CancellationToken cancellationToken)
        {
            var existing = await _context.Programmes
               .FirstOrDefaultAsync(d => d.Id == programme.Id, cancellationToken);
            if (existing == null)
            {
                throw new InvalidOperationException($"Programme with ID {programme.Id} not found.");
            }
            existing.Name = programme.Name;
            existing.Code = programme.Code;
            existing.StudyType = programme.StudyType;
            existing.DegreeType = programme.DegreeType;
            existing.DurationInYears = programme.DurationInYears;
            existing.DepartmentId = programme.DepartmentId;
            existing.RequiredCreditUnits = programme.RequiredCreditUnits;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(Programme programme, CancellationToken cancellationToken)
        {
            var existing = await _context.Programmes
                .FirstOrDefaultAsync(d => d.Id == programme.Id, cancellationToken);
            if (existing == null)
            {
                throw new InvalidOperationException($"Programme with ID {programme.Id} not found.");
            }
            _context.Programmes.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }


        public async Task<bool> CodeExistsAsync(string code, int? excludeProgrammeId, CancellationToken cancellationToken)
        {
            return await _context.Programmes.AsNoTracking()
                .AnyAsync(p => p.Code == code && (!excludeProgrammeId.HasValue || p.Id != excludeProgrammeId.Value), cancellationToken);
        }
    }
}
