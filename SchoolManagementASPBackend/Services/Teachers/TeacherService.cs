using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Teachers;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Teachers
{
    public class TeacherService : ITeacherService
    {
        private readonly ITeacherRepository _teacherRepository;

        public TeacherService(ITeacherRepository teacherRepository)
        {
            _teacherRepository = teacherRepository;
        }

        public async Task<TeacherPaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken)
        {
            var (items, count) = await _teacherRepository.GetAllAsync(pageQuery, cancellationToken);

            var response = new TeacherPaginationResponse
            {
                Teachers = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<TeacherResponse> GetByIdAsync(int id)
        {
            ValidateId(id);

            var teacher = await _teacherRepository.GetByIdAsync(id);

            if (teacher == null)
            {
                throw new ResourceNotFoundException(
                    "Teacher not found.");
            }

            return MapToResponse(teacher);
        }

        public async Task<TeacherPaginationResponse>
            GetByDepartmentIdAsync(PageQuery pageQuery, int departmentId, CancellationToken cancellationToken, bool? isActive = null)
        {
            ValidateId(departmentId);

            if (!await _teacherRepository
                .DepartmentExistsAsync(departmentId))
            {
                throw new ResourceNotFoundException(
                    "Department not found.");
            }

            var (items, count) = await _teacherRepository.GetByDepartmentIdAsync(pageQuery, departmentId, cancellationToken, isActive);

            var response = new TeacherPaginationResponse
            {
                Teachers = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public async Task<TeacherResponse> UpdateAsync(
            int id,
            UpdateTeacherRequest request)
        {
            ValidateId(id);
            ArgumentNullException.ThrowIfNull(request);

            if (request.DepartmentId <= 0)
            {
                throw new InvalidResourceIdException(
                    "DepartmentId must be greater than zero.");
            }

            var teacher = await _teacherRepository.GetByIdAsync(id);

            if (teacher == null)
            {
                throw new ResourceNotFoundException(
                    "Teacher not found.");
            }

            if (!teacher.User.IsActive)
            {
                throw new InvalidResourceException(
                    "An inactive teacher cannot be updated.");
            }

            if (!await _teacherRepository
                .DepartmentExistsAsync(request.DepartmentId))
            {
                throw new ResourceNotFoundException(
                    "Department not found.");
            }

            if (teacher.DepartmentId != request.DepartmentId &&
                await _teacherRepository.HasCourseOfferingsAsync(id))
            {
                throw new InvalidResourceException(
                    "Cannot change the teacher's department while course offerings are assigned.");
            }

            teacher.DepartmentId = request.DepartmentId;

            var updated = await _teacherRepository.UpdateAsync(teacher);

            return MapToResponse(updated);
        }

        public async Task<TeacherResponse> DeactivateAsync(
            int id,
            int adminUserId,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);
            ValidateId(adminUserId);

            var teacher = await _teacherRepository.GetByIdAsync(id);

            if (teacher == null)
            {
                throw new ResourceNotFoundException(
                    "Teacher not found.");
            }

            if (!teacher.User.IsActive)
            {
                throw new InvalidResourceException(
                    "Teacher account is already inactive.");
            }

            await _teacherRepository.UpdateAccountStatusAsync(
                id,
                false,
                adminUserId,
                cancellationToken);

            return await GetByIdAsync(id);
        }

        public async Task<TeacherResponse> ReactivateAsync(
            int id,
            int adminUserId,
            CancellationToken cancellationToken = default)
        {
            ValidateId(id);
            ValidateId(adminUserId);

            var teacher = await _teacherRepository.GetByIdAsync(id);

            if (teacher == null)
            {
                throw new ResourceNotFoundException(
                    "Teacher not found.");
            }

            if (teacher.User.IsActive)
            {
                throw new InvalidResourceException(
                    "Teacher account is already active.");
            }

            await _teacherRepository.UpdateAccountStatusAsync(
                id,
                true,
                adminUserId,
                cancellationToken);

            return await GetByIdAsync(id);
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "ID must be greater than zero.");
            }
        }

        private static TeacherResponse MapToResponse(Teacher teacher)
        {
            return new TeacherResponse
            {
                Id = teacher.Id,
                UserId = teacher.UserId,
                FirstName = teacher.User.FirstName,
                LastName = teacher.User.LastName,
                Email = teacher.User.Email,
                DepartmentId = teacher.DepartmentId,
                DepartmentName = teacher.Department.Name,
                IsActive = teacher.User.IsActive,
                DeactivatedAtUtc = teacher.User.DeactivatedAtUtc
            };
        }
    }
}