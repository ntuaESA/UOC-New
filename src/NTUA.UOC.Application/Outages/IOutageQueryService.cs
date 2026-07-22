using NTUA.UOC.Application.Common;

namespace NTUA.UOC.Application.Outages;

public interface IOutageQueryService
{
    Task<PagedResult<OutageListItem>> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

