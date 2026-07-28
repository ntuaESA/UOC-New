using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Web.Export;

namespace NTUA.UOC.Web.Pages.Logbook;

public sealed class IndexModel(IUocManagementService management, ILogger<IndexModel> logger) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? StartDate { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? EndDate { get; set; }
    public IReadOnlyList<LogbookItem> Items { get; private set; } = [];
    public string? StatusMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Items = await management.GetLogbookAsync(Search, StartDate, EndDate, cancellationToken);
            if (Request.Query.ContainsKey("saved")) StatusMessage = "Logbook entry saved.";
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Logbook could not be loaded.");
            StatusMessage = "Logbook data is unavailable.";
        }
    }

    public async Task<FileContentResult> OnGetExcelAsync(CancellationToken cancellationToken)
    {
        var entries = await management.GetLogbookAsync(Search, StartDate, EndDate, cancellationToken);
        var workbook = LogbookExcelExporter.Create(entries);
        return File(workbook, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"UOC-Logbook-{DateTime.Today:yyyy-MM-dd}.xlsx");
    }
}
