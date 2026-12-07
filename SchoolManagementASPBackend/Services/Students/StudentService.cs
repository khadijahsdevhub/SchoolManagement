using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Students;

namespace SchoolManagementASPBackend.Services.Students
{
    public class StudentService : IStudentService
    {
        private readonly IStudentRepository _repository;
        private readonly ILogger<StudentService> _logger;

        public StudentService(IStudentRepository repository, ILogger<StudentService> logger)
        {
            this._repository = repository;
            this._logger = logger;
        }

        public async Task<StudentResponse> CreateStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken)
        {

            if (request.AdmissionYear < 2000 || request.AdmissionYear > DateTime.UtcNow.Year)
                throw new ArgumentException("Admission year must be between 2000 and the current year.");

            if (!await _repository.UserExistsAsync(request.UserId, cancellationToken))
                throw new ResourceNotFoundException($"User with ID {request.UserId} does not exist.");

            if (await _repository.StudentProfileExistsAsync(request.UserId, cancellationToken))
                throw new DuplicateResourceException($"Student profile for user ID {request.UserId} already exists.");

            if (!await _repository.ProgrammeExistsAsync(request.ProgrammeId, cancellationToken))
                throw new ResourceNotFoundException($"Programme with ID {request.ProgrammeId} does not exist.");

            if (request.Level < 100 || request.Level > 900 || request.Level % 100 != 0)
                throw new ArgumentException("Level must be between 100 and 900 and a multiple of 100.");

            var student = new Student
            {
                UserId = request.UserId,
                ProgrammeId = request.ProgrammeId,
                AdmissionYear = request.AdmissionYear,
                Level = request.Level
            };

            _logger.LogInformation(
                "Creating student profile for user {UserId}",
                request.UserId);

            int id = await _repository.CreateStudentAsync(
                student, cancellationToken);

            var created = await _repository.GetStudentByIdAsync(
                id, cancellationToken);

            if (created == null)
            {
                throw new ResourceNotFoundException(
                    $"Created student {id} could not be retrieved.");
            }

            _logger.LogInformation(
                "Student {StudentId} created with matric number {MatricNumber}",
                id,
                created.MatricNumber);

            return MapStudentResponse(created);
        }

        public async Task<StudentResponse?> GetStudentByIdAsync(int id, CancellationToken cancellationToken)
        {
            if (id <= 0)
                throw new InvalidResourceIdException("Student ID must be greater than zero.");

            var student = await _repository.GetStudentByIdAsync(
                id, cancellationToken);

            return student == null
                ? null
                : MapStudentResponse(student);
        }

        public async Task<StudentResponse?> GetAdminStudentByIdAsync(int id, CancellationToken cancellationToken)
        {
            ValidateStudentId(id);
            var student = await _repository.GetAdminStudentByIdAsync(id, trackChanges: false, cancellationToken);
            return student is null ? null : MapAdminDetails(student);
        }

        public async Task<StudentResponse> UpdateProfileAsync(
            int id, UpdateStudentProfileRequest request, CancellationToken cancellationToken)
        {
            ValidateStudentId(id);
            var student = await _repository.GetAdminStudentByIdAsync(id, trackChanges: true, cancellationToken)
                ?? throw new ResourceNotFoundException($"Student with ID {id} was not found.");

            var email = request.Email.Trim();
            if (await _repository.EmailInUseAsync(email, student.UserId, cancellationToken))
                throw new DuplicateResourceException("Email is already registered.");

            student.User.FirstName = request.FirstName.Trim();
            student.User.LastName = request.LastName.Trim();
            student.User.Email = email;
            student.User.PhoneNumber = request.PhoneNumber.Trim();
            await _repository.SaveProfileAsync(cancellationToken);
            return MapAdminDetails(student);
        }

        public async Task<StudentResponse> SetAccountStatusAsync(
            int id, bool isActive, int adminUserId, CancellationToken cancellationToken)
        {
            ValidateStudentId(id);
            var changed = await _repository.SetAccountStatusAsync(id, isActive, adminUserId, cancellationToken);
            var student = await _repository.GetAdminStudentByIdAsync(id, trackChanges: false, cancellationToken)
                ?? throw new ResourceNotFoundException($"Student with ID {id} was not found.");

            if (!changed)
                throw new InvalidResourceException(isActive
                    ? "Student account is already active."
                    : "Student account is already inactive.");

            return MapAdminDetails(student);
        }

        private static void ValidateStudentId(int id)
        {
            if (id <= 0)
                throw new InvalidResourceIdException("Student ID must be greater than zero.");
        }

        public async Task<StudentResponse> UpdateStudentAsync(int id, CreateStudentRequest request, CancellationToken cancellationToken)
        {
            if (id <= 0)
                throw new InvalidResourceIdException(
                    "Student ID must be greater than zero.");

            var existing = await _repository.GetStudentByIdAsync(
           id, cancellationToken);

            if (existing == null)
                throw new ResourceNotFoundException(
                    $"Student with ID {id} was not found.");

            if (request.Level < 100 ||
     request.Level > 900 ||
     request.Level % 100 != 0)
            {
                throw new ArgumentException(
                    "Level must be between 100 and 900 and a multiple of 100.");
            }

            existing.Level = request.Level;

            var updatedStudent = await _repository.UpdateStudentAsync(existing, cancellationToken);

            if (updatedStudent == null)
                throw new ResourceNotFoundException(
                    $"Student with ID {id} was not found.");

            return MapStudentResponse(updatedStudent);
        }

        public Task<StudentPaginationResponse> GetStudentsAsync(
            StudentQueryParameters parameters, CancellationToken cancellationToken) =>
            ReadStudentsAsync(parameters, isAdmin: false, cancellationToken);

        public Task<StudentPaginationResponse> GetAdminStudentsAsync(
            StudentQueryParameters parameters, CancellationToken cancellationToken) =>
            ReadStudentsAsync(parameters, isAdmin: true, cancellationToken);

        private async Task<StudentPaginationResponse> ReadStudentsAsync(
            StudentQueryParameters studentQueryParameters, bool isAdmin, CancellationToken cancellationToken)
        {
            if (studentQueryParameters.Page <= 0)
                throw new ArgumentException("Page number must be greater than zero.");

            if (studentQueryParameters.PageSize <= 0 || studentQueryParameters.PageSize > 100)
                throw new ArgumentException("Page size must be greater than 0 and less than or equal to 100.");

            string[] allowedSortFields =
                ["firstname", "lastname", "matricnumber", "level"];

            if (!string.IsNullOrWhiteSpace(studentQueryParameters.SortBy) &&
                !allowedSortFields.Contains(
                    studentQueryParameters.SortBy,
                    StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "SortBy must be firstname, lastname, matricNumber, or level.");
            }


            var (students, totalCount) = isAdmin
                ? await _repository.GetAdminStudentsAsync(studentQueryParameters, cancellationToken)
                : await _repository.GetStudentsAsync(studentQueryParameters, cancellationToken);

            var totalPages = (int)Math.Ceiling((double)totalCount / studentQueryParameters.PageSize);

            return new StudentPaginationResponse
            {
                Page = studentQueryParameters.Page,
                PageSize = studentQueryParameters.PageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                Students = students.Select(student => isAdmin ? MapAdminListItem(student) : MapStudentResponse(student)).ToList()
            };
        }

        private StudentResponse MapAdminListItem(Student student)
        {
            var response = MapStudentResponse(student);
            response.AdmissionYear = student.AdmissionYear;
            response.IsActive = student.User.IsActive;
            return response;
        }

        private StudentResponse MapAdminDetails(Student student)
        {
            var response = MapAdminListItem(student);
            var department = student.Programme.Department;
            response.PhoneNumber = student.User.PhoneNumber;
            response.DepartmentId = department.Id;
            response.DepartmentName = department.Name;
            response.FacultyId = department.FacultyId;
            response.FacultyName = department.Faculty.Name;
            response.DeactivatedAtUtc = student.User.DeactivatedAtUtc;
            return response;
        }

        public StudentResponse MapStudentResponse(Student student)
        {
            // Mapping Student to Student response
            return new StudentResponse
            {
                Id = student.Id,
                UserId = student.UserId,
                MatricNumber = student.MatricNumber,
                Level = student.Level,
                ProgrammeId = student.ProgrammeId,
                ProgrammeName = student.Programme.Name,
                FirstName = student.User.FirstName,
                LastName = student.User.LastName,
                Email = student.User.Email,

            };

        }

     
    }
}
