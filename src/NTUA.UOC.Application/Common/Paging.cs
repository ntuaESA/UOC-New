namespace NTUA.UOC.Application.Common;

public static class Paging
{
    public const int DefaultPageSize = 25;
    public const int MaximumPageSize = 100;

    public static int NormalizePage(int page) => Math.Max(1, page);

    public static int NormalizePageSize(int pageSize) => Math.Clamp(pageSize, 1, MaximumPageSize);

    public static string NormalizeSearch(string? search) => (search ?? string.Empty).Trim();
}

