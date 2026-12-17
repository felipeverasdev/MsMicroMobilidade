namespace MicroMob.Core.Models;

public record PaginationResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount)
{
    public int Page { get; init; } = Page < PaginationRequest.DefaultPage ? PaginationRequest.DefaultPage : Page;
    public int PageSize { get; init; } = PageSize < 1 ? PaginationRequest.DefaultPageSize : Math.Min(PageSize, PaginationRequest.MaxPageSize);
    public int TotalCount { get; init; } = TotalCount < 0 ? 0 : TotalCount;
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1 && TotalPages > 0;
    public bool HasNext => Page < TotalPages;
}
