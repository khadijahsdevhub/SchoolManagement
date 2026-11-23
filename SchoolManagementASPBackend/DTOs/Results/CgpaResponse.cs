
namespace SchoolManagementASPBackend.DTOs.Results
{
    public class CgpaResponse
    {
        public int StudentId { get; set; }
        public int TotalCreditUnits { get; set; }
        public decimal Cgpa { get; set; }

        public bool IsComplete { get; set; }

        public int PublishedResultCount { get; set; }
    }
}
