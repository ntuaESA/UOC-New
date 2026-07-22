using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Common;
using NTUA.UOC.Application.Outages;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class IndexModel(IOutageQueryService outages, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    public PagedResult<OutageListItem>? Results { get; private set; }
    public string? StatusMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Results = await outages.SearchAsync(Search, PageNumber, Paging.DefaultPageSize, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Momentary outages could not be loaded.");
            StatusMessage = "Outage data is unavailable. Verify the approved database configuration.";
        }
    }
}

