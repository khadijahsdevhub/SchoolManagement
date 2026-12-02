using System.ComponentModel.DataAnnotations;

namespace SchoolManagementASPBackend.DTOs.Programmes
{
    public class UpdateProgrammeRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(10, MinimumLength = 1)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [RegularExpression(
            @"^(Undergraduate|Postgraduate|Doctorate)$",
            ErrorMessage = "StudyType must be Undergraduate, Postgraduate, or Doctorate.")]
        public string StudyType { get; set; } = string.Empty;

        [Required]
        [RegularExpression(
            @"^(B\.Sc\.|M\.Sc\.|Ph\.D\.)$",
            ErrorMessage = "DegreeType must be B.Sc., M.Sc., or Ph.D.")]
        public string DegreeType { get; set; } = string.Empty;

        [Range(1, 10)]
        public int DurationInYears { get; set; }

        [Range(1, int.MaxValue)]
        public int DepartmentId { get; set; }

        [Range(0, int.MaxValue)]
        public int RequiredCreditUnits { get; set; }
    }
}