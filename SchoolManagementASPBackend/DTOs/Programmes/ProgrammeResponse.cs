namespace SchoolManagementASPBackend.DTOs.Programmes
{
    public class ProgrammeResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public string StudyType { get; set; } = string.Empty;

        public string DegreeType { get; set; } = string.Empty;

        public int DurationInYears { get; set; }

        public int DepartmentId { get; set; }

        public string DepartmentName { get; set; } = string.Empty;
        
        public int RequiredCreditUnits { get; set; }
    }
}