using SchoolManagementASPBackend.Exceptions;

namespace SchoolManagementASPBackend.DTOs.Programmes;

public sealed class ProgrammeDepartmentQuery
{
    public int? DepartmentId { get; set; }
    public int[] DepartmentIds { get; set; } = [];

    public int[] GetDepartmentIds(int singularValues, bool hasPlural)
    {
        hasPlural |= DepartmentIds.Length > 0;
        if (singularValues > 0 && hasPlural)
            throw new InvalidResourceIdException("Provide either departmentId or departmentIds.");

        if (singularValues > 1)
            throw new InvalidResourceIdException("Provide only one departmentId or use repeated departmentIds.");

        if (singularValues == 1)
            return DepartmentId is > 0
                ? [DepartmentId.Value]
                : throw new InvalidResourceIdException("Department ID must be greater than zero.");

        if (hasPlural && (DepartmentIds.Length == 0 || DepartmentIds.Any(id => id <= 0)))
            throw new InvalidResourceIdException("Department IDs must be greater than zero.");

        return DepartmentIds.Distinct().ToArray();
    }
}
