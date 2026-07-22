using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class ReportsModel(IUocManagementService management) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateTime From { get; set; } = DateTime.Today.AddMonths(-1);
    [BindProperty(SupportsGet = true)] public DateTime To { get; set; } = DateTime.Today;
    [BindProperty(SupportsGet = true)] public int? DistrictId { get; set; }
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public IReadOnlyList<OutageReportItem> Items { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Districts = await management.GetOutageDistrictsAsync(cancellationToken);
        Items = await management.GetOutageReportAsync(From, To, DistrictId, cancellationToken);
    }

    public async Task<FileContentResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        var items = await management.GetOutageReportAsync(From, To, DistrictId, cancellationToken);
        static string Csv(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
        var csv = new StringBuilder("Id,EventDateTime,District,Feeder,AlarmType,Phase,Location,Cause,Weather,Comment\r\n");
        foreach (var item in items) csv.AppendLine($"{item.Id},{item.EventDateTime:O},{Csv(item.District)},{Csv(item.Feeder)},{Csv(item.AlarmType)},{Csv(item.PhaseCode)},{Csv(item.Location)},{Csv(item.Cause)},{Csv(item.WeatherCondition)},{Csv(item.Comment)}");
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"UOC-Outages-{From:yyyyMMdd}-{To:yyyyMMdd}.csv");
    }
}
