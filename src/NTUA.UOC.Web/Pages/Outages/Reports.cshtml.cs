using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Web.Export;

namespace NTUA.UOC.Web.Pages.Outages;

public sealed class ReportsModel(IUocManagementService management) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateTime From { get; set; } = DateTime.Today.AddMonths(-1);
    [BindProperty(SupportsGet = true)] public DateTime To { get; set; } = DateTime.Today;
    [BindProperty(SupportsGet = true)] public int? DistrictId { get; set; }
    [BindProperty(SupportsGet = true)] public int? FeederId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Location { get; set; }
    public IReadOnlyList<LookupItem> Districts { get; private set; } = [];
    public IReadOnlyList<FeederItem> Feeders { get; private set; } = [];
    public IReadOnlyList<OutageReportItem> Items { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadLookupsAsync(cancellationToken);
        NormalizeFeeder();
        Items = await management.GetOutageReportAsync(From, To, DistrictId, FeederId, Location, cancellationToken);
    }

    public async Task<FileContentResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        var items = await management.GetOutageReportAsync(From, To, DistrictId, FeederId, Location, cancellationToken);
        return File(OutageReportExcelExporter.Detailed(items),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"UOC-Detailed-Outages-{From:yyyyMMdd}-{To:yyyyMMdd}.xlsx");
    }

    private async Task LoadLookupsAsync(CancellationToken cancellationToken)
    {
        Districts = await management.GetOutageDistrictsAsync(cancellationToken);
        Feeders = await management.GetFeedersAsync(null, cancellationToken);
    }

    private void NormalizeFeeder()
    {
        if (FeederId.HasValue && !Feeders.Any(feeder => feeder.Id == FeederId && (!DistrictId.HasValue || feeder.DistrictCode == DistrictId)))
            FeederId = null;
    }
}
