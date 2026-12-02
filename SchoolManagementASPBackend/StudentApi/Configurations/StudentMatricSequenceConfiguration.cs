using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolManagementASPBackend.Models;    

namespace SchoolManagementASPBackend.StudentApi.Configurations
{
    public class StudentMatricSequenceConfiguration : IEntityTypeConfiguration<StudentMatricSequence>
    {
        public void Configure(EntityTypeBuilder<StudentMatricSequence> builder)
        {
            builder.HasKey(s => s.Id);

            builder.Property(s => s.Year)
                .IsRequired();

            builder.Property(s => s.ProgrammeId)
                .IsRequired();

            builder.Property(s => s.LastNumber)
                .IsRequired();

            builder.HasIndex(s => new { s.Year, s.ProgrammeId })
                .IsUnique();

            builder.HasOne(s => s.Programme)
                .WithMany()
                .HasForeignKey(s => s.ProgrammeId)
                .OnDelete(DeleteBehavior.Restrict);

        }   
    }
}
