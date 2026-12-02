
using SchoolManagementASPBackend.DTOs.Faculties;
using SchoolManagementASPBackend.DTOs.Overview;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Faculties;

namespace SchoolManagementASPBackend.Services.Faculties
{
    public class FacultyService : IFacultyService
    {
        private readonly IFacultyRepository _repository;
        private readonly ILogger<FacultyService> _logger;

        public FacultyService(
            IFacultyRepository repository,
            ILogger<FacultyService> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public async Task<FacultyResponse> CreateAsync(
            CreateFacultyRequest request,
            CancellationToken cancellationToken = default)
        {
            string name = request.Name.Trim();
            string code = request.Code.Trim().ToUpperInvariant();

            ValidateFacultyFields(name, code);

            if (await _repository.CodeExistsAsync(
                code, null, cancellationToken))
            {
                throw new DuplicateResourceException(
                    $"A faculty with code '{code}' already exists.");
            }

            var faculty = new Faculty
            {
                Name = name,
                Code = code
            };

            var created = await _repository.CreateFacultyAsync(
                faculty, cancellationToken);

            _logger.LogInformation(
                "Faculty {FacultyId} created with code {FacultyCode}",
                created.Id,
                created.Code);

            return MapResponse(created);
        }

        public async Task<FacultyPaginationResponse> GetAllAsync(
            FacultyQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            if (query.Page < 1)
                throw new ArgumentException("Page number must be greater than zero.");

            if (query.PageSize < 1 || query.PageSize > 100)
                throw new ArgumentException("Page size must be between 1 and 100.");

            var sortBy = string.IsNullOrWhiteSpace(query.SortBy)
                ? "name"
                : query.SortBy.ToLowerInvariant();

            if (sortBy is not ("name" or "code" or "departmentcount" or "teachercount" or "studentcount"))
                throw new ArgumentException("SortBy must be name, code, departmentCount, teacherCount, or studentCount.");

            var (faculties, totalCount) = await _repository.GetAllAsync(
                query.Page, query.PageSize, sortBy, query.SortDescending, cancellationToken);

            return new FacultyPaginationResponse
            {
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize),
                Faculties = faculties
            };
        }


        public async Task<FacultyOverviewResponse> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken)
        {
            var rows = await _repository.GetOverviewAsync(facultyIds, cancellationToken);
            var scope = OverviewScope.Create(facultyIds, rows.Select(row => new OverviewFaculty(row.Id, row.Name)));
            var totals = new FacultyOverviewTotals(rows.Count, rows.Sum(row => row.DepartmentCount),
                rows.Sum(row => row.StudentCount), rows.Sum(row => row.TeacherCount));
            var breakdown = rows.Select(row => new FacultyOverviewRow(
                row.Id, row.Name, row.StudentCount, row.TeacherCount)).ToArray();
            return new(scope, totals, breakdown);
        }


        public async Task<FacultyResponse> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);

            var faculty = await _repository.GetByIdAsync(
                id, cancellationToken);

            if (faculty == null)
            {
                throw new ResourceNotFoundException(
                    $"Faculty with ID {id} was not found.");
            }

            return MapResponse(faculty);
        }

        public async Task<FacultyDetailsResponse> GetDetailsByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);

            return await _repository.GetDetailsByIdAsync(id, cancellationToken)
                ?? throw new ResourceNotFoundException($"Faculty with ID {id} was not found.");
        }

        public async Task<FacultyResponse> UpdateAsync(
            int id,
            UpdateFacultyRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);

            string name = request.Name.Trim();
            string code = request.Code.Trim().ToUpperInvariant();

            ValidateFacultyFields(name, code);

            var existing = await _repository.GetByIdAsync(
                id, cancellationToken);

            if (existing == null)
            {
                throw new ResourceNotFoundException(
                    $"Faculty with ID {id} was not found.");
            }

            if (await _repository.CodeExistsAsync(
                code, id, cancellationToken))
            {
                throw new DuplicateResourceException(
                    $"A faculty with code '{code}' already exists.");
            }

            existing.Name = name;
            existing.Code = code;

            await _repository.UpdateAsync(
                existing, cancellationToken);

            _logger.LogInformation(
                "Faculty {FacultyId} updated",
                id);

            return MapResponse(existing);
        }

        public async Task DeleteAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);

            var faculty = await _repository.GetByIdAsync(
                id, cancellationToken);

            if (faculty == null)
            {
                throw new ResourceNotFoundException(
                    $"Faculty with ID {id} was not found.");
            }

            if (await _repository.HasDepartmentsAsync(
                id, cancellationToken))
            {
                throw new FacultyHasDepartmentsException(
                    $"Faculty '{faculty.Name}' cannot be deleted because it has departments.");
            }

            await _repository.DeleteAsync(
                faculty, cancellationToken);

            _logger.LogInformation(
                "Faculty {FacultyId} deleted",
                id);
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "Faculty ID must be greater than zero.");
            }
        }

        private static void ValidateFacultyFields(
            string name,
            string code)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            {
                throw new InvalidResourceException(
                    "Faculty name is required and must not exceed 100 characters.");
            }

            if (string.IsNullOrWhiteSpace(code) || code.Length > 10)
            {
                throw new InvalidResourceException(
                    "Faculty code is required and must not exceed 10 characters.");
            }
        }

        private static FacultyResponse MapResponse(Faculty faculty)
        {
            return new FacultyResponse
            {
                Id = faculty.Id,
                Name = faculty.Name,
                Code = faculty.Code
            };
        }
    }
}
