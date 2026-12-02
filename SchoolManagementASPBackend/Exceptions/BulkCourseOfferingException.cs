namespace SchoolManagementASPBackend.Exceptions;

public sealed class BulkCourseOfferingException(int statusCode, string message, int[] courseIds) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public int[] CourseIds { get; } = courseIds;
}
