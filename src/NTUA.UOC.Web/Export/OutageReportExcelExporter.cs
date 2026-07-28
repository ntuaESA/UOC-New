using System.IO.Compression;
using System.Text;
using System.Xml;
using NTUA.UOC.Application.Operations;

namespace NTUA.UOC.Web.Export;

public static class OutageReportExcelExporter
{
    public static byte[] Detailed(IEnumerable<OutageReportItem> items) => Create(
        "Detailed Outages",
        ["ID", "Incident Date", "Incident Time", "District", "Feeder", "Alarm", "Phase", "Outage", "Location", "Fuse Size", "Cause", "Weather", "User", "Comments"],
        items.Select(item => new[]
        {
            item.Id.ToString(), item.IncidentDateTime.ToString("yyyy-MM-dd"), item.IncidentDateTime.ToString("HH:mm"),
            item.District, item.Feeder, item.AlarmType, item.PhaseCode ?? string.Empty,
            item.LocationAssociated ? "Yes" : "No", item.Location ?? string.Empty, item.FuseSize ?? string.Empty,
            item.Cause ?? "N/A", item.WeatherCondition ?? "N/A", item.EmployeeUser ?? string.Empty, item.Comment ?? string.Empty
        }));

    public static byte[] DistrictTotals(IEnumerable<DistrictOutageTotal> items) => Create(
        "District Totals",
        ["Feeder", "Operations"],
        items.Select(item => new[] { item.Feeder, item.Operations.ToString() }));

    public static byte[] Monthly(IEnumerable<MonthlyOutageTotal> items) => Create(
        "Monthly Totals",
        ["Feeder", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec", "Total"],
        items.Select(item => new[]
        {
            item.Feeder, item.Jan.ToString(), item.Feb.ToString(), item.Mar.ToString(), item.Apr.ToString(),
            item.May.ToString(), item.Jun.ToString(), item.Jul.ToString(), item.Aug.ToString(), item.Sep.ToString(),
            item.Oct.ToString(), item.Nov.ToString(), item.Dec.ToString(), item.Total.ToString()
        }));

    private static byte[] Create(string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(archive, "[Content_Types].xml", ContentTypes);
            WriteText(archive, "_rels/.rels", RootRelationships);
            WriteText(archive, "xl/workbook.xml", Workbook.Replace("{{SHEET}}", Escape(sheetName)));
            WriteText(archive, "xl/_rels/workbook.xml.rels", WorkbookRelationships);
            WriteWorksheet(archive, headers, rows);
        }
        return output.ToArray();
    }

    private static void WriteWorksheet(ZipArchive archive, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        var entry = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest);
        using var stream = entry.Open();
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        writer.WriteStartDocument();
        writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
        writer.WriteStartElement("sheetData");
        WriteRow(writer, 1, headers);
        var rowNumber = 2;
        foreach (var row in rows) WriteRow(writer, rowNumber++, row);
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    private static void WriteRow(XmlWriter writer, int rowNumber, IReadOnlyList<string> values)
    {
        writer.WriteStartElement("row");
        writer.WriteAttributeString("r", rowNumber.ToString());
        for (var index = 0; index < values.Count; index++)
        {
            writer.WriteStartElement("c");
            writer.WriteAttributeString("r", $"{ColumnName(index + 1)}{rowNumber}");
            writer.WriteAttributeString("t", "inlineStr");
            writer.WriteStartElement("is");
            writer.WriteElementString("t", values[index]);
            writer.WriteEndElement();
            writer.WriteEndElement();
        }
        writer.WriteEndElement();
    }

    private static string ColumnName(int number)
    {
        var result = string.Empty;
        while (number > 0) { number--; result = (char)('A' + number % 26) + result; number /= 26; }
        return result;
    }

    private static void WriteText(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Fastest);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string Escape(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private const string ContentTypes = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>""";
    private const string RootRelationships = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""";
    private const string Workbook = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="{{SHEET}}" sheetId="1" r:id="rId1"/></sheets></workbook>""";
    private const string WorkbookRelationships = """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>""";
}
