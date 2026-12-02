namespace SchoolManagementASPBackend.Models
{
    public class Programme
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string StudyType { get; set; } = string.Empty; // e.g., Undergraduate, Postgraduate, Doctorate
        public string DegreeType { get; set; } = string.Empty; // e.g., 	B.Sc., M.Sc., Ph.D.
        public string Code { get; set; }
        public int DurationInYears { get; set; }
        public int DepartmentId { get; set; }

        //Graduation Requirements
        public int RequiredCreditUnits { get; set; }

        public Department Department { get; set; }

        public ICollection<Student> Students { get; set; }
    }
}
