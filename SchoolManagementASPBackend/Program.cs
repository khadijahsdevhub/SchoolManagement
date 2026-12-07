using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SchoolManagementASPBackend.Configuration;
using SchoolManagementASPBackend.Exceptions;
using SchoolManagementASPBackend.Repositories.AcademicRecords;
using SchoolManagementASPBackend.Repositories.AcademicSessions;
using SchoolManagementASPBackend.Repositories.Attendances;
using SchoolManagementASPBackend.Repositories.ClassSessions;
using SchoolManagementASPBackend.Repositories.CourseOfferings;
using SchoolManagementASPBackend.Repositories.Courses;
using SchoolManagementASPBackend.Repositories.Departments;
using SchoolManagementASPBackend.Repositories.Enrollments;
using SchoolManagementASPBackend.Repositories.Overview;
using SchoolManagementASPBackend.Repositories.Faculties;
using SchoolManagementASPBackend.Repositories.Programmes;
using SchoolManagementASPBackend.Repositories.Results;
using SchoolManagementASPBackend.Repositories.Semesters;
using SchoolManagementASPBackend.Repositories.Students;
using SchoolManagementASPBackend.Repositories.Teachers;
using SchoolManagementASPBackend.Repositories.Users;
using SchoolManagementASPBackend.Services.AcademicSessions;
using SchoolManagementASPBackend.Services.Attendances;
using SchoolManagementASPBackend.Services.ClassSessions;
using SchoolManagementASPBackend.Services.CourseOfferings;
using SchoolManagementASPBackend.Services.Courses;
using SchoolManagementASPBackend.Services.Departments;
using SchoolManagementASPBackend.Services.Enrollments;
using SchoolManagementASPBackend.Services.Overview;
using SchoolManagementASPBackend.Services.Faculties;
using SchoolManagementASPBackend.Services.Programmes;
using SchoolManagementASPBackend.Services.Results;
using SchoolManagementASPBackend.Services.Semesters;
using SchoolManagementASPBackend.Services.StudentProgress;
using SchoolManagementASPBackend.Services.Students;
using SchoolManagementASPBackend.Services.Teachers;
using SchoolManagementASPBackend.Services.Teachers.TeachersInvitation;
using SchoolManagementASPBackend.Services.Transcripts;
using SchoolManagementASPBackend.Services.Users;
using SchoolManagementASPBackend.StudentApi.Data;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key),
        "JWT Key must be configured.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer),
        "JWT Issuer must be configured.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Audience),
        "JWT Audience must be configured.")
    .ValidateOnStart();

var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "JWT configuration is missing.");

builder.Services.AddDbContext<SchoolDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SchoolDatabase")));

// Controllers
builder.Services.AddControllers();
builder.Services.AddScoped<IAttendanceRegisterRepository, AttendanceRegisterRepository>();
builder.Services.AddScoped<AttendanceRegisterService>();
builder.Services.AddScoped<IAttendanceSessionSummaryRepository, AttendanceSessionSummaryRepository>();
builder.Services.AddScoped<AttendanceSessionSummaryService>();

// Application services
builder.Services.AddScoped<IPasswordHasher, PasswordHasherService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<PeopleOverviewRepository>();
builder.Services.AddScoped<PeopleOverviewService>();
builder.Services.AddScoped<ITeacherInvitationRepository, TeacherInvitationRepository>();
builder.Services.AddScoped<ITeacherInvitationService, TeacherInvitationService>();
builder.Services.AddScoped<ITeacherRepository, TeacherRepository>();
builder.Services.AddScoped<ITeacherService, TeacherService>();
builder.Services.AddScoped<IFacultyRepository, FacultyRepository>();
builder.Services.AddScoped<IFacultyService, FacultyService>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IProgrammeRepository, ProgrammeRepository>();
builder.Services.AddScoped<IProgrammeService, ProgrammeService>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<SchoolManagementASPBackend.Repositories.Curricula.CurriculumRepository>();
builder.Services.AddScoped<SchoolManagementASPBackend.Services.Curricula.CurriculumService>();
builder.Services.AddScoped<IAcademicSessionRepository, AcademicSessionRepository>();
builder.Services.AddScoped<IAcademicSessionService, AcademicSessionService>();
builder.Services.AddScoped<ISemesterRepository, SemesterRepository>();
builder.Services.AddScoped<ISemesterService, SemesterService>();
builder.Services.AddScoped<CourseOfferingRepository>();
builder.Services.AddScoped<ICourseOfferingRepository>(services => services.GetRequiredService<CourseOfferingRepository>());
builder.Services.AddScoped<ICourseOfferingService, CourseOfferingService>();
builder.Services.AddScoped<CurriculumOfferingService>();
builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IClassSessionRepository, ClassSessionRepository>();
builder.Services.AddScoped<IClassSessionService,ClassSessionService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<IResultRepository, ResultRepository>();
builder.Services.AddScoped<IResultService, ResultService>();
builder.Services.AddScoped<IAcademicRecordRepository, AcademicRecordRepository>();
builder.Services.AddScoped<ITranscriptService, TranscriptService>();
builder.Services.AddScoped<IStudentProgressService, StudentProgressService>();





// Authentication
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.Key)),

            ValidateLifetime = true,

            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userIdClaim = context.Principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(userIdClaim, out var userId)
                    || userId <= 0)
                {
                    context.Fail("Invalid user identity.");
                    return;
                }

                var dbContext = context.HttpContext.RequestServices
                    .GetRequiredService<SchoolDbContext>();

                var isActive = await dbContext.Users
                    .AsNoTracking()
                    .AnyAsync(
                        u => u.Id == userId && u.IsActive,
                        context.HttpContext.RequestAborted);

                if (!isActive)
                {
                    context.Fail("User account is inactive or does not exist.");
                }
            }
        };
    });

// Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanManageStudents", policy =>
    {
        policy.RequireClaim("permission", "students:manage");
    });
});

// Exception handling
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] =
                new List<string>()
        });
});

var app = builder.Build();

// Exception handling middleware
app.UseExceptionHandler();

// Authentication → Authorization
app.UseAuthentication();
app.UseAuthorization();

// Development tools
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

public partial class Program { }
