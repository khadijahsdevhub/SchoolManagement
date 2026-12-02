using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Teachers
{
    public class UpdateTeacherRequest
    {
        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }
    }
}
