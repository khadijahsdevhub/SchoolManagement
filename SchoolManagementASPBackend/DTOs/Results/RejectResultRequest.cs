
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Results
{
    public class RejectResultRequest
    {
        [Required]
        [StringLength(500, MinimumLength = 5)]
        public string Reason { get; set; } = null!;
    }
}
