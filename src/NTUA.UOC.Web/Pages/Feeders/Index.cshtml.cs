using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Feeders;

public sealed class IndexModel(IUocManagementService management, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? EditId { get; set; }
    [BindProperty] public FeederEdit Editor { get; set; } = new();
    public IReadOnlyList<FeederItem> Items { get; private set; } = [];
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public string? StatusMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Editor.FeederName) || Editor.DistrictCode <= 0)
        {
            ModelState.AddModelError(string.Empty, "District and feeder name are required.");
            await LoadAsync(cancellationToken);
            return Page();
        }

        var id = await management.SaveFeederAsync(Editor, cancellationToken);
        return RedirectToPage(new { editId = id, saved = true });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            Items = await management.GetFeedersAsync(Search, cancellationToken);
            Districts = await management.GetOutageDistrictsAsync(cancellationToken);
            if (EditId is > 0)
            {
                Editor = await management.GetFeederAsync(EditId.Value, cancellationToken) ?? new FeederEdit();
            }
            if (Request.Query.ContainsKey("saved")) StatusMessage = "Feeder saved.";
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Feeder management could not be loaded.");
            StatusMessage = "Feeder data is unavailable.";
        }
    }
}
