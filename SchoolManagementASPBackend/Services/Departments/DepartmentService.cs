using SchoolManagementASPBackend.DTOs.Departments;
using SchoolManagementASPBackend.DTOs.Overview;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Paging;
using SchoolManagementASPBackend.Repositories.Departments;

namespace SchoolManagementASPBackend.Services.Departments
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IDepartmentRepository _departmentRepository;
        private readonly ILogger<DepartmentService> _logger;

        public DepartmentService(
            IDepartmentRepository departmentRepository,
            ILogger<DepartmentService> logger)
        {
            _departmentRepository = departmentRepository;
            _logger = logger;
        }

        public async Task<DepartmentResponse> CreateAsync(
            CreateDepartmentRequest request,
            CancellationToken cancellationToken = default)
        {
            string name = request.Name.Trim();
            string code = request.Code.Trim().ToUpperInvariant();

            ValidateDepartmentFields(name, code);

            if (request.FacultyId <= 0)
            {
                throw new InvalidResourceIdException(
                    "Faculty ID must be greater than zero.");
            }

            if (await _departmentRepository.CodeExistsAsync(
                code, null, cancellationToken))
            {
                throw new DuplicateResourceException(
                    $"A department with code '{code}' already exists.");
            }

            if (!await _departmentRepository.FacultyExistsAsync(
                request.FacultyId, cancellationToken))
            {
                throw new ResourceNotFoundException(
                    $"Faculty with ID {request.FacultyId} does not exist.");
            }

            var department = new Department
            {
                Name = name,
                Code = code,
                FacultyId = request.FacultyId
            };

            var created = await _departmentRepository.CreateAsync( department, cancellationToken );

            _logger.LogInformation(
                "Department {DepartmentId} created with code {DepartmentCode}",
                created.Id,
                created.Code);

            return MapResponse(created);


        }

        public async Task<DepartmentPaginationResponse> GetAllAsync(
            PageQuery pageQuery,
            int? facultyId,
            int? courseId,
            bool includeCounts,
            CancellationToken cancellationToken = default)
        {
            var (items, count) = await _departmentRepository.GetAllAsync(
                pageQuery, facultyId, courseId, includeCounts, cancellationToken);

            var response = new DepartmentPaginationResponse
            {
                Departments = items
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<DepartmentOverviewResponse> GetOverviewAsync(int[] facultyIds, CancellationToken cancellationToken)
        {
            var faculties = await _departmentRepository.GetOverviewAsync(facultyIds, cancellationToken);
            var scope = OverviewScope.Create(facultyIds, faculties.Select(faculty => new OverviewFaculty(faculty.Id, faculty.Name)));
            var departments = faculties.SelectMany(faculty => faculty.Departments,
                (faculty, department) => (Faculty: faculty, Department: department))
                .OrderBy(row => row.Department.Name, StringComparer.Ordinal)
                .ThenBy(row => row.Department.Id)
                .ToArray();
            var totals = new DepartmentOverviewTotals(departments.Length, departments.Sum(row => row.Department.ProgrammeCount),
                departments.Sum(row => row.Department.StudentCount), departments.Sum(row => row.Department.TeacherCount));
            var breakdown = departments.Select(row => new DepartmentOverviewRow(
                row.Department.Id, row.Department.Name, row.Faculty.Id, row.Faculty.Name,
                row.Department.StudentCount, row.Department.TeacherCount)).ToArray();
            return new(scope, totals, breakdown);
        }

        public async Task<DepartmentDetailsResponse> GetDetailsByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);
            return await _departmentRepository.GetDetailsByIdAsync(id, cancellationToken)
                ?? throw new ResourceNotFoundException($"Department with ID {id} does not exist.");
        }

        public async Task<DepartmentResponse> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);
            var department = await _departmentRepository.GetByIdAsync(
                id, cancellationToken);

            if (department == null)
            {
                throw new ResourceNotFoundException(
                    $"Department with ID {id} does not exist.");
            }
            return MapResponse(department);
        }

        public async Task<IReadOnlyList<DepartmentResponse>> GetByFacultyIdAsync(
            int facultyId,
            CancellationToken cancellationToken = default)
        {
            ValidateId(facultyId);

            if (!await _departmentRepository.FacultyExistsAsync(
    facultyId, cancellationToken))
            {
                throw new ResourceNotFoundException(
                    $"Faculty with ID {facultyId} does not exist.");
            }

            var departments = await _departmentRepository.GetByFacultyIdAsync(
                facultyId, cancellationToken);
            return departments.Select(MapResponse).ToList();
        }

        public async Task<DepartmentResponse> UpdateAsync(
            int id,
            UpdateDepartmentRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);

            var existing = await _departmentRepository.GetByIdAsync(
                id, cancellationToken);

            if (existing == null)
            {
                throw new ResourceNotFoundException(
                    $"Department with ID {id} does not exist.");
            }

            string name = request.Name.Trim();
            string code = request.Code.Trim().ToUpperInvariant();

            ValidateDepartmentFields(name, code);

            if (request.FacultyId <= 0)
            {
                throw new InvalidResourceIdException(
                    "Faculty ID must be greater than zero.");
            }

            if (await _departmentRepository.CodeExistsAsync(
                code, id, cancellationToken))
            {
                throw new DuplicateResourceException(
                    $"A department with code '{code}' already exists.");
            }

            if (!await _departmentRepository.FacultyExistsAsync(
                request.FacultyId, cancellationToken))
            {
                throw new ResourceNotFoundException(
                    $"Faculty with ID {request.FacultyId} does not exist.");
            }

            existing.Name = name;
            existing.Code = code;
            existing.FacultyId = request.FacultyId;

            await _departmentRepository.UpdateAsync(existing, cancellationToken);
            _logger.LogInformation(
                "Department {DepartmentId} updated with code {DepartmentCode}",
                existing.Id,
                existing.Code);
            return MapResponse(existing);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            ValidateId(id);

            var existing = await _departmentRepository.GetByIdAsync(
                id, cancellationToken);
            if (existing == null)
            {
                throw new ResourceNotFoundException(
                    $"Department with ID {id} does not exist.");
            }

            if (await _departmentRepository.HasAcademicRecordsAsync(
                id, cancellationToken))
            {
                throw new ResourceHasActiveRecords(
                    $"Cannot delete department because it has associated academic records.");
            }

            await _departmentRepository.DeleteAsync(existing, cancellationToken);
            _logger.LogInformation(
                "Department {DepartmentId} deleted",
                existing.Id);
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "Department ID must be greater than zero.");
            }
        }

        private static void ValidateDepartmentFields(
            string name,
            string code)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            {
                throw new InvalidResourceException(
                    "Department name is required and must not exceed 100 characters.");
            }

            if (string.IsNullOrWhiteSpace(code) || code.Length > 10)
            {
                throw new InvalidResourceException(
                    "Department code is required and must not exceed 10 characters.");
            }
        }

        private DepartmentResponse MapResponse(Department department)
        {
            return new DepartmentResponse
            {
                Id = department.Id,
                Name = department.Name,
                Code = department.Code,
                FacultyId = department.FacultyId,
                FacultyName = department.Faculty.Name
            };
        }
    }
}
