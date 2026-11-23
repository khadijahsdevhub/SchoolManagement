using SchoolManagementASPBackend.DTOs.AcademicSessions;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.AcademicSessions;
using System.Globalization;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.AcademicSessions
{
    public class AcademicSessionService : IAcademicSessionService
    {
        private readonly IAcademicSessionRepository _repository;

        public AcademicSessionService(IAcademicSessionRepository repository)
        {
            _repository = repository;
        }

        public async Task<AcademicSessionResponse> CreateAsync(
            CreateAcademicSessionRequest request)
        {
            var name = request.Name.Trim();

            ValidateAcademicSession(name, request.StartDate, request.EndDate);

            if (await _repository.GetByNameAsync(name) is not null)
            {
                throw new DuplicateResourceException(
                    $"Academic session '{name}' already exists.");
            }

            var academicSession = new AcademicSession
            {
                Name = name,
                StartDate = request.StartDate,
                EndDate = request.EndDate
            };

            var createdSession = await _repository.CreateAsync(academicSession);

            return MapToResponse(createdSession);
        }

        public async Task<AcademicSessionPaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken)
        {
            var (items, count) = await _repository.GetAllAsync(pageQuery, cancellationToken);

            var response = new AcademicSessionPaginationResponse
            {
                AcademicSessions = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<AcademicSessionResponse> GetByIdAsync(int id)
        {
            ValidateId(id);

            var session = await _repository.GetByIdAsync(id);

            if (session is null)
            {
                throw new ResourceNotFoundException(
                    $"Academic session with ID {id} was not found.");
            }

            return MapToResponse(session);
        }

        public async Task<AcademicSessionResponse> UpdateAsync(
            int id,
            UpdateAcademicSessionRequest request)
        {
            ValidateId(id);

            var session = await _repository.GetByIdAsync(id);

            if (session is null)
            {
                throw new ResourceNotFoundException(
                    $"Academic session with ID {id} was not found.");
            }

            var name = request.Name.Trim();

            ValidateAcademicSession(name, request.StartDate, request.EndDate);

            var existingSession = await _repository.GetByNameAsync(name);

            if (existingSession is not null && existingSession.Id != id)
            {
                throw new DuplicateResourceException(
                    $"Academic session '{name}' already exists.");
            }

            session.Name = name;
            session.StartDate = request.StartDate;
            session.EndDate = request.EndDate;

            var updatedSession = await _repository.UpdateAsync(session);

            return MapToResponse(updatedSession);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            var session = await _repository.GetByIdAsync(id);

            if (session is null)
            {
                throw new ResourceNotFoundException(
                    $"Academic session with ID {id} was not found.");
            }

            if (await _repository.HasSemestersAsync(id))
            {
                throw new InvalidOperationException(
                    "This academic session cannot be deleted because it contains semesters.");
            }

            return await _repository.DeleteAsync(session);
        }

        private static void ValidateAcademicSession(
            string name,
            DateTime startDate,
            DateTime endDate)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                name.Length != 9 ||
                name[4] != '/' ||
                !int.TryParse(
                    name[..4],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var startYear) ||
                !int.TryParse(
                    name[5..],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var endYear) ||
                startYear < 1 ||
                endYear != startYear + 1)
            {
                throw new ArgumentException(
                    "Academic session name must use the format YYYY/YYYY, " +
                    "with consecutive years, for example 2026/2027.");
            }

            if (startDate == default ||
                endDate == default ||
                startDate >= endDate)
            {
                throw new ArgumentException(
                    "The academic session start date must precede its end date.");
            }

            if (startDate.Year != startYear || endDate.Year != endYear)
            {
                throw new ArgumentException(
                    "The academic session dates must correspond to the years in its name.");
            }
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "Academic session ID must be greater than zero.");
            }
        }

        private static AcademicSessionResponse MapToResponse(
            AcademicSession session)
        {
            return new AcademicSessionResponse
            {
                Id = session.Id,
                Name = session.Name,
                StartDate = session.StartDate,
                EndDate = session.EndDate
            };
        }
    }
}