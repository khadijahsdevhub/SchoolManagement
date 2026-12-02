
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Results
{
    public class RecordResultRequest
    {
        [Range(1, int.MaxValue)]
        public int EnrollmentId { get; set; }

        [Range(typeof(decimal), "0", "100")]
        public decimal Score { get; set; }
    }
}
