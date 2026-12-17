namespace MicroMob.Core.Models;

public record PaginationRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    private readonly int _page = DefaultPage;
    private readonly int _pageSize = DefaultPageSize;

    public PaginationRequest()
    {
    }

    public PaginationRequest(int page, int pageSize)
    {
        Page = page;
        PageSize = pageSize;
    }

    public int Page
    {
        get => _page;
        init => _page = value < DefaultPage ? DefaultPage : value;
    }

    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = value < 1 ? DefaultPageSize : Math.Min(value, MaxPageSize);
    }

    public int Skip => (Page - 1) * PageSize;
}

public record PaginationResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount)
{
    public int Page { get; init; } = Page < PaginationRequest.DefaultPage ? PaginationRequest.DefaultPage : Page;
    public int PageSize { get; init; } = PageSize < 1 ? PaginationRequest.DefaultPageSize : Math.Min(PageSize, PaginationRequest.MaxPageSize);
    public int TotalCount { get; init; } = TotalCount < 0 ? 0 : TotalCount;
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1 && TotalPages > 0;
    public bool HasNext => Page < TotalPages;
}
