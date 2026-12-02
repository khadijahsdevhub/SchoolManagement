using System.ComponentModel.DataAnnotations;
namespace SchoolManagementASPBackend.DTOs.Students
{
    public class StudentQueryParameters
    {
        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;
        [Range(1, 100)]
        public int PageSize { get; set; } = 10;
        [Range(1, 100)]
        public string? SearchTerm { get; set; } = string.Empty;
        public string? SortBy { get; set; } = "matricNumber";
        public bool SortDescending { get; set; } = false;
    }
}
