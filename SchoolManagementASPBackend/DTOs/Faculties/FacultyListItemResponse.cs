namespace SchoolManagementASPBackend.DTOs.Faculties
{
    public class FacultyListItemResponse : FacultyResponse
    {
        public int DepartmentCount { get; set; }
        public int TeacherCount { get; set; }
        public int StudentCount { get; set; }
    }
}
