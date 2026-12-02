using SchoolManagementASPBackend.DTOs.Courses;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.Courses;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.Courses
{
    public class CourseService : ICourseService
    {
        private readonly ICourseRepository _repository;

        public CourseService(ICourseRepository repository)
        {
            _repository = repository;
        }

        public async Task<CourseResponse> CreateAsync(CreateCourseRequest request)
        {
            var name = request.Name.Trim();
            var code = request.Code.Trim().ToUpperInvariant();

            ValidateCourse(name, code, request.CreditUnits);

            if (!await _repository.DepartmentExistsAsync(request.DepartmentId))
            {
                throw new ResourceNotFoundException(
                    $"Department with ID {request.DepartmentId} was not found.");
            }

            if (await _repository.GetByCodeAsync(code) is not null)
            {
                throw new DuplicateResourceException(
                    $"A course with code '{code}' already exists.");
            }

            var course = new Course
            {
                Name = name,
                Code = code,
                CreditUnits = request.CreditUnits,
                DepartmentId = request.DepartmentId,
                
            };

            var createdCourse = await _repository.CreateAsync(course);

            return MapToResponse(createdCourse);
        }

        public async Task<CoursePaginationResponse> GetAllAsync(PageQuery pageQuery, CancellationToken cancellationToken, int[]? departmentIds = null, int? facultyId = null, string? searchTerm = null)
        {
            var (items, count) = await _repository.GetAllAsync(pageQuery, cancellationToken, departmentIds, facultyId, searchTerm);

            var response = new CoursePaginationResponse
            {
                Courses = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }

        public Task<CourseOverviewResponse> GetOverviewAsync(CourseOverviewScope scope, CancellationToken cancellationToken) =>
            _repository.GetOverviewAsync(scope, cancellationToken);

        public async Task<CourseResponse> GetByIdAsync(int id)
        {
            ValidateId(id);

            var course = await _repository.GetByIdAsync(id);

            if (course is null)
            {
                throw new ResourceNotFoundException(
                    $"Course with ID {id} was not found.");
            }

            return MapToResponse(course);
        }

        public async Task<CourseResponse> UpdateAsync(
            int id,
            UpdateCourseRequest request)
        {
            ValidateId(id);

            var course = await _repository.GetByIdAsync(id);

            if (course is null)
            {
                throw new ResourceNotFoundException(
                    $"Course with ID {id} was not found.");
            }

            var name = request.Name.Trim();
            var code = request.Code.Trim().ToUpperInvariant();

            ValidateCourse(name, code, request.CreditUnits);

            if (!await _repository.DepartmentExistsAsync(request.DepartmentId))
            {
                throw new ResourceNotFoundException(
                    $"Department with ID {request.DepartmentId} was not found.");
            }

            var existingCourse = await _repository.GetByCodeAsync(code);

            if (existingCourse is not null && existingCourse.Id != id)
            {
                throw new DuplicateResourceException(
                    $"A course with code '{code}' already exists.");
            }

            course.Name = name;
            course.Code = code;
            course.CreditUnits = request.CreditUnits;
            course.DepartmentId = request.DepartmentId;

            var updatedCourse = await _repository.UpdateAsync(course);

            return MapToResponse(updatedCourse);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            ValidateId(id);

            var course = await _repository.GetByIdAsync(id);

            if (course is null)
            {
                throw new ResourceNotFoundException(
                    $"Course with ID {id} was not found.");
            }

            if (await _repository.HasCourseOfferingsAsync(id))
            {
                throw new InvalidOperationException(
                    "This course cannot be deleted because it has existing course offerings.");
            }

            return await _repository.DeleteAsync(course);
        }

        private static void ValidateCourse(
            string name,
            string code,
            int creditUnits)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            {
                throw new ArgumentException(
                    "Course name is required and must not exceed 100 characters.");
            }

            if (string.IsNullOrWhiteSpace(code) || code.Length > 10)
            {
                throw new ArgumentException(
                    "Course code is required and must not exceed 10 characters.");
            }

            if (creditUnits <= 0)
            {
                throw new ArgumentException(
                    "Credit units must be greater than zero.");
            }
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "Course ID must be greater than zero.");
            }
        }

        private static CourseResponse MapToResponse(Course course)
        {
            return new CourseResponse
            {
                Id = course.Id,
                Name = course.Name,
                Code = course.Code,
                CreditUnits = course.CreditUnits,
                DepartmentId = course.DepartmentId,
                DepartmentName = course.Department.Name,
                FacultyId = course.Department.FacultyId,
                FacultyName = course.Department.Faculty.Name
            };
        }
    }
}
