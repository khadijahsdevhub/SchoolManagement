
using SchoolManagementASPBackend.DTOs.Semesters;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Semesters;
using SchoolManagementASPBackend.Paging;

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

            ValidateSemesterDates(
                request.StartDate,
                request.EndDate,
                request.EnrollmentStartDate,
                request.EnrollmentEndDate);

            var academicSession =
                await _repository.GetAcademicSessionByIdAsync(
                    request.AcademicSessionId);

            if (academicSession is null)
            {
                throw new ResourceNotFoundException(
                    $"Academic session with ID {request.AcademicSessionId} was not found.");
            }

            ValidateAcademicSessionDates(
                request.StartDate,
                request.EndDate,
                academicSession);

            if (await _repository.ExistsByNameAsync(
                request.AcademicSessionId, name))
            {
                throw new DuplicateResourceException(
                    $"Semester '{name}' already exists in this academic session.");
            }

            var semester = new Semester
            {
                Name = name,
                SemesterPosition = request.SemesterPosition ?? DefaultSemesterPosition(name),
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                EnrollmentStartDate = request.EnrollmentStartDate,
                EnrollmentEndDate = request.EnrollmentEndDate,
                AcademicSessionId = request.AcademicSessionId
            };

            var created = await _repository.CreateAsync(semester);

            return MapToResponse(created);
        }

        public async Task<SemesterPaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int? academicSessionId = null)
        {
            var (items, count) = await _repository.GetAllAsync(pageQuery, cancellationToken, academicSessionId);

            var response = new SemesterPaginationResponse
            {
                Semesters = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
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

            ValidateSemesterDates(
                request.StartDate,
                request.EndDate,
                request.EnrollmentStartDate,
                request.EnrollmentEndDate);

            var academicSession =
                await _repository.GetAcademicSessionByIdAsync(
                    request.AcademicSessionId);

            if (academicSession is null)
            {
                throw new ResourceNotFoundException(
                    $"Academic session with ID {request.AcademicSessionId} was not found.");
            }

            ValidateAcademicSessionDates(
                request.StartDate,
                request.EndDate,
                academicSession);

            if (await _repository.ExistsByNameAsync(
                request.AcademicSessionId, name, id))
            {
                throw new DuplicateResourceException(
                    $"Semester '{name}' already exists in this academic session.");
            }

            semester.Name = name;
            if (request.HasSemesterPosition)
                semester.SemesterPosition = request.SemesterPosition;
            semester.StartDate = request.StartDate;
            semester.EndDate = request.EndDate;
            semester.EnrollmentStartDate = request.EnrollmentStartDate;
            semester.EnrollmentEndDate = request.EnrollmentEndDate;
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

        private static int? DefaultSemesterPosition(string name) => name.ToUpperInvariant() switch
        {
            "FIRST SEMESTER" => 1,
            "SECOND SEMESTER" => 2,
            _ => null
        };

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Semester name is required.");
            }

            var normalized = name.Trim();

            if (normalized.Length < 3 || normalized.Length > 50)
            {
                throw new ArgumentException(
                    "Semester name must be between 3 and 50 characters.");
            }

            return normalized;
        }

        private static void ValidateSemesterDates(
            DateTime startDate,
            DateTime endDate,
            DateTime enrollmentStartDate,
            DateTime enrollmentEndDate)
        {
            if (startDate.Kind != DateTimeKind.Utc ||
                endDate.Kind != DateTimeKind.Utc ||
                enrollmentStartDate.Kind != DateTimeKind.Utc ||
                enrollmentEndDate.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException(
                    "All semester dates must be UTC.");
            }

            if (startDate >= endDate)
            {
                throw new ArgumentException(
                    "Semester start date must be before end date.");
            }

            if (enrollmentStartDate >= enrollmentEndDate)
            {
                throw new ArgumentException(
                    "Enrollment start date must be before end date.");
            }

            if (enrollmentEndDate > endDate)
            {
                throw new ArgumentException(
                    "Enrollment cannot close after the semester ends.");
            }
        }

        private static void ValidateAcademicSessionDates(
            DateTime semesterStart,
            DateTime semesterEnd,
            AcademicSession academicSession)
        {
            if (semesterStart < academicSession.StartDate ||
                semesterEnd > academicSession.EndDate)
            {
                throw new ArgumentException(
                    "Semester dates must fall within the academic session dates.");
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

        private static SemesterResponse MapToResponse(
            Semester semester)
        {
            return new SemesterResponse
            {
                Id = semester.Id,
                SemesterPosition = semester.SemesterPosition,
                Name = semester.Name,
                StartDate = semester.StartDate,
                EndDate = semester.EndDate,
                EnrollmentStartDate = semester.EnrollmentStartDate,
                EnrollmentEndDate = semester.EnrollmentEndDate,
                AcademicSessionId = semester.AcademicSessionId,
                AcademicSessionName = semester.AcademicSession.Name
            };
        }
    }
}
