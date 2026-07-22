using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Web.Export;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class MonthlyReportModel(IUocManagementService management) : PageModel
{
    public static readonly string[] MonthNames = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    [BindProperty(SupportsGet = true)] public int Year { get; set; } = DateTime.Today.Year;
    [BindProperty(SupportsGet = true)] public int? DistrictId { get; set; }
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public IReadOnlyList<int> Years { get; private set; } = [];
    public IReadOnlyList<MonthlyOutageTotal> Items { get; private set; } = [];
    public IReadOnlyList<int> MonthTotals { get; private set; } = [];
    public int TotalOperations => Items.Sum(item => item.Total);
    public int MaximumMonth => Math.Max(1, MonthTotals.Count == 0 ? 0 : MonthTotals.Max());

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Districts = await management.GetOutageDistrictsAsync(cancellationToken);
        Years = await management.GetOutageReportYearsAsync(cancellationToken);
        if (!Years.Contains(Year) && Years.Count > 0) Year = Years[0];
        Items = await management.GetMonthlyOutageTotalsAsync(Year, DistrictId, cancellationToken);
        MonthTotals = Enumerable.Range(0, 12).Select(month => Items.Sum(item => item.Months[month])).ToArray();
    }

    public int BarHeight(int operations) => operations == 0 ? 0 : Math.Max(4, (int)Math.Round(operations * 100d / MaximumMonth));

    public async Task<FileContentResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        var items = await management.GetMonthlyOutageTotalsAsync(Year, DistrictId, cancellationToken);
        return File(OutageReportExcelExporter.Monthly(items),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"UOC-Monthly-Outage-Totals-{Year}.xlsx");
    }
}
