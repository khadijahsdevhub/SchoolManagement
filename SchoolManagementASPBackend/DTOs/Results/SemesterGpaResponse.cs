using SchoolManagementASPBackend.Paging;

namespace SchoolManagementASPBackend.DTOs.Results
{
    public class SemesterGpaResponse : PageMetadata
    {
        public int SemesterId { get; set; }
        public string SemesterName { get; set; } = null!;

        public int TotalCreditUnits { get; set; }
        public decimal Gpa { get; set; }

        public bool IsComplete { get; set; }

        public List<ResultResponse> Results { get; set; } = new();
    }
}
