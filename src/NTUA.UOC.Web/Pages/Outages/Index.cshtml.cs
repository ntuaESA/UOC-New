using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Common;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Application.Outages;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class IndexModel(IOutageQueryService outages, IUocManagementService management, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? DistrictId { get; set; }
    [BindProperty(SupportsGet = true)] public int? FeederId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Location { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? StartDate { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? EndDate { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    public PagedResult<OutageListItem>? Results { get; private set; }
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public IReadOnlyList<FeederItem> Feeders { get; private set; } = [];
    public string? StatusMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Districts = await management.GetOutageDistrictsAsync(cancellationToken);
            Feeders = await management.GetFeedersAsync(null, cancellationToken);
            Results = await outages.SearchAsync(DistrictId, FeederId, Location, StartDate, EndDate, PageNumber, Paging.DefaultPageSize, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Momentary outages could not be loaded.");
            StatusMessage = "Outage data is unavailable. Verify the approved database configuration.";
        }
    }
}

