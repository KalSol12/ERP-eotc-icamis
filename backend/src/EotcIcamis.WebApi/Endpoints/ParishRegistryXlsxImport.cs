using System.Globalization;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Import;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.WebApi.Authorization;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Multipart .xlsx upload endpoints for the 5-sheet EOTC Parish Registry workbook.
/// Reuses the exact dry-run/atomic validation and persistence pipeline in <see cref="ParishRegistryImports"/>.
/// </summary>
public static class ParishRegistryXlsxImport
{
    private const int FirstDataRow = 5;

    public sealed record WorkbookSheetSummary(string SheetName, string? DetectedRegisterType, int DataRowCount);

    public sealed record WorkbookInspectionDto(string FileName, IReadOnlyList<WorkbookSheetSummary> Sheets);

    public static void MapParishRegistryXlsxImportEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/imports/inspect-workbook", async (
            IFormFile file,
            ICurrentUser user,
            IPermissionResolver permissions,
            CancellationToken ct) =>
        {
            if (user.UserId is not { } userId || user.ChurchId is not { } churchId)
            {
                return Results.Unauthorized();
            }

            var access = await permissions.GetEffectiveAccessAsync(userId, churchId, ct);
            var canImportMembers = access.Permissions.Contains(new PermissionKey(WellKnownPages.ParishMemberships, PermissionAction.Import));
            var canImportSacraments = access.Permissions.Contains(new PermissionKey(WellKnownPages.ParishSacramentRegisters, PermissionAction.Import));
            if (!canImportMembers && !canImportSacraments)
            {
                return Results.Forbid();
            }

            if (!ValidateUpload(file, out var error))
            {
                return Results.Problem(detail: error, statusCode: StatusCodes.Status400BadRequest);
            }

            try
            {
                await using var ms = new MemoryStream();
                await file.CopyToAsync(ms, ct);
                ms.Position = 0;

                var reader = new XlsxWorkbookReader();
                var sheets = reader.ListSheets(ms);
                var summaries = new List<WorkbookSheetSummary>(sheets.Count);

                foreach (var sheet in sheets)
                {
                    ms.Position = 0;
                    var parsed = reader.ReadSheet(ms, sheet.Name);
                    var detected = DetectRegisterType(sheet.Name, parsed.Rows);
                    var dataRows = parsed.Rows.Count(r => r.RowNumber >= FirstDataRow && HasDataBeyondSerial(r));
                    summaries.Add(new WorkbookSheetSummary(sheet.Name, detected, dataRows));
                }

                return Results.Ok(new WorkbookInspectionDto(file.FileName, summaries));
            }
            catch (XlsxWorkbookReader.XlsxFormatException ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        })
        .DisableAntiforgery()
        .WithSummary("Inspect an uploaded .xlsx workbook and auto-detect Parish Registry sheets.");

        group.MapPost("/imports/{registerType}/upload", async (
            string registerType,
            IFormFile file,
            bool dryRun,
            string? calendar,
            string? sheetName,
            ParishRegistryDbContext registryDb,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar ethiopianCalendar,
            IAuditLog audit,
            ICurrentUser user,
            IPermissionResolver permissions,
            CancellationToken ct) =>
        {
            if (user.UserId is not { } userId || user.ChurchId is not { } churchId)
            {
                return Results.Unauthorized();
            }

            var normalizedType = registerType.Trim().ToLowerInvariant();
            var requiredPage = normalizedType switch
            {
                "members" => WellKnownPages.ParishMemberships,
                "infant-baptisms" or "convert-baptisms" or "marriages" or "deaths" => WellKnownPages.ParishSacramentRegisters,
                _ => null,
            };

            if (requiredPage is null)
            {
                return Results.Problem(detail: $"Unknown register type '{registerType}'.", statusCode: StatusCodes.Status400BadRequest);
            }

            var access = await permissions.GetEffectiveAccessAsync(userId, churchId, ct);
            if (!access.Permissions.Contains(new PermissionKey(requiredPage, PermissionAction.Import)))
            {
                return Results.Forbid();
            }

            if (!ValidateUpload(file, out var error))
            {
                return Results.Problem(detail: error, statusCode: StatusCodes.Status400BadRequest);
            }

            var useEthiopian = !string.Equals(calendar, "gregorian", StringComparison.OrdinalIgnoreCase);

            XlsxWorkbookReader.ParsedSheet sheet;
            try
            {
                await using var ms = new MemoryStream();
                await file.CopyToAsync(ms, ct);
                ms.Position = 0;

                var reader = new XlsxWorkbookReader();
                var resolvedSheetName = string.IsNullOrWhiteSpace(sheetName)
                    ? FindDefaultSheetName(reader.ListSheets(ms), normalizedType)
                    : sheetName;

                ms.Position = 0;
                sheet = reader.ReadSheet(ms, resolvedSheetName);
            }
            catch (XlsxWorkbookReader.XlsxFormatException ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }

            var dataRows = sheet.Rows.Where(r => r.RowNumber >= FirstDataRow && HasDataBeyondSerial(r)).ToList();
            if (dataRows.Count == 0)
            {
                return Results.Problem(
                    detail: $"No non-empty data rows found in sheet '{sheet.Name}' (starting from row {FirstDataRow}).",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var sourceLabel = $"{file.FileName}#{sheet.Name}";
            return normalizedType switch
            {
                "members" => await ParishRegistryImports.ImportMembersAsync(
                    new(sourceLabel, MapMembers(dataRows, useEthiopian)),
                    dryRun, registryDb, identityDb, platformDb, sequences, ethiopianCalendar, audit, user, ct),
                "infant-baptisms" => await ParishRegistryImports.ImportInfantBaptismsAsync(
                    new(sourceLabel, MapInfantBaptisms(dataRows, useEthiopian)),
                    dryRun, registryDb, identityDb, platformDb, sequences, ethiopianCalendar, audit, user, ct),
                "convert-baptisms" => await ParishRegistryImports.ImportConvertBaptismsAsync(
                    new(sourceLabel, MapConvertBaptisms(dataRows, useEthiopian)),
                    dryRun, registryDb, identityDb, platformDb, sequences, ethiopianCalendar, audit, user, ct),
                "marriages" => await ParishRegistryImports.ImportMarriagesAsync(
                    new(sourceLabel, MapMarriages(dataRows, useEthiopian)),
                    dryRun, registryDb, identityDb, platformDb, sequences, ethiopianCalendar, audit, user, ct),
                "deaths" => await ParishRegistryImports.ImportDeathsAsync(
                    new(sourceLabel, MapDeaths(dataRows, useEthiopian)),
                    dryRun, registryDb, identityDb, platformDb, sequences, ethiopianCalendar, audit, user, ct),
                _ => Results.BadRequest(),
            };
        })
        .DisableAntiforgery()
        .WithSummary("Dry-run or atomically import a Parish Registry sheet from an uploaded .xlsx workbook.");
    }

    public static string? DetectRegisterType(string sheetName, IReadOnlyList<XlsxWorkbookReader.SheetRow> rows)
    {
        var lower = sheetName.ToLowerInvariant();
        if (lower.Contains("miemenan") || lower.Contains("member")) return "members";
        if (lower.Contains("lidet") || lower.Contains("infant")) return "infant-baptisms";
        if (lower.Contains("tetemaki") || lower.Contains("convert")) return "convert-baptisms";
        if (lower.Contains("gabich") || lower.Contains("marriage")) return "marriages";
        if (lower.Contains("mutan") || lower.Contains("death")) return "deaths";

        var headerText = string.Join(" ", rows.Where(r => r.RowNumber <= 4).SelectMany(r => r.Cells.Values));
        if (headerText.Contains("ምዕመናን", StringComparison.Ordinal)) return "members";
        if (headerText.Contains("ልደት", StringComparison.Ordinal) || headerText.Contains("የህፃኑ", StringComparison.Ordinal)) return "infant-baptisms";
        if (headerText.Contains("ተጠማቂያን", StringComparison.Ordinal)) return "convert-baptisms";
        if (headerText.Contains("ጋብቻ", StringComparison.Ordinal)) return "marriages";
        if (headerText.Contains("ሙታን", StringComparison.Ordinal) || headerText.Contains("የሟች", StringComparison.Ordinal)) return "deaths";

        return null;
    }

    public static IReadOnlyList<ParishRegistryImports.MemberImportRow> MapMembers(
        IReadOnlyList<XlsxWorkbookReader.SheetRow> rows, bool useEthiopian) =>
        rows.Select(r => new ParishRegistryImports.MemberImportRow(
            SerialNumber: Cell(r, "A"),
            FullName: Cell(r, "B"),
            Gender: Cell(r, "C"),
            ChristianName: Cell(r, "D"),
            DateOfBirth: ParseDate(Cell(r, "E"), useEthiopian),
            MaritalStatus: Cell(r, "F"),
            FamilySize: ParseInt(Cell(r, "G")),
            ConfessorName: Cell(r, "H"),
            MemberNumber: Cell(r, "I"),
            EducationLevel: Cell(r, "J"),
            FieldOfStudy: Cell(r, "K"),
            Occupation: Cell(r, "L"),
            City: Cell(r, "M"),
            SubCity: Cell(r, "N"),
            Kebele: Cell(r, "O"),
            AnnualDues: Cell(r, "P"),
            Phone: Cell(r, "Q"),
            SecondaryPhone: Cell(r, "R"),
            FingerprintRef: Cell(r, "S"))).ToList();

    public static IReadOnlyList<ParishRegistryImports.InfantBaptismImportRow> MapInfantBaptisms(
        IReadOnlyList<XlsxWorkbookReader.SheetRow> rows, bool useEthiopian) =>
        rows.Select(r => new ParishRegistryImports.InfantBaptismImportRow(
            SerialNumber: Cell(r, "A"),
            ChildFullName: Cell(r, "B"),
            Gender: Cell(r, "C"),
            BirthDate: ParseDate(Cell(r, "D"), useEthiopian),
            BaptismDate: ParseDate(Cell(r, "E"), useEthiopian),
            MotherName: Cell(r, "F"),
            ConfessorName: Cell(r, "G"),
            ChristianName: Cell(r, "H"),
            BirthCertificateNumber: Cell(r, "I"),
            Phone: Cell(r, "J"),
            EntryNumber: null)).ToList();

    public static IReadOnlyList<ParishRegistryImports.ConvertBaptismImportRow> MapConvertBaptisms(
        IReadOnlyList<XlsxWorkbookReader.SheetRow> rows, bool useEthiopian) =>
        rows.Select(r => new ParishRegistryImports.ConvertBaptismImportRow(
            SerialNumber: Cell(r, "A"),
            FullName: Cell(r, "B"),
            Gender: Cell(r, "C"),
            Age: ParseInt(Cell(r, "D")),
            PreviousDenomination: Cell(r, "E"),
            ConfessorName: Cell(r, "F"),
            BaptismDate: ParseDate(Cell(r, "G"), useEthiopian),
            ChristianName: Cell(r, "H"),
            City: Cell(r, "I"),
            SubCity: Cell(r, "J"),
            Kebele: Cell(r, "K"),
            Phone: Cell(r, "L"),
            EntryNumber: null)).ToList();

    public static IReadOnlyList<ParishRegistryImports.MarriageImportRow> MapMarriages(
        IReadOnlyList<XlsxWorkbookReader.SheetRow> rows, bool useEthiopian) =>
        rows.Select(r => new ParishRegistryImports.MarriageImportRow(
            SerialNumber: Cell(r, "A"),
            GroomName: Cell(r, "B"),
            GroomChristianName: Cell(r, "C"),
            BrideName: Cell(r, "D"),
            BrideChristianName: Cell(r, "E"),
            MarriageDate: ParseDate(Cell(r, "F"), useEthiopian),
            ConfessorName: Cell(r, "G"),
            MarriageCertificateNumber: Cell(r, "H"),
            Phone: Cell(r, "I"),
            EntryNumber: null)).ToList();

    public static IReadOnlyList<ParishRegistryImports.DeathImportRow> MapDeaths(
        IReadOnlyList<XlsxWorkbookReader.SheetRow> rows, bool useEthiopian) =>
        rows.Select(r => new ParishRegistryImports.DeathImportRow(
            SerialNumber: Cell(r, "A"),
            FullName: Cell(r, "B"),
            Gender: Cell(r, "C"),
            ChristianName: Cell(r, "D"),
            Age: ParseInt(Cell(r, "E")),
            DeathOrBurialDate: ParseDate(Cell(r, "F"), useEthiopian),
            BurialDate: null,
            CauseOfDeath: Cell(r, "G"),
            ConfessorName: Cell(r, "H"),
            NextOfKinName: Cell(r, "I"),
            NextOfKinRelationship: Cell(r, "J"),
            NextOfKinPhone: Cell(r, "K"),
            EntryNumber: null)).ToList();

    private static bool ValidateUpload(IFormFile? file, out string error)
    {
        if (file is null || file.Length == 0)
        {
            error = "Upload a non-empty .xlsx file.";
            return false;
        }

        if (file.Length > XlsxWorkbookReader.MaxArchiveBytes)
        {
            error = $"File exceeds the maximum allowed size of {XlsxWorkbookReader.MaxArchiveBytes / (1024 * 1024)} MB.";
            return false;
        }

        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            error = "Only .xlsx Excel workbooks are supported.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static string? FindDefaultSheetName(IReadOnlyList<XlsxWorkbookReader.SheetInfo> sheets, string registerType) =>
        sheets.FirstOrDefault(s => DetectRegisterType(s.Name, []) == registerType)?.Name;

    private static bool HasDataBeyondSerial(XlsxWorkbookReader.SheetRow row) =>
        row.Cells.Keys.Any(col => !string.Equals(col, "A", StringComparison.OrdinalIgnoreCase));

    private static string? Cell(XlsxWorkbookReader.SheetRow row, string col) =>
        row.Cells.TryGetValue(col, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    private static int? ParseInt(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)) return i;
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d == Math.Floor(d))
            return (int)d;
        return null;
    }

    private static DualDateInput? ParseDate(string? raw, bool useEthiopian)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var text = raw.Trim();

        // Excel numeric serial date is always Gregorian.
        if (XlsxWorkbookReader.TryExcelSerialToDate(text, out var serialDate))
        {
            return new DualDateInput(serialDate, null);
        }

        // ISO-style YYYY-MM-DD or YYYY/M/D.
        var parts = text.Split(['-', '/', '.'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3
            && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var p0)
            && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var p1)
            && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var p2))
        {
            int year, month, day;
            if (p0 >= 1000)
            {
                (year, month, day) = (p0, p1, p2);
            }
            else if (p2 >= 1000)
            {
                // Paper/Excel registers in Ethiopia use D/M/YYYY.
                (day, month, year) = (p0, p1, p2);
            }
            else
            {
                // Trigger validation failure in importer via out-of-range Ethiopian date.
                return new DualDateInput(null, new EthiopianDateDto(0, 0, 0));
            }

            if (useEthiopian)
            {
                return new DualDateInput(null, new EthiopianDateDto(year, month, day));
            }

            try
            {
                return new DualDateInput(new DateOnly(year, month, day), null);
            }
            catch (ArgumentOutOfRangeException)
            {
                return new DualDateInput(null, new EthiopianDateDto(0, 0, 0));
            }
        }

        if (DateOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return new DualDateInput(parsed, null);
        }

        return new DualDateInput(null, new EthiopianDateDto(0, 0, 0));
    }
}
