namespace SchoolManagementASPBackend.Services.Results
{
    public static class GradeCalculator
    {
        public static (string Grade, int GradePoint)
            Calculate(decimal score)
        {
            if (score < 0 || score > 100)
            {
                throw new ArgumentException(
                    "Score must be between 0 and 100.");
            }

            return score switch
            {
                >= 70 => ("A", 5),
                >= 60 => ("B", 4),
                >= 50 => ("C", 3),
                >= 45 => ("D", 2),
                >= 40 => ("E", 1),
                _ => ("F", 0)
            };
        }
    }
}
