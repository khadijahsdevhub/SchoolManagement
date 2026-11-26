namespace SchoolManagementASPBackend.Exceptions;

public sealed class DuplicateCurriculumPlacementException(int[] courseIds)
    : DuplicateResourceException($"A placement already exists or was concurrently created for course IDs: {string.Join(", ", courseIds)}.")
{
    public int[] CourseIds { get; } = courseIds;
}
