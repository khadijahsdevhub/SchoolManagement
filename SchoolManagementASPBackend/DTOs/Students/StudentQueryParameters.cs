using System.ComponentModel.DataAnnotations;
namespace SchoolManagementASPBackend.DTOs.Students
{
    public class StudentQueryParameters
    {
        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;
        [Range(1, 100)]
        public int PageSize { get; set; } = 10;
        [StringLength(100)]
        public string? SearchTerm { get; set; } = string.Empty;
        public string? SortBy { get; set; } = "matricNumber";
        public bool SortDescending { get; set; } = false;
        [Range(1, int.MaxValue)]
        public int? ProgrammeId { get; set; }
        [Range(100, 900)]
        public int? Level { get; set; }
        [Range(2000, 9999)]
        public int? AdmissionYear { get; set; }
        public bool? IsActive { get; set; }
    }
}
