using NTUA.UOC.Application.Common;

namespace NTUA.UOC.Application.Outages;

public interface IOutageQueryService
{
    Task<PagedResult<OutageListItem>> SearchAsync(
        int? districtId,
        int? feederId,
        string? location,
        DateTime? startDate,
        DateTime? endDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

