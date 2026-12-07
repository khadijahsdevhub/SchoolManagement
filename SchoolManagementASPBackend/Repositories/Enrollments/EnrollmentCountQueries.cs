using SchoolManagementASPBackend.DTOs.Enrollments;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Enrollments;

internal static class EnrollmentCountQueries
{
    public static IQueryable<EnrollmentOfferingBreakdown> SelectEnrollmentCounts(
        this IQueryable<CourseOffering> offerings)
    {
        var enrolled = EnrollmentStatuses.Enrolled.ToUpperInvariant();
        var dropped = EnrollmentStatuses.Dropped.ToUpperInvariant();
        var completed = EnrollmentStatuses.Completed.ToUpperInvariant();

        return offerings.Select(offering => new EnrollmentOfferingBreakdown
        {
            CourseOfferingId = offering.Id,
            CourseCode = offering.Course.Code,
            CourseName = offering.Course.Name,
            TotalCount = offering.Enrollments.Count,
            EnrolledCount = offering.Enrollments.Count(enrollment => enrollment.Status.ToUpper() == enrolled),
            DroppedCount = offering.Enrollments.Count(enrollment => enrollment.Status.ToUpper() == dropped),
            CompletedCount = offering.Enrollments.Count(enrollment => enrollment.Status.ToUpper() == completed)
        });
    }
}
