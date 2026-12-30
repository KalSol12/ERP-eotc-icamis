namespace EotcIcamis.ParishRegistry.Domain;

/// <summary>Age brackets used by parish statistics and reports.</summary>
public enum ParishAgeGroup
{
    Child = 0,
    Youth = 1,
    Adult = 2,
    Senior = 3,
    Unknown = 4,
}

/// <summary>Pure calculations shared by the registry dashboard, directory and reports.</summary>
public static class ParishRegistryInsights
{
    public const int YouthStartAge = 14;
    public const int AdultStartAge = 25;
    public const int SeniorStartAge = 60;

    /// <summary>Completed years of age on <paramref name="asOf"/>, or null when the date of birth is missing or in the future.</summary>
    public static int? GetAgeYears(DateOnly? dateOfBirth, DateOnly asOf)
    {
        if (dateOfBirth is not { } born || born > asOf)
        {
            return null;
        }

        var years = asOf.Year - born.Year;
        if (asOf < born.AddYears(years))
        {
            years--;
        }

        return years;
    }

    public static ParishAgeGroup GetAgeGroup(DateOnly? dateOfBirth, DateOnly asOf)
    {
        var age = GetAgeYears(dateOfBirth, asOf);
        return age switch
        {
            null => ParishAgeGroup.Unknown,
            < YouthStartAge => ParishAgeGroup.Child,
            < AdultStartAge => ParishAgeGroup.Youth,
            < SeniorStartAge => ParishAgeGroup.Adult,
            _ => ParishAgeGroup.Senior,
        };
    }

    public static string Label(ParishAgeGroup group) => group switch
    {
        ParishAgeGroup.Child => "Children (0-13)",
        ParishAgeGroup.Youth => "Youth (14-24)",
        ParishAgeGroup.Adult => "Adults (25-59)",
        ParishAgeGroup.Senior => "Seniors (60+)",
        _ => "Unknown",
    };

    /// <summary>Normalises a free-text gender value to Male, Female or Unknown.</summary>
    public static string NormalizeGender(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "Unknown";
        }

        return raw.Trim().ToLowerInvariant() switch
        {
            "m" or "male" or "ወ" or "ወንድ" => "Male",
            "f" or "female" or "ሴ" or "ሴት" => "Female",
            _ => "Unknown",
        };
    }
}
