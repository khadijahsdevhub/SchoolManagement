namespace SchoolManagementASPBackend.DTOs.Faculties
{
    public class FacultyPaginationResponse
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public List<FacultyListItemResponse> Faculties { get; set; } = new();
    }
}
