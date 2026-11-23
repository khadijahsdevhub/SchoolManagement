using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.AcademicRecords
{
    public interface IAcademicRecordRepository
    {
        Task<Student?> GetStudentWithAcademicRecordsAsync(
            int studentId,
            CancellationToken cancellationToken);

        Task<int?> GetStudentIdByUserIdAsync(
            int userId,
            CancellationToken cancellationToken);
    }
}
