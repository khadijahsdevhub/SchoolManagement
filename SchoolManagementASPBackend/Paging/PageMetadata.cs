namespace SchoolManagementASPBackend.Paging;

public class PageMetadata
{
    public int Page { get; private set; } = 1;
    public int PageSize { get; private set; } = 10;
    public int TotalCount { get; private set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

    internal void SetPage(PageQuery query, int count)
    {
        Page = query.Page;
        PageSize = query.PageSize;
        TotalCount = count;
    }
}
