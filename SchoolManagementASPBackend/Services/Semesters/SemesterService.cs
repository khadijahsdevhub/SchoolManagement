
using SchoolManagementASPBackend.DTOs.Semesters;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Semesters;

namespace SchoolManagementASPBackend.Services.Semesters
{
    public class SemesterService : ISemesterService
    {
        private readonly ISemesterRepository _repository;

        public SemesterService(ISemesterRepository repository)
        {
            _repository = repository;
        }

        public async Task<SemesterResponse> CreateAsync(
            CreateSemesterRequest request)
        {
            var name = NormalizeName(request.Name);
            ValidateDates(request.StartDate, request.EndDate);

            if (!await _repository.AcademicSessionExistsAsync(
                    request.AcademicSessionId))
            {
                throw new ResourceNotFoundException(
                    $"Academic session with ID {request.AcademicSessionId} was not found.");
            }

            if (await _repository.ExistsByNameAsync(
                    request.AcademicSessionId, name))
            {
                throw new DuplicateResourceException(
                    $"Semester '{name}' already exists in this academic session.");
            }

            var semester = new Semester
            {
                Name = name,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                AcademicSessionId = request.AcademicSessionId
            };

            var created = await _repository.CreateAsync(semester);
            return MapToResponse(created);
        }

        public async Task<List<SemesterResponse>> GetAllAsync()
        {
            var semesters = await _repository.GetAllAsync();
            return semesters.Select(MapToResponse).ToList();
        }

        public async Task<SemesterResponse> GetByIdAsync(int id)
        {
            ValidateId(id);

            var semester = await _repository.GetByIdAsync(id);

            if (semester is null)
            {
                throw new ResourceNotFoundException(
                    $"Semester with ID {id} was not found.");
            }

            return MapToResponse(semester);
        }

        public async Task<SemesterResponse> UpdateAsync(
            int id,
            UpdateSemesterRequest request)
        {
            ValidateId(id);

            var semester = await _repository.GetByIdAsync(id);

            if (semester is null)
            {
                throw new ResourceNotFoundException(
                    $"Semester with ID {id} was not found.");
            }

            var name = NormalizeName(request.Name);
            ValidateDates(request.StartDate, request.EndDate);

            if (!await _repository.AcademicSessionExistsAsync(
                    request.AcademicSessionId))
            {
                throw new ResourceNotFoundException(
                    $"Academic session with ID {request.AcademicSessionId} was not found.");
            }

            if (await _repository.ExistsByNameAsync(
                    request.AcademicSessionId, name, id))
            {
                throw new DuplicateResourceException(
                    $"Semester '{name}' already exists in this academic session.");
            }

            semester.Name = name;
            semester.StartDate = request.StartDate;
            semester.EndDate = request.EndDate;
            semester.AcademicSessionId = request.AcademicSessionId;

            var updated = await _repository.UpdateAsync(semester);
            return MapToResponse(updated);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            var semester = await _repository.GetByIdAsync(id);

            if (semester is null)
            {
                throw new ResourceNotFoundException(
                    $"Semester with ID {id} was not found.");
            }

            if (await _repository.HasCourseOfferingsAsync(id))
            {
                throw new InvalidOperationException(
                    "This semester cannot be deleted because it has course offerings.");
            }

            return await _repository.DeleteAsync(semester);
        }

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Semester name is required.");
            }

            var normalized = name.Trim();

            if (normalized.Length < 3 || normalized.Length > 50)
            {
                throw new ArgumentException(
                    "Semester name must be between 3 and 50 characters.");
            }

            return normalized;
        }

        private static void ValidateDates(DateTime startDate, DateTime endDate)
        {
            if (startDate == default || endDate == default)
            {
                throw new ArgumentException(
                    "Semester start date and end date are required.");
            }

            if (startDate >= endDate)
            {
                throw new ArgumentException(
                    "Semester start date must be earlier than its end date.");
            }
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "Semester ID must be greater than zero.");
            }
        }

        private static SemesterResponse MapToResponse(Semester semester)
        {
            return new SemesterResponse
            {
                Id = semester.Id,
                Name = semester.Name,
                StartDate = semester.StartDate,
                EndDate = semester.EndDate,
                AcademicSessionId = semester.AcademicSessionId,
                AcademicSessionName = semester.AcademicSession.Name
            };
        }
    }
}
