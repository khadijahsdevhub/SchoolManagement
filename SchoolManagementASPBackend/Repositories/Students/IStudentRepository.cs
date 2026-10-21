using SchoolManagementASPBackend.DTOs.Students;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Repositories.Students
{
    public interface IStudentRepository
    {
        Task<int> CreateStudentAsync(Student student, CancellationToken cancellationToken);

        Task<Student?> GetStudentByIdAsync(int id, CancellationToken cancellationToken);

        Task<Student?> UpdateStudentAsync(Student student, CancellationToken cancellationToken);

        Task<(List<Student> Students, int TotalCount)> GetStudentsAsync(StudentQueryParameters studentQueryParameters, CancellationToken cancellationToken);

        Task<bool> UserExistsAsync(
          int userId,
          CancellationToken cancellationToken);

        Task<bool> ProgrammeExistsAsync(
            int programmeId,
            CancellationToken cancellationToken);

        Task<bool> StudentProfileExistsAsync(
            int userId,
            CancellationToken cancellationToken);
    }
}
