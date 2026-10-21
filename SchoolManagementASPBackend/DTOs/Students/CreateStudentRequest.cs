using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Students
{
    public class CreateStudentRequest
    {

        [Range(1, int.MaxValue)]
        public int UserId { get; set; }


        [Range(1, int.MaxValue)]
        public int ProgrammeId { get; set; }

        [Range(2000, 9999)]
        public int AdmissionYear { get; set; }

        [Range(100, 900)]
        public int Level { get; set; }
    }
}
