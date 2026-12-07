using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;

namespace SchoolManagementASPBackend.StudentApi.Configurations;

public sealed class EnrollmentEligibilityPeriodConfiguration : IEntityTypeConfiguration<EnrollmentEligibilityPeriod>
{
    public void Configure(EntityTypeBuilder<EnrollmentEligibilityPeriod> builder)
    {
        builder.ToTable("EnrollmentEligibilityPeriods");
        builder.HasIndex(period => new { period.CourseOfferingId, period.EffectiveFromUtc, period.EffectiveToUtc });
        builder.HasIndex(period => new { period.CourseOfferingId, period.StudentId })
            .IsUnique().HasFilter("[EffectiveToUtc] IS NULL");
    }
}

public sealed class AttendanceRosterCutoverConfiguration : IEntityTypeConfiguration<AttendanceRosterCutover>
{
    public void Configure(EntityTypeBuilder<AttendanceRosterCutover> builder)
    {
        builder.ToTable("AttendanceRosterCutovers");
        builder.Property(cutover => cutover.Id).ValueGeneratedNever();
    }
}

public sealed class SessionAttendanceRosterConfiguration : IEntityTypeConfiguration<SessionAttendanceRoster>
{
    public void Configure(EntityTypeBuilder<SessionAttendanceRoster> builder)
    {
        builder.ToTable("SessionAttendanceRosters");
        builder.HasKey(roster => roster.ClassSessionId);
        builder.HasOne<ClassSession>().WithOne().HasForeignKey<SessionAttendanceRoster>(roster => roster.ClassSessionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(roster => roster.Members).WithOne().HasForeignKey(member => member.ClassSessionId);
    }
}

public sealed class SessionAttendanceMemberConfiguration : IEntityTypeConfiguration<SessionAttendanceMember>
{
    public void Configure(EntityTypeBuilder<SessionAttendanceMember> builder)
    {
        builder.ToTable("SessionAttendanceMembers");
        builder.HasKey(member => new { member.ClassSessionId, member.StudentId });
        builder.HasOne<Student>().WithMany().HasForeignKey(member => member.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttendanceSaveReceiptConfiguration : IEntityTypeConfiguration<AttendanceSaveReceipt>
{
    public void Configure(EntityTypeBuilder<AttendanceSaveReceipt> builder)
    {
        builder.ToTable("AttendanceSaveReceipts");
        builder.HasKey(receipt => new { receipt.ClassSessionId, receipt.UserId, receipt.Key });
        builder.Property(receipt => receipt.Key).HasMaxLength(128).UseCollation("Latin1_General_100_BIN2");
        builder.Property(receipt => receipt.PayloadHash).HasMaxLength(64);
        builder.HasOne<ClassSession>().WithMany().HasForeignKey(receipt => receipt.ClassSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
