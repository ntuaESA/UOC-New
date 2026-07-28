using System.IO.Compression;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Web.Export;
using Xunit;

namespace NTUA.UOC.Tests;

public sealed class OutageReportTests
{
    [Fact]
    public void IncidentDateUsesLegacyStartTimeWhenAvailable()
    {
        var item = DetailedItem();
        Assert.Equal(new DateTime(2026, 7, 22, 14, 30, 0), item.IncidentDateTime);
    }

    [Fact]
    public void DetailedExportCreatesAnExcelWorkbook()
    {
        var bytes = OutageReportExcelExporter.Detailed([DetailedItem()]);
        using var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var worksheet = archive.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(worksheet);
        using var reader = new StreamReader(worksheet!.Open());
        var xml = reader.ReadToEnd();
        Assert.Contains("63-EK - Naschitti", xml);
        Assert.Contains("Open/Close", xml);
    }

    private static OutageReportItem DetailedItem() => new(
        1, new DateTime(2026, 7, 22), new TimeSpan(14, 30, 0), "Eastern", "63-EK - Naschitti",
        "Open/Close", "A", true, "123456", "8A", "Fuse", "Clear", "NTUA\\tester", "Test event");
}
