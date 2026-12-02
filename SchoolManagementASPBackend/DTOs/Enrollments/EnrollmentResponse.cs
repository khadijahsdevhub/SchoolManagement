using System.Text.Json.Serialization;

﻿namespace SchoolManagementASPBackend.DTOs.Enrollments
{
    public class EnrollmentResponse
    {
        public int Id { get; set; }

        public int StudentId { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? StudentName { get; set; }
        public string MatricNumber { get; set; } = string.Empty;

        public int CourseOfferingId { get; set; }

        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;

        public int SemesterId { get; set; }
        public string SemesterName { get; set; } = string.Empty;
        public string AcademicSessionName { get; set; } = string.Empty;

        public DateTime EnrollmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
