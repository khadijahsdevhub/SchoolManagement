namespace SchoolManagementASPBackend.Models
{
    public class StudentMatricSequence
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public int ProgrammeId { get; set; }
        public int LastNumber { get; set; }
        public Programme Programme { get; set; } = null!;
    }
}
