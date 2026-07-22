using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Administration;

public sealed class IndexModel(IUocManagementService management, ILogger<IndexModel> logger) : PageModel
{
    public IReadOnlyList<AuditItem> AuditItems { get; private set; } = [];
    public string? StatusMessage { get; private set; }
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try { AuditItems = await management.GetAuditAsync(cancellationToken); }
        catch(Exception exception) { logger.LogWarning(exception, "Audit data could not be loaded."); StatusMessage = "Audit data is unavailable."; }
    }
}
