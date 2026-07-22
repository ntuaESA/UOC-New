using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Logbook;

public sealed class IndexModel(IUocManagementService management, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty] public string NewEntry { get; set; } = string.Empty;
    public IReadOnlyList<LogbookItem> Items { get; private set; } = [];
    public string? StatusMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(NewEntry))
        {
            ModelState.AddModelError(nameof(NewEntry), "Logbook entry is required.");
            await LoadAsync(cancellationToken);
            return Page();
        }
        await management.AddLogbookEntryAsync(NewEntry, User.Identity?.Name ?? "development", cancellationToken);
        return RedirectToPage(new { saved = true });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try { Items = await management.GetLogbookAsync(Search, cancellationToken); if (Request.Query.ContainsKey("saved")) StatusMessage = "Logbook entry added."; }
        catch (Exception exception) { logger.LogWarning(exception, "Logbook could not be loaded."); StatusMessage = "Logbook data is unavailable."; }
    }
}
