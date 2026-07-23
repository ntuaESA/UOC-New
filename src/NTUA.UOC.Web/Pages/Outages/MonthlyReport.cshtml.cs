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
    [BindProperty(SupportsGet = true)] public string Sort { get; set; } = "Feeder";
    [BindProperty(SupportsGet = true)] public string Direction { get; set; } = "asc";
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
        NormalizeSort();
        Items = ApplySort(await management.GetMonthlyOutageTotalsAsync(Year, DistrictId, cancellationToken));
        MonthTotals = Enumerable.Range(0, 12).Select(month => Items.Sum(item => item.Months[month])).ToArray();
    }

    public int BarHeight(int operations) => operations == 0 ? 0 : Math.Max(4, (int)Math.Round(operations * 100d / MaximumMonth));
    public string NextDirection(string column) =>
        string.Equals(Sort, column, StringComparison.OrdinalIgnoreCase) && Direction == "asc" ? "desc" : "asc";
    public string SortIndicator(string column) =>
        string.Equals(Sort, column, StringComparison.OrdinalIgnoreCase) ? Direction == "desc" ? "▼" : "▲" : string.Empty;

    public async Task<FileContentResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        NormalizeSort();
        var items = ApplySort(await management.GetMonthlyOutageTotalsAsync(Year, DistrictId, cancellationToken));
        return File(OutageReportExcelExporter.Monthly(items),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"UOC-Monthly-Outage-Totals-{Year}.xlsx");
    }

    private void NormalizeSort()
    {
        Sort = MonthNames
            .Append("Feeder")
            .Append("Total")
            .FirstOrDefault(column => string.Equals(column, Sort, StringComparison.OrdinalIgnoreCase)) ?? "Feeder";
        Direction = string.Equals(Direction, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
    }

    private IReadOnlyList<MonthlyOutageTotal> ApplySort(IEnumerable<MonthlyOutageTotal> items)
    {
        Func<MonthlyOutageTotal, IComparable> keySelector = Sort switch
        {
            "Jan" => item => item.Jan,
            "Feb" => item => item.Feb,
            "Mar" => item => item.Mar,
            "Apr" => item => item.Apr,
            "May" => item => item.May,
            "Jun" => item => item.Jun,
            "Jul" => item => item.Jul,
            "Aug" => item => item.Aug,
            "Sep" => item => item.Sep,
            "Oct" => item => item.Oct,
            "Nov" => item => item.Nov,
            "Dec" => item => item.Dec,
            "Total" => item => item.Total,
            _ => item => item.Feeder
        };

        var sorted = Direction == "desc"
            ? items.OrderByDescending(keySelector)
            : items.OrderBy(keySelector);
        return sorted.ThenBy(item => item.Feeder, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
