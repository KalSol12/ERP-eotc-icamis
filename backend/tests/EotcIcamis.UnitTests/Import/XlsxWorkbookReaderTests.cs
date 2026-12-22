using System.IO.Compression;
using System.Text;
using EotcIcamis.Infrastructure.Import;

namespace EotcIcamis.UnitTests.Import;

public class XlsxWorkbookReaderTests
{
    [Fact]
    public void Lists_sheets_and_reads_shared_rich_inline_and_numeric_cells()
    {
        using var stream = BuildWorkbook(
            [
                ("Ye Miemenan Mezigeb", """
                    <row r="3">
                      <c r="A3" t="s"><v>0</v></c>
                      <c r="B3" t="s"><v>1</v></c>
                    </row>
                    <row r="5">
                      <c r="A5"><v>1</v></c>
                      <c r="B5" t="s"><v>2</v></c>
                      <c r="C5" t="inlineStr"><is><t>ወንድ</t></is></c>
                      <c r="E5"><v>45658</v></c>
                    </row>
                    <row r="6">
                      <c r="A6"><v>2</v></c>
                    </row>
                    """),
                ("Ye Gabich Mezigeb", """
                    <row r="5">
                      <c r="A5"><v>1</v></c>
                      <c r="B5" t="inlineStr"><is><t>ዮሴፍ</t></is></c>
                    </row>
                    """),
            ],
            sharedStrings:
            [
                "<si><t>ተ.ቁ</t></si>",
                "<si><t>ሙሉ ስም</t></si>",
                "<si><r><t>አበበ </t></r><r><t>ከበደ</t></r></si>",
            ]);

        var reader = new XlsxWorkbookReader();
        var sheets = reader.ListSheets(stream);
        Assert.Equal(2, sheets.Count);
        Assert.Equal("Ye Miemenan Mezigeb", sheets[0].Name);
        Assert.Equal("Ye Gabich Mezigeb", sheets[1].Name);

        stream.Position = 0;
        var parsed = reader.ReadSheet(stream, "Ye Miemenan Mezigeb");
        Assert.Equal(3, parsed.Rows.Count);
        Assert.Equal("አበበ ከበደ", parsed.Rows[1].Cells["B"]);
        Assert.Equal("ወንድ", parsed.Rows[1].Cells["C"]);
        Assert.Equal("45658", parsed.Rows[1].Cells["E"]);
        Assert.Single(parsed.Rows[2].Cells);
        Assert.Equal("2", parsed.Rows[2].Cells["A"]);
    }

    [Fact]
    public void Converts_excel_serial_dates_accurately()
    {
        Assert.True(XlsxWorkbookReader.TryExcelSerialToDate("45658", out var jan2025));
        Assert.Equal(new DateOnly(2025, 1, 1), jan2025);

        Assert.True(XlsxWorkbookReader.TryExcelSerialToDate("1", out var jan1900));
        Assert.Equal(new DateOnly(1900, 1, 1), jan1900);

        Assert.False(XlsxWorkbookReader.TryExcelSerialToDate("0", out _));
        Assert.False(XlsxWorkbookReader.TryExcelSerialToDate("not-a-date", out _));
    }

    [Fact]
    public void Rejects_non_zip_streams()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("not an xlsx"));
        var reader = new XlsxWorkbookReader();
        Assert.Throws<XlsxWorkbookReader.XlsxFormatException>(() => reader.ListSheets(stream));
    }

    [Fact]
    public void Rejects_xml_with_dtd_entity_declaration()
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(zip, "xl/workbook.xml", "<!DOCTYPE foo [<!ENTITY xxe 'bad'>]><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"/>");
            WriteEntry(zip, "xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"/>");
        }

        stream.Position = 0;
        var reader = new XlsxWorkbookReader();
        Assert.Throws<XlsxWorkbookReader.XlsxFormatException>(() => reader.ListSheets(stream));
    }

    private static MemoryStream BuildWorkbook((string Name, string RowsXml)[] sheets, string[] sharedStrings)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var sheetDefs = new StringBuilder();
            var relDefs = new StringBuilder();

            for (var i = 0; i < sheets.Length; i++)
            {
                var id = i + 1;
                sheetDefs.Append($"<sheet name=\"{sheets[i].Name}\" sheetId=\"{id}\" r:id=\"rId{id}\"/>");
                relDefs.Append($"<Relationship Id=\"rId{id}\" Target=\"worksheets/sheet{id}.xml\"/>");
                WriteEntry(
                    zip,
                    $"xl/worksheets/sheet{id}.xml",
                    $"<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>{sheets[i].RowsXml}</sheetData></worksheet>");
            }

            WriteEntry(
                zip,
                "xl/workbook.xml",
                $"<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>{sheetDefs}</sheets></workbook>");
            WriteEntry(
                zip,
                "xl/_rels/workbook.xml.rels",
                $"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">{relDefs}</Relationships>");
            WriteEntry(
                zip,
                "xl/sharedStrings.xml",
                $"<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">{string.Concat(sharedStrings)}</sst>");
        }

        stream.Position = 0;
        return stream;
    }

    private static void WriteEntry(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path);
        using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
        writer.Write(content);
    }
}
