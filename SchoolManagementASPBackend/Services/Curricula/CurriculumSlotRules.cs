using SchoolManagementASPBackend.DTOs.Curricula;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Services.Curricula;

internal static class CurriculumSlotRules
{
    public static bool IsUndergraduate(Programme programme) => programme.StudyType == "Undergraduate";

    public static CurriculumSlot[] UndergraduateSlots(int duration) =>
        duration is >= 4 and <= 6
            ? Enumerable.Range(1, duration)
                .SelectMany(year => new[] { new CurriculumSlot(year * 100, null, 1), new CurriculumSlot(year * 100, null, 2) })
                .ToArray()
            : [];

    public static void ValidateFilter(Programme programme, int? level, int? studyYear)
    {
        if (IsUndergraduate(programme) ? studyYear.HasValue : level.HasValue)
            throw new InvalidResourceException(IsUndergraduate(programme)
                ? "Use level for undergraduate curricula."
                : "Use studyYear for postgraduate and doctorate curricula.");
    }
}
