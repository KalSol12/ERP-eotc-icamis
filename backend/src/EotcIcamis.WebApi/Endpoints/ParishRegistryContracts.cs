using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.ParishRegistry.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static class ParishDocumentTypes
{
    public const string Household = "PARISH_HOUSEHOLD";
    public const string Member = "PARISH_MEMBER";
    public const string Baptism = "SACRAMENT_BAPTISM";
    public const string ConvertBaptism = "SACRAMENT_CONVERT";
    public const string Marriage = "SACRAMENT_MARRIAGE";
    public const string Funeral = "SACRAMENT_FUNERAL";
    public const string Catechumen = "SACRAMENT_CATECHUMEN";

    public static string ForSacrament(SacramentType type) => type switch
    {
        SacramentType.Baptism => Baptism,
        SacramentType.AdultConvertBaptism => ConvertBaptism,
        SacramentType.Marriage => Marriage,
        SacramentType.Funeral => Funeral,
        SacramentType.CatechumenEntry => Catechumen,
        _ => Baptism,
    };

    public static string PrefixFor(string documentType) => documentType switch
    {
        Household => "HH-",
        Member => "PM-",
        Baptism => "BAP-",
        ConvertBaptism => "CNV-",
        Marriage => "MAR-",
        Funeral => "BUR-",
        Catechumen => "CAT-",
        _ => "PR-",
    };
}

public sealed record EthiopianDateDto(int Year, int Month, int Day, string? FormattedAm = null);

public sealed record DualDateInput(DateOnly? Gregorian, EthiopianDateDto? Ethiopian);

public sealed record DualDateDto(DateOnly Gregorian, EthiopianDateDto Ethiopian);

public sealed record MemberProfileInput(
    string? ChristianName,
    MaritalStatus MaritalStatus,
    Guid? ConfessorPersonId,
    string? ConfessorName,
    string? EducationLevel,
    string? FieldOfStudy,
    string? Occupation,
    string? City,
    string? SubCity,
    string? Kebele,
    string? SecondaryPhone,
    int? LegacyFamilySize);

/// <summary>Read-only view of a registry member: the person, their membership, and their parish profile.</summary>
public sealed record MemberProfileResponse(
    Guid PersonId,
    string Code,
    string FullName,
    string? FullNameAm,
    string? Gender,
    string? Phone,
    string? Email,
    string? NationalId,
    DateOnly? DateOfBirth,
    string? ChristianName,
    MaritalStatus MaritalStatus,
    Guid? ConfessorPersonId,
    string? ConfessorName,
    string? EducationLevel,
    string? FieldOfStudy,
    string? Occupation,
    string? City,
    string? SubCity,
    string? Kebele,
    string? SecondaryPhone,
    int? LegacyFamilySize);

public sealed record BaptismDetailRequest(
    DateOnly? BirthDate,
    DualDateInput? BirthDateInput,
    Guid? MotherPersonId,
    string? MotherName,
    string? BirthCertificateNumber);

public sealed record ConvertBaptismDetailRequest(
    int? AgeAtBaptism,
    string? PreviousDenomination,
    string? City,
    string? SubCity,
    string? Kebele);

public sealed record MarriageDetailRequest(
    string? GroomChristianName,
    string? BrideChristianName,
    string? MarriageCertificateNumber);

public sealed record DeathBurialDetailRequest(
    int? AgeAtDeath,
    DateOnly? DeathDate,
    DualDateInput? DeathDateInput,
    DateOnly? BurialDate,
    DualDateInput? BurialDateInput,
    string? CauseOfDeath,
    string? NextOfKinName,
    string? NextOfKinRelationship,
    string? NextOfKinPhone);

public sealed record HouseholdResponse(
    Guid Id,
    string HouseholdNumber,
    string Name,
    Guid? HeadOfHouseholdPersonId,
    string? Address,
    string? City,
    string? SubCity,
    string? Kebele,
    string? Phone,
    bool IsActive,
    int MemberCount,
    string? HeadName = null);

public sealed record SacramentEntryResponse(
    Guid Id,
    string EntryNumber,
    SacramentType Type,
    Guid PersonId,
    Guid? RelatedPersonId,
    Guid? HouseholdId,
    DateOnly EventDate,
    DualDateDto EventDateDual,
    string? Location,
    string? Officiant,
    string? ChristianName,
    Guid? ConfessorPersonId,
    string? ConfessorName,
    string? ContactPhone,
    string? LegacySerialNumber,
    Guid? CorrectsEntryId,
    string? CorrectionReason,
    string? Notes,
    DateTimeOffset CreatedAtUtc,
    BaptismRegisterDetail? BaptismDetail,
    ConvertBaptismRegisterDetail? ConvertBaptismDetail,
    MarriageRegisterDetail? MarriageDetail,
    DeathBurialRegisterDetail? DeathBurialDetail,
    string? PersonName = null,
    string? RelatedPersonName = null);

public static class ParishRegistryHelpers
{
    public static DualDateDto ToDualDate(DateOnly gregorian, IEthiopianCalendar calendar)
    {
        var (year, month, day) = calendar.GetEthiopianComponents(gregorian);
        var monthAm = calendar.GetEthiopianMonthName(month, inAmharic: true);
        return new DualDateDto(gregorian, new EthiopianDateDto(year, month, day, $"{day} {monthAm} {year}"));
    }

    public static (bool Ok, DateOnly? Date, string? Error) ResolveOptionalDate(
        DateOnly? directDate,
        DualDateInput? dualInput,
        IEthiopianCalendar calendar,
        string fieldLabel)
    {
        if (dualInput is null)
        {
            return (true, directDate, null);
        }

        DateOnly? fromEthiopian = null;
        if (dualInput.Ethiopian is { } eth)
        {
            try
            {
                fromEthiopian = calendar.ToGregorian(eth.Year, eth.Month, eth.Day);
            }
            catch (ArgumentOutOfRangeException)
            {
                return (false, null, $"{fieldLabel}: invalid Ethiopian date {eth.Year}-{eth.Month}-{eth.Day}.");
            }
        }

        if (dualInput.Gregorian is { } g && fromEthiopian is { } e && g != e)
        {
            return (false, null, $"{fieldLabel}: Gregorian date ({g:yyyy-MM-dd}) does not match Ethiopian date.");
        }

        var resolved = dualInput.Gregorian ?? fromEthiopian ?? directDate;
        return (true, resolved, null);
    }

    public static Task<(bool Ok, string? Number, string? Error, int StatusCode)> ReserveNumberAsync(
        Guid churchId,
        string documentType,
        DateOnly referenceDate,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        CancellationToken ct) =>
        ReserveNumberAsync(churchId, documentType, referenceDate, platformDb, sequences, null, ct);

    /// <summary>
    /// Reserves the next document number. A sequence restarts at 1 for every fiscal period, so a number
    /// issued in an earlier period can already be in use; <paramref name="isNumberTaken"/> lets the
    /// caller skip those numbers instead of failing on the unique constraint.
    /// </summary>
    public static async Task<(bool Ok, string? Number, string? Error, int StatusCode)> ReserveNumberAsync(
        Guid churchId,
        string documentType,
        DateOnly referenceDate,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        Func<string, Task<bool>>? isNumberTaken,
        CancellationToken ct)
    {
        var period = await platformDb.FiscalPeriods
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                p => p.ChurchId == churchId && p.StartDate <= referenceDate && p.EndDate >= referenceDate,
                ct);

        if (period is null)
        {
            return (false, null, $"No fiscal period covers {referenceDate:yyyy-MM-dd}. Create an open fiscal period or provide a document number explicitly.", 409);
        }

        if (!period.IsOpenForPosting)
        {
            return (false, null, $"Fiscal period '{period.Name}' is {period.State} and is not open for numbering.", 409);
        }

        var existing = await sequences.PeekAsync(churchId, documentType, period.Id, ct);
        if (existing is null)
        {
            await sequences.ConfigureAsync(churchId, documentType, period.Id, ParishDocumentTypes.PrefixFor(documentType), 4, 1, ct);
        }

        const int maxAttempts = 1000;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var number = await sequences.NextAsync(churchId, documentType, period.Id, ct);
            if (isNumberTaken is null || !await isNumberTaken(number))
            {
                return (true, number, null, 200);
            }
        }

        return (false, null, $"No free {documentType} number could be reserved in fiscal period '{period.Name}'. Check the document sequence in the Platform module.", 409);
    }

    public static string NormalizeGender(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var trimmed = raw.Trim();
        return trimmed.ToLowerInvariant() switch
        {
            "m" or "male" or "ወ" or "ወንድ" => "Male",
            "f" or "female" or "ሴ" or "ሴት" => "Female",
            _ => trimmed,
        };
    }

    public static MaritalStatus ParseMaritalStatus(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return MaritalStatus.Unknown;
        var trimmed = raw.Trim();
        return trimmed.ToLowerInvariant() switch
        {
            "single" or "unmarried" or "ያላገባ" or "ያላገባች" => MaritalStatus.Single,
            "married" or "ያገባ" or "ያገባች" => MaritalStatus.Married,
            "widowed" or "ባል/ሚስት የሞተበት" or "መበለት" => MaritalStatus.Widowed,
            "divorced" or "የተፋታ" or "የተፋታች" => MaritalStatus.Divorced,
            "monastic" or "መነኩሴ" or "ምንኩስና" => MaritalStatus.Monastic,
            _ when Enum.TryParse<MaritalStatus>(trimmed, ignoreCase: true, out var parsed) => parsed,
            _ => MaritalStatus.Unknown,
        };
    }

    public static (string FirstName, string? FatherName, string? GrandfatherName, string FullName) SplitName(string fullName)
    {
        var clean = fullName.Trim();
        var parts = clean.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var first = parts.Length > 0 ? parts[0] : clean;
        var father = parts.Length > 1 ? parts[1] : null;
        var grandfather = parts.Length > 2 ? string.Join(' ', parts.Skip(2)) : null;
        return (first, father, grandfather, clean);
    }
}
