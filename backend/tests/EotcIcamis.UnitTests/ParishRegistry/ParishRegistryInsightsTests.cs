using EotcIcamis.ParishRegistry.Domain;

namespace EotcIcamis.UnitTests.ParishRegistry;

public class ParishRegistryInsightsTests
{
    [Theory]
    [InlineData(2026, 12, 29, 29)]
    [InlineData(2026, 12, 30, 29)]
    [InlineData(2026, 12, 31, 30)]
    public void AgeIsNotReachedUntilTheBirthday(int year, int month, int day, int expected)
    {
        var born = new DateOnly(1996, 12, 31);
        var asOf = new DateOnly(year, month, day);
        Assert.Equal(expected, ParishRegistryInsights.GetAgeYears(born, asOf));
    }

    [Fact]
    public void FutureOrMissingBirthDateHasNoAge()
    {
        var today = new DateOnly(2026, 12, 30);
        Assert.Null(ParishRegistryInsights.GetAgeYears(null, today));
        Assert.Null(ParishRegistryInsights.GetAgeYears(today.AddDays(1), today));
        Assert.Equal(0, ParishRegistryInsights.GetAgeYears(today, today));
    }

    [Theory]
    [InlineData(0, ParishAgeGroup.Child)]
    [InlineData(13, ParishAgeGroup.Child)]
    [InlineData(14, ParishAgeGroup.Youth)]
    [InlineData(24, ParishAgeGroup.Youth)]
    [InlineData(25, ParishAgeGroup.Adult)]
    [InlineData(59, ParishAgeGroup.Adult)]
    [InlineData(60, ParishAgeGroup.Senior)]
    [InlineData(95, ParishAgeGroup.Senior)]
    public void AgeGroupsFollowParishBrackets(int age, ParishAgeGroup expected)
    {
        var today = new DateOnly(2026, 12, 30);
        var born = today.AddYears(-age);
        Assert.Equal(expected, ParishRegistryInsights.GetAgeGroup(born, today));
    }

    [Fact]
    public void MissingBirthDateIsUnknownAgeGroup()
    {
        Assert.Equal(ParishAgeGroup.Unknown, ParishRegistryInsights.GetAgeGroup(null, new DateOnly(2026, 12, 30)));
    }

    [Theory]
    [InlineData("Male", "Male")]
    [InlineData("m", "Male")]
    [InlineData("ወንድ", "Male")]
    [InlineData("Female", "Female")]
    [InlineData("F", "Female")]
    [InlineData("ሴት", "Female")]
    [InlineData(null, "Unknown")]
    [InlineData("", "Unknown")]
    [InlineData("other", "Unknown")]
    public void GenderLabelsAreNormalised(string? raw, string expected)
    {
        Assert.Equal(expected, ParishRegistryInsights.NormalizeGender(raw));
    }

    [Fact]
    public void AgeGroupLabelsAreStable()
    {
        Assert.Equal("Children (0-13)", ParishRegistryInsights.Label(ParishAgeGroup.Child));
        Assert.Equal("Youth (14-24)", ParishRegistryInsights.Label(ParishAgeGroup.Youth));
        Assert.Equal("Adults (25-59)", ParishRegistryInsights.Label(ParishAgeGroup.Adult));
        Assert.Equal("Seniors (60+)", ParishRegistryInsights.Label(ParishAgeGroup.Senior));
        Assert.Equal("Unknown", ParishRegistryInsights.Label(ParishAgeGroup.Unknown));
    }

    [Fact]
    public void ConfessorChangeIsReadFromAuditSnapshots()
    {
        const string oldJson = "{\"confessorPersonId\":\"11111111-1111-1111-1111-111111111111\",\"confessorName\":\"Melake Genet\"}";
        const string newJson = "{\"confessorPersonId\":null,\"confessorName\":\"Abba Tesfaye\"}";

        var change = ParishRegistryInsights.ReadConfessorChange(oldJson, newJson);

        Assert.Equal("Melake Genet", change.FromName);
        Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), change.FromPersonId);
        Assert.Equal("Abba Tesfaye", change.ToName);
        Assert.Null(change.ToPersonId);
    }

    [Fact]
    public void ConfessorChangeHandlesInitialAssignmentClearingAndMalformedSnapshots()
    {
        var initial = ParishRegistryInsights.ReadConfessorChange(
            null,
            "{\"confessorPersonId\":\"22222222-2222-2222-2222-222222222222\",\"confessorName\":null}");
        Assert.Null(initial.FromName);
        Assert.Null(initial.FromPersonId);
        Assert.Null(initial.ToName);
        Assert.Equal(Guid.Parse("22222222-2222-2222-2222-222222222222"), initial.ToPersonId);

        var cleared = ParishRegistryInsights.ReadConfessorChange(
            "{\"confessorPersonId\":null,\"confessorName\":\"Abba Tesfaye\"}",
            "{\"confessorPersonId\":null,\"confessorName\":null}");
        Assert.Equal("Abba Tesfaye", cleared.FromName);
        Assert.Null(cleared.ToName);

        var malformed = ParishRegistryInsights.ReadConfessorChange("not json", "[]");
        Assert.Null(malformed.FromName);
        Assert.Null(malformed.FromPersonId);
        Assert.Null(malformed.ToName);
        Assert.Null(malformed.ToPersonId);
    }
}
