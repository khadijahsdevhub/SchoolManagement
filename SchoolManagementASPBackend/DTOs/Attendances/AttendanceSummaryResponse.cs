namespace SchoolManagementASPBackend.DTOs.Attendances
{
    public class AttendanceSummaryResponse
    {
        public int StudentId { get; set; }
        public int CourseOfferingId { get; set; }

        public int TotalSessions { get; set; }
        public int Present { get; set; }
        public int Absent { get; set; }
        public int Late { get; set; }
        public int Unmarked { get; set; }

        public decimal AttendancePercentage { get; set; }
    }
}