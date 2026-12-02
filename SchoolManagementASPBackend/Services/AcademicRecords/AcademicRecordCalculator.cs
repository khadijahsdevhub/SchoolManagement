using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.Services.AcademicRecords
{
    public static class AcademicRecordCalculator
    {
        public static List<Enrollment> GetFinalizedEnrollments(
            Student student)
        {
            return student.Enrollments
                .Where(e =>
                    e.Status == "Completed" &&
                    e.Result != null)
                .ToList();
        }

        public static List<Enrollment> GetLatestAttempts(
            IEnumerable<Enrollment> enrollments)
        {
            return enrollments
                .GroupBy(e => e.CourseOffering.CourseId)
                .Select(g => g
                    .OrderByDescending(e =>
                        e.CourseOffering.Semester.StartDate)
                    .ThenByDescending(e => e.EnrollmentDate)
                    .ThenByDescending(e => e.Id)
                    .First())
                .ToList();
        }

        public static decimal CalculateGPA(
            IEnumerable<Enrollment> enrollments)
        {
            var records = enrollments
                .Where(e => e.Result != null)
                .ToList();

            var attemptedCredits = records.Sum(
                e => e.CourseOffering.Course.CreditUnits);

            if (attemptedCredits == 0)
                return 0m;

            var qualityPoints = records.Sum(e =>
                e.CourseOffering.Course.CreditUnits *
                e.Result!.GradePoint);

            return Math.Round(
                (decimal)qualityPoints / attemptedCredits,
                2,
                MidpointRounding.AwayFromZero);
        }

        public static decimal CalculateCGPA(Student student)
        {
            var finalized = GetFinalizedEnrollments(student);
            var latest = GetLatestAttempts(finalized);

            return CalculateGPA(latest);
        }

        public static int CalculateAttemptedCredits(
            IEnumerable<Enrollment> enrollments)
        {
            return enrollments.Sum(
                e => e.CourseOffering.Course.CreditUnits);
        }

        public static int CalculateEarnedCredits(
            IEnumerable<Enrollment> enrollments)
        {
            return enrollments
                .Where(e =>
                    e.Result != null &&
                    e.Result.GradePoint > 0)
                .Sum(e => e.CourseOffering.Course.CreditUnits);
        }

        public static string DetermineAcademicStanding(
            decimal cgpa,
            bool hasFinalizedResults)
        {
            if (!hasFinalizedResults)
                return "Not Yet Available";

            return cgpa >= 2.00m
                ? "Good Standing"
                : "Academic Probation";
        }
    }
}
