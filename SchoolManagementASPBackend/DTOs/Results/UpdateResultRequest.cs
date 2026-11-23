
using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Results
{
    public class UpdateResultRequest
    {
        [Range(typeof(decimal), "0", "100")]
        public decimal Score { get; set; }
    }
}
