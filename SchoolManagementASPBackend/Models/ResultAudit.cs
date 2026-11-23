
namespace SchoolManagementASPBackend.Models
{
    public class ResultAudit
    {
        public int Id { get; set; }

        public int ResultId { get; set; }

        public int ActorUserId { get; set; }

        public string Action { get; set; } = null!;

        public decimal? PreviousScore { get; set; }
        public decimal? NewScore { get; set; }

        public string? PreviousStatus { get; set; }
        public string NewStatus { get; set; } = null!;

        public string? Reason { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public Result Result { get; set; } = null!;
        public User ActorUser { get; set; } = null!;
    }
}
