using System.Text.Json;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.ParishRegistry.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static class ParishRegistryImports
{
    public sealed record ImportRowDiagnostic(int RowNumber, string Column, string Code, string Message);

    public sealed record ImportResultDto(
        string RegisterType,
        bool DryRun,
        int TotalRows,
        int ValidRows,
        int ErrorCount,
        int CreatedCount,
        int SkippedDuplicateCount,
        IReadOnlyList<ImportRowDiagnostic> Errors,
        IReadOnlyList<ImportRowDiagnostic> Warnings);

    public sealed record MemberImportRow(
        string? SerialNumber,
        string? FullName,
        string? Gender,
        string? ChristianName,
        DualDateInput? DateOfBirth,
        string? MaritalStatus,
        int? FamilySize,
        string? ConfessorName,
        string? MemberNumber,
        string? EducationLevel,
        string? FieldOfStudy,
        string? Occupation,
        string? City,
        string? SubCity,
        string? Kebele,
        string? AnnualDues,
        string? Phone,
        string? SecondaryPhone,
        string? FingerprintRef);

    public sealed record InfantBaptismImportRow(
        string? SerialNumber,
        string? ChildFullName,
        string? Gender,
        DualDateInput? BirthDate,
        DualDateInput? BaptismDate,
        string? MotherName,
        string? ConfessorName,
        string? ChristianName,
        string? BirthCertificateNumber,
        string? Phone,
        string? EntryNumber);

    public sealed record ConvertBaptismImportRow(
        string? SerialNumber,
        string? FullName,
        string? Gender,
        int? Age,
        string? PreviousDenomination,
        string? ConfessorName,
        DualDateInput? BaptismDate,
        string? ChristianName,
        string? City,
        string? SubCity,
        string? Kebele,
        string? Phone,
        string? EntryNumber);

    public sealed record MarriageImportRow(
        string? SerialNumber,
        string? GroomName,
        string? GroomChristianName,
        string? BrideName,
        string? BrideChristianName,
        DualDateInput? MarriageDate,
        string? ConfessorName,
        string? MarriageCertificateNumber,
        string? Phone,
        string? EntryNumber);

    public sealed record DeathImportRow(
        string? SerialNumber,
        string? FullName,
        string? Gender,
        string? ChristianName,
        int? Age,
        DualDateInput? DeathOrBurialDate,
        DualDateInput? BurialDate,
        string? CauseOfDeath,
        string? ConfessorName,
        string? NextOfKinName,
        string? NextOfKinRelationship,
        string? NextOfKinPhone,
        string? EntryNumber);

    public sealed record ImportBatchRequest<T>(string? SourceFileName, IReadOnlyList<T> Rows);

    public static void MapParishRegistryImportEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/imports/members", (
            ImportBatchRequest<MemberImportRow> request,
            bool dryRun,
            ParishRegistryDbContext registryDb,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar calendar,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
            ImportMembersAsync(request, dryRun, registryDb, identityDb, platformDb, sequences, calendar, audit, user, ct))
            .RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.Import)
            .WithSummary("Dry-run or atomically import parishioner register rows (Ye Miemenan Mezigeb).");

        group.MapPost("/imports/infant-baptisms", (
            ImportBatchRequest<InfantBaptismImportRow> request,
            bool dryRun,
            ParishRegistryDbContext registryDb,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar calendar,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
            ImportInfantBaptismsAsync(request, dryRun, registryDb, identityDb, platformDb, sequences, calendar, audit, user, ct))
            .RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Import)
            .WithSummary("Dry-run or atomically import infant baptism register rows (Ye Lidet Mezige).");

        group.MapPost("/imports/convert-baptisms", (
            ImportBatchRequest<ConvertBaptismImportRow> request,
            bool dryRun,
            ParishRegistryDbContext registryDb,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar calendar,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
            ImportConvertBaptismsAsync(request, dryRun, registryDb, identityDb, platformDb, sequences, calendar, audit, user, ct))
            .RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Import)
            .WithSummary("Dry-run or atomically import adult convert baptism register rows (Ye Adis Tetemaki Mezigeb).");

        group.MapPost("/imports/marriages", (
            ImportBatchRequest<MarriageImportRow> request,
            bool dryRun,
            ParishRegistryDbContext registryDb,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar calendar,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
            ImportMarriagesAsync(request, dryRun, registryDb, identityDb, platformDb, sequences, calendar, audit, user, ct))
            .RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Import)
            .WithSummary("Dry-run or atomically import marriage register rows (Ye Gabich Mezigeb).");

        group.MapPost("/imports/deaths", (
            ImportBatchRequest<DeathImportRow> request,
            bool dryRun,
            ParishRegistryDbContext registryDb,
            IdentityDbContext identityDb,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IEthiopianCalendar calendar,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
            ImportDeathsAsync(request, dryRun, registryDb, identityDb, platformDb, sequences, calendar, audit, user, ct))
            .RequirePermission(WellKnownPages.ParishSacramentRegisters, PermissionAction.Import)
            .WithSummary("Dry-run or atomically import death/burial register rows (Ye Mutan Mezigeb).");

        group.MapParishRegistryXlsxImportEndpoints();
    }

    internal static async Task<IResult> ImportMembersAsync(
        ImportBatchRequest<MemberImportRow> request,
        bool dryRun,
        ParishRegistryDbContext registryDb,
        IdentityDbContext identityDb,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        IEthiopianCalendar calendar,
        IAuditLog audit,
        ICurrentUser user,
        CancellationToken ct)
    {
        if (user.ChurchId is not { } churchId) return Results.Unauthorized();
        var rows = request.Rows ?? [];
        var errors = new List<ImportRowDiagnostic>();
        var warnings = new List<ImportRowDiagnostic>();
        var seenNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var existingNumbers = (await registryDb.Memberships
            .Select(m => m.MemberNumber)
            .ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var valid = new List<(int RowNum, MemberImportRow Row, DateOnly? Dob, string? MemberNo)>();
        var skipped = 0;

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNum = i + 1;
            var r = rows[i];

            if (string.IsNullOrWhiteSpace(r.FullName) || r.FullName.Trim().Length > 400)
            {
                errors.Add(new(rowNum, "FullName", "REQUIRED", "Full name (ሙሉ ስም) is required and must be at most 400 characters."));
                continue;
            }

            var (okDob, dob, dobError) = ParishRegistryHelpers.ResolveOptionalDate(null, r.DateOfBirth, calendar, "DateOfBirth");
            if (!okDob)
            {
                errors.Add(new(rowNum, "DateOfBirth", "INVALID_DATE", dobError!));
                continue;
            }

            if (r.FamilySize is < 0)
            {
                errors.Add(new(rowNum, "FamilySize", "INVALID_RANGE", "Family size must be zero or positive."));
                continue;
            }

            if (!string.IsNullOrWhiteSpace(r.AnnualDues))
            {
                warnings.Add(new(rowNum, "AnnualDues", "DEFERRED_FINANCE", "Annual dues (ዓመታዊ ክፍያ) ignored; record payments in Finance."));
            }

            if (!string.IsNullOrWhiteSpace(r.FingerprintRef))
            {
                warnings.Add(new(rowNum, "FingerprintRef", "OUT_OF_SCOPE", "Fingerprint biometric (የጣት አሻራ) ignored; out of scope for v1."));
            }

            var memberNo = string.IsNullOrWhiteSpace(r.MemberNumber) ? null : r.MemberNumber.Trim();
            if (memberNo is not null)
            {
                if (existingNumbers.Contains(memberNo) || !seenNumbers.Add(memberNo))
                {
                    skipped++;
                    warnings.Add(new(rowNum, "MemberNumber", "DUPLICATE_SKIPPED", $"Member number '{memberNo}' already exists; row skipped."));
                    continue;
                }
            }

            valid.Add((rowNum, r, dob, memberNo));
        }

        if (dryRun || errors.Count > 0)
        {
            var result = new ImportResultDto("members", dryRun, rows.Count, valid.Count, errors.Count, 0, skipped, errors, warnings);
            return errors.Count > 0 && !dryRun ? Results.UnprocessableEntity(result) : Results.Ok(result);
        }

        var created = 0;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var (rowNum, r, dob, suppliedMemberNo) in valid)
        {
            var memberNo = suppliedMemberNo;
            if (memberNo is null)
            {
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(churchId, ParishDocumentTypes.Member, today, platformDb, sequences,
                    async number => await registryDb.Memberships.AnyAsync(x => x.MemberNumber == number, ct), ct);
                if (!numRes.Ok)
                {
                    errors.Add(new(rowNum, "MemberNumber", "NUMBER_SEQUENCE", numRes.Error!));
                    return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                }

                memberNo = numRes.Number!;
            }

            var (person, matchError) = await FindOrCreatePersonAsync(identityDb, r.FullName!, r.Gender, r.Phone, dob, $"M-{memberNo}", ct);
            if (matchError is not null)
            {
                errors.Add(new(rowNum, "FullName", "AMBIGUOUS_PERSON", matchError));
                return Results.UnprocessableEntity(new ImportResultDto("members", false, rows.Count, valid.Count, errors.Count, 0, skipped, errors, warnings));
            }

            var membership = new ParishMembership
            {
                PersonId = person!.Id,
                MemberNumber = memberNo,
                Status = MembershipStatus.Active,
                JoinedDate = today,
                Notes = string.IsNullOrWhiteSpace(r.SerialNumber) ? null : $"Imported serial {r.SerialNumber.Trim()}",
            };
            registryDb.Memberships.Add(membership);
            registryDb.MembershipStatusEntries.Add(new MembershipStatusEntry
            {
                MembershipId = membership.Id,
                Status = MembershipStatus.Active,
                EffectiveDate = today,
            });

            var existingProfile = await registryDb.MemberProfiles.FirstOrDefaultAsync(p => p.PersonId == person.Id, ct);
            if (existingProfile is null)
            {
                existingProfile = new ParishMemberProfile { PersonId = person.Id };
                registryDb.MemberProfiles.Add(existingProfile);
            }

            existingProfile.ChristianName = Clean(r.ChristianName);
            existingProfile.MaritalStatus = ParishRegistryHelpers.ParseMaritalStatus(r.MaritalStatus);
            existingProfile.ConfessorName = Clean(r.ConfessorName);
            existingProfile.EducationLevel = Clean(r.EducationLevel);
            existingProfile.FieldOfStudy = Clean(r.FieldOfStudy);
            existingProfile.Occupation = Clean(r.Occupation);
            existingProfile.City = Clean(r.City);
            existingProfile.SubCity = Clean(r.SubCity);
            existingProfile.Kebele = Clean(r.Kebele);
            existingProfile.SecondaryPhone = Clean(r.SecondaryPhone);
            existingProfile.LegacyFamilySize = r.FamilySize;
            created++;
        }

        await identityDb.SaveChangesAsync(ct);
        await registryDb.SaveChangesAsync(ct);
        await WriteImportAuditAsync(audit, churchId, "members", request.SourceFileName, rows.Count, created, skipped, ct);

        return Results.Ok(new ImportResultDto("members", false, rows.Count, valid.Count, 0, created, skipped, errors, warnings));
    }

    internal static async Task<IResult> ImportInfantBaptismsAsync(
        ImportBatchRequest<InfantBaptismImportRow> request,
        bool dryRun,
        ParishRegistryDbContext registryDb,
        IdentityDbContext identityDb,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        IEthiopianCalendar calendar,
        IAuditLog audit,
        ICurrentUser user,
        CancellationToken ct)
    {
        if (user.ChurchId is not { } churchId) return Results.Unauthorized();
        var rows = request.Rows ?? [];
        var errors = new List<ImportRowDiagnostic>();
        var warnings = new List<ImportRowDiagnostic>();
        var valid = new List<(int RowNum, InfantBaptismImportRow Row, DateOnly? BirthDate, DateOnly EventDate)>();

        var existingEntries = (await registryDb.SacramentEntries
            .Select(e => e.EntryNumber)
            .ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seenEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var skipped = 0;

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNum = i + 1;
            var r = rows[i];

            if (string.IsNullOrWhiteSpace(r.ChildFullName))
            {
                errors.Add(new(rowNum, "ChildFullName", "REQUIRED", "Child full name (የህፃኑ ሙሉ ስም) is required."));
                continue;
            }

            var (okBirth, birthDate, birthErr) = ParishRegistryHelpers.ResolveOptionalDate(null, r.BirthDate, calendar, "BirthDate");
            if (!okBirth) { errors.Add(new(rowNum, "BirthDate", "INVALID_DATE", birthErr!)); continue; }

            var (okBap, bapDate, bapErr) = ParishRegistryHelpers.ResolveOptionalDate(null, r.BaptismDate, calendar, "BaptismDate");
            if (!okBap || bapDate is null) { errors.Add(new(rowNum, "BaptismDate", "INVALID_DATE", bapErr ?? "Baptism date (የክርስትና ቀን) is required.")); continue; }

            if (birthDate is { } bd && bapDate.Value < bd)
            {
                errors.Add(new(rowNum, "BaptismDate", "DATE_ORDER", "Baptism date cannot precede birth date."));
                continue;
            }

            var entryNo = Clean(r.EntryNumber);
            if (entryNo is not null && (existingEntries.Contains(entryNo) || !seenEntries.Add(entryNo)))
            {
                skipped++;
                warnings.Add(new(rowNum, "EntryNumber", "DUPLICATE_SKIPPED", $"Entry number '{entryNo}' already exists; row skipped."));
                continue;
            }

            valid.Add((rowNum, r, birthDate, bapDate.Value));
        }

        if (dryRun || errors.Count > 0)
        {
            var result = new ImportResultDto("infant-baptisms", dryRun, rows.Count, valid.Count, errors.Count, 0, skipped, errors, warnings);
            return errors.Count > 0 && !dryRun ? Results.UnprocessableEntity(result) : Results.Ok(result);
        }

        var created = 0;
        foreach (var (rowNum, r, birthDate, eventDate) in valid)
        {
            var entryNo = Clean(r.EntryNumber);
            if (entryNo is null)
            {
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(churchId, ParishDocumentTypes.Baptism, eventDate, platformDb, sequences,
                    async number => await registryDb.SacramentEntries.AnyAsync(x => x.EntryNumber == number, ct), ct);
                if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                entryNo = numRes.Number!;
            }

            var (person, matchError) = await FindOrCreatePersonAsync(identityDb, r.ChildFullName!, r.Gender, r.Phone, birthDate, $"B-{entryNo}", ct);
            if (matchError is not null)
            {
                errors.Add(new(rowNum, "ChildFullName", "AMBIGUOUS_PERSON", matchError));
                return Results.UnprocessableEntity(new ImportResultDto("infant-baptisms", false, rows.Count, valid.Count, errors.Count, 0, 0, errors, warnings));
            }

            var entry = new SacramentRegisterEntry
            {
                EntryNumber = entryNo,
                Type = SacramentType.Baptism,
                PersonId = person!.Id,
                EventDate = eventDate,
                ChristianName = Clean(r.ChristianName),
                ConfessorName = Clean(r.ConfessorName),
                ContactPhone = Clean(r.Phone),
                LegacySerialNumber = Clean(r.SerialNumber),
            };
            registryDb.SacramentEntries.Add(entry);
            registryDb.BaptismDetails.Add(new BaptismRegisterDetail
            {
                SacramentEntryId = entry.Id,
                BirthDate = birthDate,
                MotherName = Clean(r.MotherName),
                BirthCertificateNumber = Clean(r.BirthCertificateNumber),
            });
            created++;
        }

        await identityDb.SaveChangesAsync(ct);
        await registryDb.SaveChangesAsync(ct);
        await WriteImportAuditAsync(audit, churchId, "infant-baptisms", request.SourceFileName, rows.Count, created, skipped, ct);

        return Results.Ok(new ImportResultDto("infant-baptisms", false, rows.Count, valid.Count, 0, created, skipped, errors, warnings));
    }

    internal static async Task<IResult> ImportConvertBaptismsAsync(
        ImportBatchRequest<ConvertBaptismImportRow> request,
        bool dryRun,
        ParishRegistryDbContext registryDb,
        IdentityDbContext identityDb,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        IEthiopianCalendar calendar,
        IAuditLog audit,
        ICurrentUser user,
        CancellationToken ct)
    {
        if (user.ChurchId is not { } churchId) return Results.Unauthorized();
        var rows = request.Rows ?? [];
        var errors = new List<ImportRowDiagnostic>();
        var warnings = new List<ImportRowDiagnostic>();
        var valid = new List<(int RowNum, ConvertBaptismImportRow Row, DateOnly EventDate)>();

        var existingEntries = (await registryDb.SacramentEntries
            .Select(e => e.EntryNumber)
            .ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seenEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var skipped = 0;

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNum = i + 1;
            var r = rows[i];

            if (string.IsNullOrWhiteSpace(r.FullName))
            {
                errors.Add(new(rowNum, "FullName", "REQUIRED", "Full name (ሙሉ ስም) is required."));
                continue;
            }

            if (r.Age is < 0 or > 150)
            {
                errors.Add(new(rowNum, "Age", "INVALID_RANGE", "Age must be between 0 and 150."));
                continue;
            }

            var (okDate, bapDate, dateErr) = ParishRegistryHelpers.ResolveOptionalDate(null, r.BaptismDate, calendar, "BaptismDate");
            if (!okDate || bapDate is null)
            {
                errors.Add(new(rowNum, "BaptismDate", "INVALID_DATE", dateErr ?? "Baptism date (የተጠመቁበት ቀን) is required."));
                continue;
            }

            var entryNo = Clean(r.EntryNumber);
            if (entryNo is not null && (existingEntries.Contains(entryNo) || !seenEntries.Add(entryNo)))
            {
                skipped++;
                warnings.Add(new(rowNum, "EntryNumber", "DUPLICATE_SKIPPED", $"Entry number '{entryNo}' already exists; row skipped."));
                continue;
            }

            valid.Add((rowNum, r, bapDate.Value));
        }

        if (dryRun || errors.Count > 0)
        {
            var result = new ImportResultDto("convert-baptisms", dryRun, rows.Count, valid.Count, errors.Count, 0, skipped, errors, warnings);
            return errors.Count > 0 && !dryRun ? Results.UnprocessableEntity(result) : Results.Ok(result);
        }

        var created = 0;
        foreach (var (rowNum, r, eventDate) in valid)
        {
            var entryNo = Clean(r.EntryNumber);
            if (entryNo is null)
            {
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(churchId, ParishDocumentTypes.ConvertBaptism, eventDate, platformDb, sequences,
                    async number => await registryDb.SacramentEntries.AnyAsync(x => x.EntryNumber == number, ct), ct);
                if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                entryNo = numRes.Number!;
            }

            var (person, matchError) = await FindOrCreatePersonAsync(identityDb, r.FullName!, r.Gender, r.Phone, null, $"C-{entryNo}", ct);
            if (matchError is not null)
            {
                errors.Add(new(rowNum, "FullName", "AMBIGUOUS_PERSON", matchError));
                return Results.UnprocessableEntity(new ImportResultDto("convert-baptisms", false, rows.Count, valid.Count, errors.Count, 0, 0, errors, warnings));
            }

            var entry = new SacramentRegisterEntry
            {
                EntryNumber = entryNo,
                Type = SacramentType.AdultConvertBaptism,
                PersonId = person!.Id,
                EventDate = eventDate,
                ChristianName = Clean(r.ChristianName),
                ConfessorName = Clean(r.ConfessorName),
                ContactPhone = Clean(r.Phone),
                LegacySerialNumber = Clean(r.SerialNumber),
            };
            registryDb.SacramentEntries.Add(entry);
            registryDb.ConvertBaptismDetails.Add(new ConvertBaptismRegisterDetail
            {
                SacramentEntryId = entry.Id,
                AgeAtBaptism = r.Age,
                PreviousDenomination = Clean(r.PreviousDenomination),
                City = Clean(r.City),
                SubCity = Clean(r.SubCity),
                Kebele = Clean(r.Kebele),
            });
            created++;
        }

        await identityDb.SaveChangesAsync(ct);
        await registryDb.SaveChangesAsync(ct);
        await WriteImportAuditAsync(audit, churchId, "convert-baptisms", request.SourceFileName, rows.Count, created, skipped, ct);

        return Results.Ok(new ImportResultDto("convert-baptisms", false, rows.Count, valid.Count, 0, created, skipped, errors, warnings));
    }

    internal static async Task<IResult> ImportMarriagesAsync(
        ImportBatchRequest<MarriageImportRow> request,
        bool dryRun,
        ParishRegistryDbContext registryDb,
        IdentityDbContext identityDb,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        IEthiopianCalendar calendar,
        IAuditLog audit,
        ICurrentUser user,
        CancellationToken ct)
    {
        if (user.ChurchId is not { } churchId) return Results.Unauthorized();
        var rows = request.Rows ?? [];
        var errors = new List<ImportRowDiagnostic>();
        var warnings = new List<ImportRowDiagnostic>();
        var valid = new List<(int RowNum, MarriageImportRow Row, DateOnly EventDate)>();

        var existingEntries = (await registryDb.SacramentEntries
            .Select(e => e.EntryNumber)
            .ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seenEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var skipped = 0;

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNum = i + 1;
            var r = rows[i];

            if (string.IsNullOrWhiteSpace(r.GroomName))
            {
                errors.Add(new(rowNum, "GroomName", "REQUIRED", "Groom name (የሙሽራው ስም) is required."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(r.BrideName))
            {
                errors.Add(new(rowNum, "BrideName", "REQUIRED", "Bride name (የሙሽሪት ስም) is required."));
                continue;
            }

            var (okDate, marDate, dateErr) = ParishRegistryHelpers.ResolveOptionalDate(null, r.MarriageDate, calendar, "MarriageDate");
            if (!okDate || marDate is null)
            {
                errors.Add(new(rowNum, "MarriageDate", "INVALID_DATE", dateErr ?? "Marriage date (ጋብቻው የተፈፀመበት ቀን) is required."));
                continue;
            }

            var entryNo = Clean(r.EntryNumber);
            if (entryNo is not null && (existingEntries.Contains(entryNo) || !seenEntries.Add(entryNo)))
            {
                skipped++;
                warnings.Add(new(rowNum, "EntryNumber", "DUPLICATE_SKIPPED", $"Entry number '{entryNo}' already exists; row skipped."));
                continue;
            }

            valid.Add((rowNum, r, marDate.Value));
        }

        if (dryRun || errors.Count > 0)
        {
            var result = new ImportResultDto("marriages", dryRun, rows.Count, valid.Count, errors.Count, 0, skipped, errors, warnings);
            return errors.Count > 0 && !dryRun ? Results.UnprocessableEntity(result) : Results.Ok(result);
        }

        var created = 0;
        foreach (var (rowNum, r, eventDate) in valid)
        {
            var entryNo = Clean(r.EntryNumber);
            if (entryNo is null)
            {
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(churchId, ParishDocumentTypes.Marriage, eventDate, platformDb, sequences,
                    async number => await registryDb.SacramentEntries.AnyAsync(x => x.EntryNumber == number, ct), ct);
                if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                entryNo = numRes.Number!;
            }

            var (groom, groomErr) = await FindOrCreatePersonAsync(identityDb, r.GroomName!, "Male", r.Phone, null, $"MG-{entryNo}", ct);
            if (groomErr is not null)
            {
                errors.Add(new(rowNum, "GroomName", "AMBIGUOUS_PERSON", groomErr));
                return Results.UnprocessableEntity(new ImportResultDto("marriages", false, rows.Count, valid.Count, errors.Count, 0, 0, errors, warnings));
            }

            var (bride, brideErr) = await FindOrCreatePersonAsync(identityDb, r.BrideName!, "Female", null, null, $"MB-{entryNo}", ct);
            if (brideErr is not null)
            {
                errors.Add(new(rowNum, "BrideName", "AMBIGUOUS_PERSON", brideErr));
                return Results.UnprocessableEntity(new ImportResultDto("marriages", false, rows.Count, valid.Count, errors.Count, 0, 0, errors, warnings));
            }

            var entry = new SacramentRegisterEntry
            {
                EntryNumber = entryNo,
                Type = SacramentType.Marriage,
                PersonId = groom!.Id,
                RelatedPersonId = bride!.Id,
                EventDate = eventDate,
                ChristianName = Clean(r.GroomChristianName),
                ConfessorName = Clean(r.ConfessorName),
                ContactPhone = Clean(r.Phone),
                LegacySerialNumber = Clean(r.SerialNumber),
            };
            registryDb.SacramentEntries.Add(entry);
            registryDb.MarriageDetails.Add(new MarriageRegisterDetail
            {
                SacramentEntryId = entry.Id,
                GroomChristianName = Clean(r.GroomChristianName),
                BrideChristianName = Clean(r.BrideChristianName),
                MarriageCertificateNumber = Clean(r.MarriageCertificateNumber),
            });
            created++;
        }

        await identityDb.SaveChangesAsync(ct);
        await registryDb.SaveChangesAsync(ct);
        await WriteImportAuditAsync(audit, churchId, "marriages", request.SourceFileName, rows.Count, created, skipped, ct);

        return Results.Ok(new ImportResultDto("marriages", false, rows.Count, valid.Count, 0, created, skipped, errors, warnings));
    }

    internal static async Task<IResult> ImportDeathsAsync(
        ImportBatchRequest<DeathImportRow> request,
        bool dryRun,
        ParishRegistryDbContext registryDb,
        IdentityDbContext identityDb,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        IEthiopianCalendar calendar,
        IAuditLog audit,
        ICurrentUser user,
        CancellationToken ct)
    {
        if (user.ChurchId is not { } churchId) return Results.Unauthorized();
        var rows = request.Rows ?? [];
        var errors = new List<ImportRowDiagnostic>();
        var warnings = new List<ImportRowDiagnostic>();
        var valid = new List<(int RowNum, DeathImportRow Row, DateOnly DeathDate, DateOnly? BurialDate)>();

        var existingEntries = (await registryDb.SacramentEntries
            .Select(e => e.EntryNumber)
            .ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seenEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var skipped = 0;

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNum = i + 1;
            var r = rows[i];

            if (string.IsNullOrWhiteSpace(r.FullName))
            {
                errors.Add(new(rowNum, "FullName", "REQUIRED", "Deceased name (የሟች ስም) is required."));
                continue;
            }

            if (r.Age is < 0 or > 150)
            {
                errors.Add(new(rowNum, "Age", "INVALID_RANGE", "Age must be between 0 and 150."));
                continue;
            }

            var (okDeath, deathDate, deathErr) = ParishRegistryHelpers.ResolveOptionalDate(null, r.DeathOrBurialDate, calendar, "DeathOrBurialDate");
            if (!okDeath || deathDate is null)
            {
                errors.Add(new(rowNum, "DeathOrBurialDate", "INVALID_DATE", deathErr ?? "Death/burial date (የሞቱበት/የተቀበሩበት ቀን) is required."));
                continue;
            }

            var (okBurial, burialDate, burialErr) = ParishRegistryHelpers.ResolveOptionalDate(null, r.BurialDate, calendar, "BurialDate");
            if (!okBurial)
            {
                errors.Add(new(rowNum, "BurialDate", "INVALID_DATE", burialErr!));
                continue;
            }

            if (burialDate is null)
            {
                warnings.Add(new(rowNum, "BurialDate", "COMBINED_DATE", "Stored date as DeathDate; verify BurialDate separately if different."));
            }

            var entryNo = Clean(r.EntryNumber);
            if (entryNo is not null && (existingEntries.Contains(entryNo) || !seenEntries.Add(entryNo)))
            {
                skipped++;
                warnings.Add(new(rowNum, "EntryNumber", "DUPLICATE_SKIPPED", $"Entry number '{entryNo}' already exists; row skipped."));
                continue;
            }

            valid.Add((rowNum, r, deathDate.Value, burialDate));
        }

        if (dryRun || errors.Count > 0)
        {
            var result = new ImportResultDto("deaths", dryRun, rows.Count, valid.Count, errors.Count, 0, skipped, errors, warnings);
            return errors.Count > 0 && !dryRun ? Results.UnprocessableEntity(result) : Results.Ok(result);
        }

        var created = 0;
        foreach (var (rowNum, r, deathDate, burialDate) in valid)
        {
            var entryNo = Clean(r.EntryNumber);
            if (entryNo is null)
            {
                var numRes = await ParishRegistryHelpers.ReserveNumberAsync(churchId, ParishDocumentTypes.Funeral, deathDate, platformDb, sequences,
                    async number => await registryDb.SacramentEntries.AnyAsync(x => x.EntryNumber == number, ct), ct);
                if (!numRes.Ok) return Results.Problem(detail: numRes.Error, statusCode: numRes.StatusCode);
                entryNo = numRes.Number!;
            }

            var (person, matchError) = await FindOrCreatePersonAsync(identityDb, r.FullName!, r.Gender, null, null, $"D-{entryNo}", ct);
            if (matchError is not null)
            {
                errors.Add(new(rowNum, "FullName", "AMBIGUOUS_PERSON", matchError));
                return Results.UnprocessableEntity(new ImportResultDto("deaths", false, rows.Count, valid.Count, errors.Count, 0, 0, errors, warnings));
            }

            var entry = new SacramentRegisterEntry
            {
                EntryNumber = entryNo,
                Type = SacramentType.Funeral,
                PersonId = person!.Id,
                EventDate = deathDate,
                ChristianName = Clean(r.ChristianName),
                ConfessorName = Clean(r.ConfessorName),
                LegacySerialNumber = Clean(r.SerialNumber),
            };
            registryDb.SacramentEntries.Add(entry);
            registryDb.DeathBurialDetails.Add(new DeathBurialRegisterDetail
            {
                SacramentEntryId = entry.Id,
                AgeAtDeath = r.Age,
                DeathDate = deathDate,
                BurialDate = burialDate,
                CauseOfDeath = Clean(r.CauseOfDeath),
                NextOfKinName = Clean(r.NextOfKinName),
                NextOfKinRelationship = Clean(r.NextOfKinRelationship),
                NextOfKinPhone = Clean(r.NextOfKinPhone),
            });
            created++;
        }

        await identityDb.SaveChangesAsync(ct);
        await registryDb.SaveChangesAsync(ct);
        await WriteImportAuditAsync(audit, churchId, "deaths", request.SourceFileName, rows.Count, created, skipped, ct);

        return Results.Ok(new ImportResultDto("deaths", false, rows.Count, valid.Count, 0, created, skipped, errors, warnings));
    }

    private static async Task<(Person? Person, string? Error)> FindOrCreatePersonAsync(
        IdentityDbContext identityDb,
        string fullName,
        string? gender,
        string? phone,
        DateOnly? dateOfBirth,
        string fallbackCode,
        CancellationToken ct)
    {
        var cleanName = fullName.Trim();
        var cleanPhone = Clean(phone);
        var query = identityDb.People.Where(p => p.FullNameAm == cleanName || p.FullName == cleanName);
        if (cleanPhone is not null)
        {
            query = query.Where(p => p.Phone == cleanPhone);
        }

        var matches = await query.Take(2).ToListAsync(ct);
        if (matches.Count > 1)
        {
            return (null, $"Multiple existing people match '{cleanName}'. Resolve ambiguity before importing.");
        }

        if (matches.Count == 1)
        {
            return (matches[0], null);
        }

        var (first, father, grandfather, display) = ParishRegistryHelpers.SplitName(cleanName);
        var person = new Person
        {
            Code = fallbackCode.Length > 50 ? fallbackCode[..50] : fallbackCode,
            FirstName = first,
            FatherName = father,
            GrandfatherName = grandfather,
            FullName = display,
            FullNameAm = display,
            Gender = Clean(ParishRegistryHelpers.NormalizeGender(gender)),
            Phone = cleanPhone,
            DateOfBirth = dateOfBirth,
        };
        identityDb.People.Add(person);
        return (person, null);
    }

    private static Task WriteImportAuditAsync(
        IAuditLog audit,
        Guid churchId,
        string registerType,
        string? sourceFileName,
        int totalRows,
        int created,
        int skipped,
        CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new { registerType, sourceFileName, totalRows, created, skipped });
        return audit.WriteAsync(
            new AuditRecord("Imported", "ParishRegistry", registerType, churchId, null, null, null, payload),
            ct);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
