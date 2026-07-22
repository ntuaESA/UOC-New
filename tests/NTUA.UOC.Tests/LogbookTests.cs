using System.IO.Compression;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Web.Export;
using Xunit;

namespace NTUA.UOC.Tests;

public sealed class LogbookTests
{
    [Fact]
    public void NotificationStatusTracksPendingAndCreatedStates()
    {
        var pending = Item(required: true, number: null);
        var created = Item(required: true, number: "WO-123");

        Assert.Equal("Pending", pending.NotificationStatus);
        Assert.Equal("Created", created.NotificationStatus);
    }

    [Fact]
    public void ExcelExportCreatesAReadableXlsxWorkbook()
    {
        var bytes = LogbookExcelExporter.Create([Item(required: true, number: "WO-123")]);
        using var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);

        Assert.NotNull(archive.GetEntry("xl/workbook.xml"));
        var worksheet = archive.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(worksheet);
        using var reader = new StreamReader(worksheet!.Open());
        var xml = reader.ReadToEnd();
        Assert.Contains("Electric", xml);
        Assert.Contains("WO-123", xml);
    }

    private static LogbookItem Item(bool required, string? number) => new(
        10, "Transformer issue", "test-user", new DateTime(2026, 7, 22, 14, 30, 0), "Electric",
        required, number, number is null ? null : new DateTime(2026, 7, 23));
}
