using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Ocr;

public sealed class IndexModel(IUocManagementService management, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    public IReadOnlyList<OcrInventoryItem> Items { get; private set; } = [];
    public string? StatusMessage { get; private set; }
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try { Items = await management.GetOcrInventoryAsync(Search, cancellationToken); }
        catch(Exception exception) { logger.LogWarning(exception, "OCR inventory could not be loaded."); StatusMessage = "OCR inventory is unavailable."; }
    }
}
