using SchoolManagementASPBackend.DTOs.AcademicSessions;
using SchoolManagementASPBackend.DTOs.Semesters;
using SchoolManagementASPBackend.DTOs.Courses;
using SchoolManagementASPBackend.DTOs.CourseOfferings;
using SchoolManagementASPBackend.DTOs.ClassSessions;
using SchoolManagementASPBackend.DTOs.Departments;
using SchoolManagementASPBackend.DTOs.Programmes;
using SchoolManagementASPBackend.DTOs.Teachers;
using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.DTOs.Attendances;
using SchoolManagementASPBackend.DTOs.Results;
using SchoolManagementASPBackend.DTOs.Teachers.TeacherInvitations;

namespace SchoolManagementASPBackend.Paging;

public sealed class AcademicSessionPaginationResponse : PageMetadata
{
    public List<AcademicSessionResponse> AcademicSessions { get; init; } = [];
}

public sealed class SemesterPaginationResponse : PageMetadata
{
    public List<SemesterResponse> Semesters { get; init; } = [];
}

public sealed class CoursePaginationResponse : PageMetadata
{
    public List<CourseResponse> Courses { get; init; } = [];
}

public sealed class CourseOfferingPaginationResponse : PageMetadata
{
    public List<CourseOfferingResponse> CourseOfferings { get; init; } = [];
}

public sealed class ClassSessionPaginationResponse : PageMetadata
{
    public List<ClassSessionResponse> ClassSessions { get; init; } = [];
}

public sealed class DepartmentPaginationResponse : PageMetadata
{
    public List<DepartmentDirectoryItemResponse> Departments { get; init; } = [];
}

public sealed class ProgrammePaginationResponse : PageMetadata
{
    public List<ProgrammeReadResponse> Programmes { get; init; } = [];
}

public sealed class TeacherPaginationResponse : PageMetadata
{
    public List<TeacherResponse> Teachers { get; init; } = [];
}

public sealed class EnrollmentPaginationResponse : PageMetadata
{
    public List<EnrollmentResponse> Enrollments { get; init; } = [];
}

public sealed class AttendancePaginationResponse : PageMetadata
{
    public List<AttendanceResponse> Attendances { get; init; } = [];
}

public sealed class ResultPaginationResponse : PageMetadata
{
    public List<ResultResponse> Results { get; init; } = [];
}

public sealed class TeacherInvitationPaginationResponse : PageMetadata
{
    public List<TeacherInvitationListItemResponse> TeacherInvitations { get; init; } = [];
}

public sealed class WeatherForecastPaginationResponse : PageMetadata
{
    public List<WeatherForecast> WeatherForecasts { get; init; } = [];
}
