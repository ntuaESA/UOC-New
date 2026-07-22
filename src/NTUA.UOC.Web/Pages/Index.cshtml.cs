using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages;

public sealed class IndexModel(IDashboardService dashboard, ILogger<IndexModel> logger) : PageModel
{
    public DashboardSnapshot? Snapshot { get; private set; }
    public string? StatusMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Snapshot = await dashboard.GetSnapshotAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The UOC dashboard data could not be loaded.");
            StatusMessage = "Live operational data is unavailable. Verify the approved database configuration.";
        }
    }
}

