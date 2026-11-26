using Microsoft.EntityFrameworkCore;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Data
{
    public class SchoolDbContext : DbContext
    {
        public SchoolDbContext(
            DbContextOptions<SchoolDbContext> options)
            : base(options)
        {
        }

        public DbSet<Student> Students { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Faculty> Faculties { get; set; }
        public DbSet<Programme> Programmes { get; set; }
        public DbSet<Curriculum> Curricula { get; set; }
        public DbSet<CurriculumCourse> CurriculumCourses { get; set; }
        public DbSet<CurriculumStudySlot> CurriculumStudySlots { get; set; }
        public DbSet<AcademicSession> AcademicSessions { get; set; }
        public DbSet<Semester> Semesters { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseOffering> CourseOfferings { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<ClassSession> ClassSessions { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<Result> Results { get; set; }
        public DbSet<ResultAudit> ResultAudits { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }

        public DbSet<StudentMatricSequence> StudentMatricSequences { get; set; }

        public DbSet<TeacherInvitation> TeacherInvitations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(SchoolDbContext).Assembly);
        }
    }
}
