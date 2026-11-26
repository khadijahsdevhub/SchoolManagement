using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Departments;
using SchoolManagementASPBackend.Repositories.Programmes;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Programmes
{
    public class ProgrammeService : IProgrammeService
    {
        private readonly IProgrammeRepository _programmeRepository;
        private readonly IDepartmentRepository _departmentRepository;

        private static readonly HashSet<string> ValidStudyTypes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "Undergraduate",
                "Postgraduate",
                "Doctorate"
            };

        private static readonly Dictionary<string, string> ValidDegreeTypes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["B.Sc."] = "B.Sc.",
                ["M.Sc."] = "M.Sc.",
                ["Ph.D."] = "Ph.D."
            };

        public ProgrammeService(
            IProgrammeRepository programmeRepository,
            IDepartmentRepository departmentRepository)
        {
            _programmeRepository = programmeRepository;
            _departmentRepository = departmentRepository;
        }

        public async Task<ProgrammePaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            int[] departmentIds,
            string? searchTerm,
            CancellationToken cancellationToken)
        {
            var (items, count) = await _programmeRepository.GetAllAsync(
                pageQuery, departmentIds, searchTerm, cancellationToken);

            var response = new ProgrammePaginationResponse
            {
                Programmes = items
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<ProgrammeOverviewResponse> GetOverviewAsync(
            int[] departmentIds, CancellationToken cancellationToken)
        {
            if (departmentIds.Length > 0)
            {
                var existing = await _programmeRepository.GetExistingDepartmentIdsAsync(departmentIds, cancellationToken);
                var missing = departmentIds.Except(existing).Order().ToArray();
                if (missing.Length > 0)
                    throw new ResourceNotFoundException($"Department IDs not found: {string.Join(", ", missing)}.");
            }

            var rows = await _programmeRepository.GetOverviewAsync(departmentIds, cancellationToken);
            return new ProgrammeOverviewResponse(
                new ProgrammeOverviewScope(departmentIds.Order().ToArray()),
                new ProgrammeOverviewTotals(rows.Count, rows.Select(row => row.DepartmentId).Distinct().Count(),
                    rows.Sum(row => row.StudentCount)),
                rows.Select(row => new ProgrammeOverviewRow(row.Id, row.Name, row.StudentCount)).ToArray(),
                rows.GroupBy(row => row.DegreeType, StringComparer.Ordinal)
                    .OrderBy(group => group.Key, StringComparer.Ordinal)
                    .Select(group => new ProgrammeDegreeTypeRow(group.Key, group.Count())).ToArray());
        }

        public async Task<ProgrammeDetailsResponse> GetByIdAsync(
            int id,
            CancellationToken cancellationToken)
        {
            ValidateId(id);

            var programme = await _programmeRepository.GetReadByIdAsync(
                id,
                cancellationToken);

            if (programme == null)
            {
                throw new ResourceNotFoundException(
                    $"Programme with ID {id} was not found.");
            }

            return programme;
        }

        public async Task<ProgrammeRosterResponse> GetStudentsAsync(
            int id, PageQuery pageQuery, int? level, int? admissionYear, CancellationToken cancellationToken)
        {
            ValidateId(id);
            if (!await _programmeRepository.ExistsAsync(id, cancellationToken))
                throw new ResourceNotFoundException($"Programme with ID {id} was not found.");

            var (items, count) = await _programmeRepository.GetStudentsAsync(
                id, pageQuery, level, admissionYear, cancellationToken);
            var response = new ProgrammeRosterResponse { Students = items };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<ProgrammeResponse> CreateAsync(
            CreateProgrammeRequest request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            ValidateProgrammeData(
                request.Name,
                request.Code,
                request.StudyType,
                request.DegreeType,
                request.DurationInYears,
                request.DepartmentId);

            var name = request.Name.Trim();
            var code = NormalizeCode(request.Code);
            var studyType = NormalizeStudyType(request.StudyType);
            var degreeType = NormalizeDegreeType(request.DegreeType);

            await ValidateDepartmentExistsAsync(
                request.DepartmentId,
                cancellationToken);

            await EnsureCodeIsUniqueAsync(
                code,
                null,
                cancellationToken);

            var programme = new Programme
            {
                Name = name,
                Code = code,
                StudyType = studyType,
                DegreeType = degreeType,
                DurationInYears = request.DurationInYears,
                DepartmentId = request.DepartmentId,
                RequiredCreditUnits = request.RequiredCreditUnits
            };

            var createdProgramme = await _programmeRepository.CreateAsync(
                programme,
                cancellationToken);

            return MapToResponse(createdProgramme);
        }

        public async Task<ProgrammeResponse> UpdateAsync(
            int id,
            UpdateProgrammeRequest request,
            CancellationToken cancellationToken)
        {
            ValidateId(id);
            ArgumentNullException.ThrowIfNull(request);

            ValidateProgrammeData(
                request.Name,
                request.Code,
                request.StudyType,
                request.DegreeType,
                request.DurationInYears,
                request.DepartmentId);

            var existingProgramme = await _programmeRepository.GetByIdAsync(
                id,
                cancellationToken);

            if (existingProgramme == null)
            {
                throw new ResourceNotFoundException(
                    $"Programme with ID {id} was not found.");
            }

            var name = request.Name.Trim();
            var code = NormalizeCode(request.Code);
            var studyType = NormalizeStudyType(request.StudyType);
            var degreeType = NormalizeDegreeType(request.DegreeType);

            await ValidateDepartmentExistsAsync(
                request.DepartmentId,
                cancellationToken);

            await EnsureCodeIsUniqueAsync(
                code,
                id,
                cancellationToken);

            var updatedProgramme = new Programme
            {
                Id = id,
                Name = name,
                Code = code,
                StudyType = studyType,
                DegreeType = degreeType,
                DurationInYears = request.DurationInYears,
                DepartmentId = request.DepartmentId,
                RequiredCreditUnits = request.RequiredCreditUnits
            };

            await _programmeRepository.UpdateAsync(
                updatedProgramme,
                cancellationToken);

            var result = await _programmeRepository.GetByIdAsync(
                id,
                cancellationToken);

            if (result == null)
            {
                throw new ResourceNotFoundException(
                    $"Programme with ID {id} was not found after updating.");
            }

            return MapToResponse(result);
        }



        public async Task DeleteAsync(
            int id,
            CancellationToken cancellationToken)
        {
            ValidateId(id);

            var programme = await _programmeRepository.GetByIdAsync(
                id,
                cancellationToken);

            if (programme == null)
            {
                throw new ResourceNotFoundException(
                    $"Programme with ID {id} was not found.");
            }

            await _programmeRepository.DeleteAsync(
                programme,
                cancellationToken);
        }

        private async Task ValidateDepartmentExistsAsync(
            int departmentId,
            CancellationToken cancellationToken)
        {
            var department = await _departmentRepository.GetByIdAsync(
                departmentId,
                cancellationToken);

            if (department == null)
            {
                throw new ResourceNotFoundException(
                    $"Department with ID {departmentId} was not found.");
            }
        }

        private async Task EnsureCodeIsUniqueAsync(
            string code,
            int? excludeProgrammeId,
            CancellationToken cancellationToken)
        {
            var exists = await _programmeRepository.CodeExistsAsync(
                code,
                excludeProgrammeId,
                cancellationToken);

            if (exists)
            {
                throw new DuplicateResourceException(
                    $"A programme with code '{code}' already exists.");
            }
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "Programme ID must be greater than zero.");
            }
        }

        private static void ValidateProgrammeData(
            string name,
            string code,
            string studyType,
            string degreeType,
            int durationInYears,
            int departmentId)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Programme name is required.");
            }

            if (name.Trim().Length > 100)
            {
                throw new ArgumentException(
                    "Programme name cannot exceed 100 characters.");
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException(
                    "Programme code is required.");
            }

            if (code.Trim().Length > 10)
            {
                throw new ArgumentException(
                    "Programme code cannot exceed 10 characters.");
            }

            if (string.IsNullOrWhiteSpace(studyType) ||
                !ValidStudyTypes.Contains(studyType.Trim()))
            {
                throw new ArgumentException(
                    "StudyType must be Undergraduate, Postgraduate, or Doctorate.");
            }

            if (string.IsNullOrWhiteSpace(degreeType) ||
                !ValidDegreeTypes.ContainsKey(degreeType.Trim()))
            {
                throw new ArgumentException(
                    "DegreeType must be B.Sc., M.Sc., or Ph.D.");
            }

            if (durationInYears < 1 || durationInYears > 10)
            {
                throw new ArgumentException(
                    "DurationInYears must be between 1 and 10.");
            }

            if (departmentId <= 0)
            {
                throw new InvalidResourceIdException(
                    "Department ID must be greater than zero.");
            }

            ValidateDegreeCompatibility(
                studyType.Trim(),
                degreeType.Trim());
        }

        private static void ValidateDegreeCompatibility(
            string studyType,
            string degreeType)
        {
            var isValid = studyType.Equals(
                              "Undergraduate",
                              StringComparison.OrdinalIgnoreCase)
                          && degreeType.Equals(
                              "B.Sc.",
                              StringComparison.OrdinalIgnoreCase)
                          ||
                          studyType.Equals(
                              "Postgraduate",
                              StringComparison.OrdinalIgnoreCase)
                          && degreeType.Equals(
                              "M.Sc.",
                              StringComparison.OrdinalIgnoreCase)
                          ||
                          studyType.Equals(
                              "Doctorate",
                              StringComparison.OrdinalIgnoreCase)
                          && degreeType.Equals(
                              "Ph.D.",
                              StringComparison.OrdinalIgnoreCase);

            if (!isValid)
            {
                throw new ArgumentException(
                    "DegreeType must correspond to the selected StudyType.");
            }
        }

        private static string NormalizeCode(string code)
        {
            return code.Trim().ToUpperInvariant();
        }

        private static string NormalizeStudyType(string studyType)
        {
            return ValidStudyTypes.First(
                value => value.Equals(
                    studyType.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizeDegreeType(string degreeType)
        {
            return ValidDegreeTypes[degreeType.Trim()];
        }

        private static ProgrammeResponse MapToResponse(
            Programme programme)
        {
            return new ProgrammeResponse
            {
                Id = programme.Id,
                Name = programme.Name,
                Code = programme.Code,
                StudyType = programme.StudyType,
                DegreeType = programme.DegreeType,
                DurationInYears = programme.DurationInYears,
                DepartmentId = programme.DepartmentId,
                DepartmentName = programme.Department.Name,
                RequiredCreditUnits = programme.RequiredCreditUnits
            };
        }

        
    }
}
