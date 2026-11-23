using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;
using SchoolManagementASPBackend.Repositories.CourseOfferings;
using SchoolManagementASPBackend.Repositories.Courses;
using SchoolManagementASPBackend.Repositories.Semesters;
using SchoolManagementASPBackend.Repositories.Teachers;
using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.Services.CourseOfferings
{
    public class CourseOfferingService :ICourseOfferingService
    {
        private readonly ICourseOfferingRepository _courseOfferingRepository;
        private readonly ICourseRepository _courseRepository;
        private readonly ITeacherRepository _teacherRepository;
        private readonly ISemesterRepository _semesterRepository;

        public CourseOfferingService(ICourseOfferingRepository courseOfferingRepository, ICourseRepository courseRepository, ITeacherRepository teacherRepository, ISemesterRepository semesterRepository)
        {
            _courseOfferingRepository = courseOfferingRepository;
            _courseRepository = courseRepository;
            _teacherRepository = teacherRepository;
            _semesterRepository = semesterRepository;
        }
        public async Task<CourseOfferingPaginationResponse> GetAllCourseOfferingsAsync(PageQuery pageQuery, CancellationToken cancellationToken = default)
        {

            var (items, count) = await _courseOfferingRepository.GetAllCourseOfferingsAsync(pageQuery, cancellationToken);

            var response = new CourseOfferingPaginationResponse
            {
                CourseOfferings = items.Select(MapToResponse).ToList()
            };
            response.SetPage(pageQuery, count);
            return response;
        }
        public async Task<CourseOfferingResponse> GetCourseOfferingByIdAsync(int id, CancellationToken cancellationToken)
        {
            ValidateId(id);

            var courseOffering = await _courseOfferingRepository.GetCourseOfferingByIdAsync(id, cancellationToken);

            if (courseOffering == null) 
            {
                throw new ResourceNotFoundException("Course offering not found.");
            }
            return MapToResponse(courseOffering);
        }


        public async Task<CourseOfferingResponse> CreateCourseOfferingAsync(
          CourseOfferingRequest request,
          CancellationToken cancellationToken = default)
        {
            ValidateRequest(request);

            await ValidateReferencesAsync(request);

            var duplicateExists =
                await _courseOfferingRepository
                    .ExistsForCourseAndSemesterAsync(
                        request.CourseId,
                        request.SemesterId,
                        null,
                        cancellationToken);

            if (duplicateExists)
            {
                throw new DuplicateResourceException(
                    "A course offering for the specified course and semester already exists.");
            }

            var courseOffering = new CourseOffering
            {
                CourseId = request.CourseId,
                TeacherId = request.TeacherId,
                SemesterId = request.SemesterId
            };

            var created =
                await _courseOfferingRepository
                    .CreateCourseOfferingAsync(
                        courseOffering,
                        cancellationToken);

            return MapToResponse(created);
        }


        public async Task<CourseOfferingResponse> UpdateCourseOfferingAsync(int id, CourseOfferingRequest request, CancellationToken cancellationToken)
        {
            ValidateId(id);
            ValidateRequest(request);

            var existing = await _courseOfferingRepository.GetCourseOfferingByIdAsync(id, cancellationToken);

            if (existing == null)
            {
                throw new ResourceNotFoundException("Course offering not found.");
            }

            await ValidateReferencesAsync(request);

            var duplicateExists =
                await _courseOfferingRepository
                    .ExistsForCourseAndSemesterAsync(
                        request.CourseId,
                        request.SemesterId,
                        id,
                        cancellationToken);

            if (duplicateExists)
            {
                throw new DuplicateResourceException(
                    "A course offering for the specified course and semester already exists.");
            }

            var updatedCourseOffering = new CourseOffering
            {
                Id = id,
                CourseId = request.CourseId,
                TeacherId = request.TeacherId,
                SemesterId = request.SemesterId
            };

             await _courseOfferingRepository.UpdateCourseOfferingAsync(id, updatedCourseOffering, cancellationToken);

            // Retrieve the updated entity with its related navigation properties.
            var updated =
                await _courseOfferingRepository
                    .GetCourseOfferingByIdAsync(id, cancellationToken);

            if (updated == null)
            {
                throw new ResourceNotFoundException(
                    "Course offering not found after updating.");
            }

            return MapToResponse(updated);
        }

        public async Task DeleteCourseOfferingAsync(int id, CancellationToken cancellationToken)
        {

            ValidateId(id);

            var existing = await _courseOfferingRepository.GetCourseOfferingByIdAsync(id, cancellationToken);

            if (existing == null)
            {
                throw new ResourceNotFoundException("Course offering not found.");
            }

            await _courseOfferingRepository.DeleteCourseOfferingAsync(id, cancellationToken);
        }
        public async Task<bool> ExistsForCourseAndSemesterAsync(int courseId, int semesterId, int? excludeId, CancellationToken cancellationToken)
        {
            return await _courseOfferingRepository.ExistsForCourseAndSemesterAsync(courseId, semesterId, excludeId, cancellationToken);
        }

        private static void ValidateId(int id)
        {
            if (id <= 0)
            {
                throw new InvalidResourceIdException(
                    "Course offering ID must be greater than zero.");
            }
        }


        private async Task ValidateReferencesAsync(
    CourseOfferingRequest request)
        {
            var course = await _courseRepository.GetByIdAsync(
                request.CourseId);

            if (course is null)
            {
                throw new ResourceNotFoundException(
                    "The specified course was not found.");
            }

            var teacher = await _teacherRepository.GetByIdAsync(
                request.TeacherId);

            if (teacher is null)
            {
                throw new ResourceNotFoundException(
                    "The specified teacher was not found.");
            }

            // Prevent assigning inactive teachers.
            if (!teacher.User.IsActive)
            {
                throw new InvalidResourceException(
                    "An inactive teacher cannot be assigned to a course offering.");
            }

            var semester = await _semesterRepository.GetByIdAsync(
                request.SemesterId);

            if (semester is null)
            {
                throw new ResourceNotFoundException(
                    "The specified semester was not found.");
            }

            // Teacher and course must belong to the same department.
            if (course.DepartmentId != teacher.DepartmentId)
            {
                throw new InvalidResourceException(
                    "The selected teacher must belong to the same department as the course.");
            }
        }

        private static void ValidateRequest(CourseOfferingRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.CourseId <= 0)
            {
                throw new InvalidResourceIdException(
                    "CourseId must be a positive integer.");
            }

            if (request.TeacherId <= 0)
            {
                throw new InvalidResourceIdException(
                    "TeacherId must be a positive integer.");
            }

            if (request.SemesterId <= 0)
            {
                throw new InvalidResourceIdException(
                    "SemesterId must be a positive integer.");
            }
        }



        private CourseOfferingResponse MapToResponse(CourseOffering courseOffering)
        {
            return new CourseOfferingResponse
            {

                Id = courseOffering.Id,
                CourseId = courseOffering.CourseId,
                CourseName = courseOffering.Course.Name,
                TeacherId = courseOffering.TeacherId,
                TeacherName = $"{courseOffering.Teacher.User.FirstName} {courseOffering.Teacher.User.LastName}",
                SemesterId = courseOffering.SemesterId,
                SemesterName = courseOffering.Semester.Name,
            
            };
        }
    }
}
