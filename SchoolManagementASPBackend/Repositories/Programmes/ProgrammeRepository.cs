using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.StudentApi.Data;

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

        public async Task<List<Programme>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _context.Programmes
                .AsNoTracking()
                .Include(p => p.Department)
                .OrderBy(p => p.Name)
                .ToListAsync(cancellationToken);

        }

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
