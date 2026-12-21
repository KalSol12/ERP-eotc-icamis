using EotcIcamis.Core.Abstractions;

namespace EotcIcamis.UnitTests.Localization;

public class EthiopianCalendarTests
{
    private readonly EthiopianCalendar _calendar = new();

    [Fact]
    public void ToEthiopian_ConvertsGregorianToEthiopian()
    {
        var gregorian = new DateOnly(2026, 9, 11); // Ethiopian New Year 2019
        var ethiopian = _calendar.ToEthiopian(gregorian);

        Assert.Equal(2019, ethiopian.Year);
        Assert.Equal(1, ethiopian.Month);
        Assert.Equal(1, ethiopian.Day);
    }

    [Fact]
    public void ToGregorian_ConvertsEthiopianToGregorian()
    {
        var gregorian = _calendar.ToGregorian(2019, 1, 1);

        Assert.Equal(2026, gregorian.Year);
        Assert.Equal(9, gregorian.Month);
        Assert.Equal(11, gregorian.Day);
    }

    [Fact]
    public void GetEthiopianComponents_ReturnsCorrectComponents()
    {
        var gregorian = new DateOnly(2026, 9, 11);
        var (year, month, day) = _calendar.GetEthiopianComponents(gregorian);

        Assert.Equal(2019, year);
        Assert.Equal(1, month);
        Assert.Equal(1, day);
    }

    [Fact]
    public void GetEthiopianMonthName_ReturnsEnglishName()
    {
        var monthName = _calendar.GetEthiopianMonthName(1, inAmharic: false);
        Assert.Equal("Meskerem", monthName);
    }

    [Fact]
    public void GetEthiopianMonthName_ReturnsAmharicName()
    {
        var monthName = _calendar.GetEthiopianMonthName(1, inAmharic: true);
        Assert.Equal("መስከረም", monthName);
    }

    [Fact]
    public void GetEthiopianYearName_ReturnsCorrectName()
    {
        var yearName = _calendar.GetEthiopianYearName(2019);
        Assert.NotEmpty(yearName);
        Assert.Contains(yearName, new[] { "John", "Matthew", "Mark", "Luke" });
    }

    [Fact]
    public void IsEthiopianLeapYear_DetectsLeapYears()
    {
        Assert.True(_calendar.IsEthiopianLeapYear(2019)); // 2019 % 4 == 3
        Assert.False(_calendar.IsEthiopianLeapYear(2020));
    }

    [Fact]
    public void GetEthiopianNewYearGregorian_ReturnsCorrectDate()
    {
        var newYear = _calendar.GetEthiopianNewYearGregorian(2019);
        Assert.Equal(2026, newYear.Year);
        Assert.Equal(9, newYear.Month);
        Assert.Equal(11, newYear.Day);
    }

    [Fact]
    public void GetEthiopianFiscalYear_ReturnsCorrectRange()
    {
        var (start, end) = _calendar.GetEthiopianFiscalYear(2019);
        Assert.True(start < end);
        Assert.Equal(2019, _calendar.GetEthiopianComponents(start).Year);
    }

    [Fact]
    public void IsEthiopianHoliday_DetectsNewYear()
    {
        var newYear = _calendar.GetEthiopianNewYearGregorian(2019);
        var isHoliday = _calendar.IsEthiopianHoliday(newYear, out var holidayName);

        Assert.True(isHoliday);
        Assert.Equal("Ethiopian New Year (Enkutatash)", holidayName);
    }
}
