using SchoolManagementASPBackend.Exceptions;

namespace SchoolManagementASPBackend.DTOs.Overview;

public sealed class OverviewQuery
{
    public int? FacultyId { get; set; }
    public int[] FacultyIds { get; set; } = [];

    public int[] GetFacultyIds(int facultyIdValues, bool hasFacultyIds)
    {
        hasFacultyIds |= FacultyIds.Length > 0;
        if (facultyIdValues > 0 && hasFacultyIds)
            throw new InvalidResourceIdException("Provide either facultyId or facultyIds, not both.");

        if (facultyIdValues > 0)
        {
            if (facultyIdValues > 1)
                throw new InvalidResourceIdException("Provide only one facultyId or use repeated facultyIds.");

            if (FacultyId is not > 0)
                throw new InvalidResourceIdException("Faculty ID must be greater than zero.");

            return [FacultyId.Value];
        }

        if (hasFacultyIds && (FacultyIds.Length == 0 || FacultyIds.Any(id => id <= 0)))
            throw new InvalidResourceIdException("Faculty IDs must be greater than zero.");

        return FacultyIds.Distinct().ToArray();
    }
}
