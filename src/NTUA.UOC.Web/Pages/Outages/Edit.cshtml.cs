using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class EditModel(IUocManagementService management, ILogger<EditModel> logger) : PageModel
{
    [BindProperty] public OutageEdit Editor { get; set; } = new();
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public IReadOnlyList<LookupItem> AlarmTypes { get; private set; } = [];
    public IReadOnlyList<LookupItem> PhaseCodes { get; private set; } = [];
    public IReadOnlyList<FeederItem> Feeders { get; private set; } = [];
    public string? StatusMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken cancellationToken)
    {
        if (id is > 0)
        {
            Editor = await management.GetOutageAsync(id.Value, cancellationToken) ?? new OutageEdit();
            if (Editor.Id == 0) return RedirectToPage("/Outages/Index");
        }
        await LoadLookupsAsync(cancellationToken);
        if (Request.Query.ContainsKey("saved")) StatusMessage = "Outage saved.";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (Editor.DistrictCode <= 0 || Editor.SubStation <= 0 || Editor.AlarmType <= 0)
        {
            ModelState.AddModelError(string.Empty, "District, feeder, and alarm type are required.");
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }
        try
        {
            var id = await management.SaveOutageAsync(Editor, cancellationToken);
            return RedirectToPage(new { id, saved = true });
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Outage could not be saved.");
            ModelState.AddModelError(string.Empty, "The outage could not be saved.");
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }
    }

    private async Task LoadLookupsAsync(CancellationToken cancellationToken)
    {
        Districts = await management.GetOutageDistrictsAsync(cancellationToken);
        AlarmTypes = await management.GetAlarmTypesAsync(cancellationToken);
        PhaseCodes = await management.GetPhaseCodesAsync(cancellationToken);
        Feeders = await management.GetFeedersAsync(null, cancellationToken);
    }
}
