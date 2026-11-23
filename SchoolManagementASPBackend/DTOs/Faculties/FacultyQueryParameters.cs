using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Faculties
{
    public class FacultyQueryParameters
    {
        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 100)]
        public int PageSize { get; set; } = 10;

        public string? SortBy { get; set; } = "name";
        public bool SortDescending { get; set; }
    }
}
