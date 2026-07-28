using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class EditModel(IUocManagementService management, ILogger<EditModel> logger) : PageModel
{
    private static readonly string[] StandardWeatherConditions =
        ["Rain/no lightning or thunder", "Lightning/Rain", "Snow", "Overcast", "Windy", "Clear"];
    private static readonly string[] StandardOutageCauses =
        ["Weather", "Animal - Other", "Animal - Raptor", "Animal - Crow", "Vandal", "Tree", "No calls", "Unknown", "Blown Arrestor", "Blown Fuse", "Insulator", "Broken Jumper", "Transformer 10-7", "Broken Conductor", "Other"];

    [BindProperty] public OutageEdit Editor { get; set; } = new();
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public IReadOnlyList<LookupItem> AlarmTypes { get; private set; } = [];
    public IReadOnlyList<LookupItem> PhaseCodes { get; private set; } = [];
    public IReadOnlyList<FeederItem> Feeders { get; private set; } = [];
    public IReadOnlyList<string> WeatherConditions => IncludeExisting(StandardWeatherConditions, Editor.WeatherCondition);
    public IReadOnlyList<string> OutageCauses => IncludeExisting(StandardOutageCauses, Editor.CauseOfOutage);
    public string? StatusMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken cancellationToken)
    {
        if (id is > 0)
        {
            Editor = await management.GetOutageAsync(id.Value, cancellationToken) ?? new OutageEdit();
            if (Editor.Id == 0)
            {
                return RedirectToPage("/Outages/Index");
            }
        }
        await LoadLookupsAsync(cancellationToken);
        if (Request.Query.ContainsKey("saved"))
        {
            StatusMessage = "Outage saved.";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadLookupsAsync(cancellationToken);
        Editor.EventDateTime = Editor.EventDateTime.Date;
        if (Editor.DistrictCode <= 0 || Editor.SubStation <= 0 || Editor.AlarmType <= 0)
        {
            ModelState.AddModelError(string.Empty, "District, feeder, and alarm type are required.");
        }
        if (Editor.StartTime is null)
        {
            ModelState.AddModelError("Editor.StartTime", "Start time is required.");
        }

        if (Editor.DistrictCode > 0 && Editor.SubStation > 0 &&
            !Feeders.Any(feeder => feeder.Id == Editor.SubStation && feeder.DistrictCode == Editor.DistrictCode))
        {
            ModelState.AddModelError("Editor.SubStation", "The selected feeder does not belong to the selected district.");
        }

        LookupItem? selectedAlarm = AlarmTypes.FirstOrDefault(alarm => alarm.Id == Editor.AlarmType);
        bool phaseEnabled = selectedAlarm?.Name.Contains("Open", StringComparison.OrdinalIgnoreCase) == true
            && selectedAlarm.Name.Contains("Close", StringComparison.OrdinalIgnoreCase);
        if (!phaseEnabled)
        {
            Editor.PhaseTarget = null;
        }
        else if (Editor.PhaseTarget.HasValue && PhaseCodes.All(phase => phase.Id != Editor.PhaseTarget.Value))
        {
            ModelState.AddModelError("Editor.PhaseTarget", "Select a valid phase code.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            int id = await management.SaveOutageAsync(Editor, User.Identity?.Name ?? "development", cancellationToken);
            return RedirectToPage(new { id, saved = true });
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Outage could not be saved.");
            ModelState.AddModelError(string.Empty, "The outage could not be saved.");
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

    private static IReadOnlyList<string> IncludeExisting(IEnumerable<string> standardValues, string? existingValue)
    {
        return standardValues
            .Append(existingValue ?? string.Empty)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
