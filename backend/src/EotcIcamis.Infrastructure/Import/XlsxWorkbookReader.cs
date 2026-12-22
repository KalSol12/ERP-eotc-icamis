using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace EotcIcamis.Infrastructure.Import;

/// <summary>
/// Minimal, dependency-free XLSX reader built on <see cref="ZipArchive"/> and <see cref="XDocument"/>.
/// Hardened against XXE and zip-bomb inputs for safe server-side import uploads (Blueprint §14).
/// </summary>
public sealed class XlsxWorkbookReader
{
    public const long MaxArchiveBytes = 10 * 1024 * 1024;
    private const long MaxEntryBytes = 32 * 1024 * 1024;
    public const int MaxRowsPerSheet = 10_000;

    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    public sealed record SheetInfo(string Name, string EntryPath);

    public sealed record SheetRow(int RowNumber, IReadOnlyDictionary<string, string> Cells);

    public sealed record ParsedSheet(string Name, IReadOnlyList<SheetRow> Rows);

    public sealed class XlsxFormatException(string message) : Exception(message);

    public IReadOnlyList<SheetInfo> ListSheets(Stream stream)
    {
        using var archive = OpenArchive(stream);
        return ReadSheetInfos(archive);
    }

    public ParsedSheet ReadSheet(Stream stream, string? sheetName = null)
    {
        using var archive = OpenArchive(stream);
        var sheets = ReadSheetInfos(archive);
        if (sheets.Count == 0)
        {
            throw new XlsxFormatException("The workbook contains no worksheets.");
        }

        var target = string.IsNullOrWhiteSpace(sheetName)
            ? sheets[0]
            : sheets.FirstOrDefault(s => string.Equals(s.Name, sheetName.Trim(), StringComparison.OrdinalIgnoreCase))
              ?? throw new XlsxFormatException($"Sheet '{sheetName}' was not found in the workbook.");

        var sharedStrings = ReadSharedStrings(archive);
        var sheetEntry = GetEntry(archive, target.EntryPath)
            ?? throw new XlsxFormatException($"Worksheet data for '{target.Name}' is missing.");

        var doc = ReadXml(sheetEntry);
        var rows = new List<SheetRow>();

        foreach (var rowElement in doc.Descendants(MainNs + "sheetData").Elements(MainNs + "row"))
        {
            if (rows.Count >= MaxRowsPerSheet)
            {
                throw new XlsxFormatException($"Sheet '{target.Name}' exceeds the maximum of {MaxRowsPerSheet} rows.");
            }

            var rowNumber = ParseRowNumber(rowElement.Attribute("r")?.Value, rows.Count + 1);
            var cells = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var cell in rowElement.Elements(MainNs + "c"))
            {
                var cellRef = cell.Attribute("r")?.Value;
                if (string.IsNullOrEmpty(cellRef))
                {
                    continue;
                }

                var column = ExtractColumnLetters(cellRef);
                if (column.Length == 0)
                {
                    continue;
                }

                var text = ReadCellValue(cell, sharedStrings).Trim();
                if (text.Length > 0)
                {
                    cells[column] = text;
                }
            }

            if (cells.Count > 0)
            {
                rows.Add(new SheetRow(rowNumber, cells));
            }
        }

        return new ParsedSheet(target.Name, rows);
    }

    public static bool TryExcelSerialToDate(string raw, out DateOnly date)
    {
        date = default;
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial))
        {
            return false;
        }

        // Valid Excel date serial range (1900-01-01 to ~2200-12-31), avoiding arbitrary small numbers like ages or serial IDs.
        if (serial < 1 || serial > 110_000)
        {
            return false;
        }

        var wholeDays = (int)Math.Floor(serial);
        // Excel preserves the 1900 Lotus 1-2-3 leap-year bug (serial 60 = 1900-02-29), so 1899-12-30 matches dates >= 61.
        var epoch = new DateTime(1899, 12, 30);
        if (wholeDays < 60)
        {
            epoch = new DateTime(1899, 12, 31);
        }

        date = DateOnly.FromDateTime(epoch.AddDays(wholeDays));
        return true;
    }

    private static ZipArchive OpenArchive(Stream stream)
    {
        if (stream.CanSeek && stream.Length > MaxArchiveBytes)
        {
            throw new XlsxFormatException($"The file exceeds the maximum allowed size of {MaxArchiveBytes / (1024 * 1024)} MB.");
        }

        try
        {
            return new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        }
        catch (InvalidDataException)
        {
            throw new XlsxFormatException("The uploaded file is not a valid .xlsx workbook.");
        }
    }

    private static IReadOnlyList<SheetInfo> ReadSheetInfos(ZipArchive archive)
    {
        var workbookEntry = GetEntry(archive, "xl/workbook.xml")
            ?? throw new XlsxFormatException("Invalid .xlsx file: xl/workbook.xml is missing.");
        var relsEntry = GetEntry(archive, "xl/_rels/workbook.xml.rels")
            ?? throw new XlsxFormatException("Invalid .xlsx file: xl/_rels/workbook.xml.rels is missing.");

        var workbookDoc = ReadXml(workbookEntry);
        var relsDoc = ReadXml(relsEntry);

        var targetsById = relsDoc.Descendants(PkgRelNs + "Relationship")
            .Where(el => el.Attribute("Id")?.Value is not null && el.Attribute("Target")?.Value is not null)
            .ToDictionary(
                el => el.Attribute("Id")!.Value,
                el => NormalizeTargetPath(el.Attribute("Target")!.Value),
                StringComparer.Ordinal);

        var sheets = new List<SheetInfo>();
        foreach (var sheet in workbookDoc.Descendants(MainNs + "sheets").Elements(MainNs + "sheet"))
        {
            var name = sheet.Attribute("name")?.Value;
            var relId = sheet.Attribute(RelNs + "id")?.Value;
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(relId))
            {
                continue;
            }

            if (targetsById.TryGetValue(relId, out var target))
            {
                sheets.Add(new SheetInfo(name, target));
            }
        }

        return sheets;
    }

    private static List<string> ReadSharedStrings(ZipArchive archive)
    {
        var entry = GetEntry(archive, "xl/sharedStrings.xml");
        if (entry is null)
        {
            return [];
        }

        var doc = ReadXml(entry);
        var strings = new List<string>();
        foreach (var si in doc.Descendants(MainNs + "si"))
        {
            var text = string.Concat(si.Descendants(MainNs + "t").Select(t => t.Value));
            strings.Add(text);
        }

        return strings;
    }

    private static string ReadCellValue(XElement cell, List<string> sharedStrings)
    {
        var type = cell.Attribute("t")?.Value;
        if (type == "inlineStr")
        {
            return string.Concat(cell.Descendants(MainNs + "t").Select(t => t.Value));
        }

        var raw = cell.Element(MainNs + "v")?.Value ?? string.Empty;
        if (type == "s")
        {
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index)
                && index >= 0 && index < sharedStrings.Count
                ? sharedStrings[index]
                : string.Empty;
        }

        if (type == "b")
        {
            return raw == "1" ? "true" : "false";
        }

        return raw;
    }

    private static XDocument ReadXml(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxEntryBytes)
        {
            throw new XlsxFormatException($"Workbook entry '{entry.FullName}' exceeds the maximum allowed size.");
        }

        using var entryStream = entry.Open();
        using var bounded = new MemoryStream();
        var buffer = new byte[16 * 1024];
        long total = 0;
        int read;
        while ((read = entryStream.Read(buffer, 0, buffer.Length)) > 0)
        {
            total += read;
            if (total > MaxEntryBytes)
            {
                throw new XlsxFormatException($"Workbook entry '{entry.FullName}' exceeds the maximum allowed decompressed size.");
            }

            bounded.Write(buffer, 0, read);
        }

        bounded.Position = 0;
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            MaxCharactersFromEntities = 1024,
        };

        using var reader = XmlReader.Create(bounded, settings);
        try
        {
            return XDocument.Load(reader);
        }
        catch (XmlException)
        {
            throw new XlsxFormatException($"Workbook entry '{entry.FullName}' contains malformed XML.");
        }
    }

    private static ZipArchiveEntry? GetEntry(ZipArchive archive, string normalizedPath) =>
        archive.Entries.FirstOrDefault(e =>
            string.Equals(e.FullName.Replace('\\', '/').TrimStart('/'), normalizedPath, StringComparison.OrdinalIgnoreCase));

    private static string NormalizeTargetPath(string target)
    {
        var path = target.Replace('\\', '/').TrimStart('/');
        return path.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) ? path : $"xl/{path}";
    }

    private static int ParseRowNumber(string? value, int fallback) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var num) && num > 0 ? num : fallback;

    private static string ExtractColumnLetters(string cellRef)
    {
        var length = 0;
        while (length < cellRef.Length && char.IsLetter(cellRef[length]))
        {
            length++;
        }

        return length == 0 ? string.Empty : cellRef[..length].ToUpperInvariant();
    }
}
