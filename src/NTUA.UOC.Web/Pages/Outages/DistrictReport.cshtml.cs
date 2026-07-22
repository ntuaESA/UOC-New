using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Web.Export;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class DistrictReportModel(IUocManagementService management) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateTime From { get; set; } = new(DateTime.Today.Year, 1, 1);
    [BindProperty(SupportsGet = true)] public DateTime To { get; set; } = DateTime.Today;
    [BindProperty(SupportsGet = true)] public int? DistrictId { get; set; }
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public IReadOnlyList<DistrictOutageTotal> Items { get; private set; } = [];
    public int TotalOperations => Items.Sum(item => item.Operations);
    public int MaximumOperations => Math.Max(1, Items.Count == 0 ? 0 : Items.Max(item => item.Operations));

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Districts = await management.GetOutageDistrictsAsync(cancellationToken);
        Items = await management.GetDistrictOutageTotalsAsync(From, To, DistrictId, cancellationToken);
    }

    public int BarWidth(int operations) => (int)Math.Round(operations * 100d / MaximumOperations);

    public async Task<FileContentResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        var items = await management.GetDistrictOutageTotalsAsync(From, To, DistrictId, cancellationToken);
        return File(OutageReportExcelExporter.DistrictTotals(items),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"UOC-District-Outage-Totals-{From:yyyyMMdd}-{To:yyyyMMdd}.xlsx");
    }
}
