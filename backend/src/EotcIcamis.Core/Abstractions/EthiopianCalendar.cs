namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Implementation of Ethiopian calendar conversions and utilities.
/// The Ethiopian calendar has 13 months: 12 months of 30 days each, and Pagume (13th month)
/// of 5 or 6 days. The Ethiopian New Year is September 11 (or 12 in leap years) in Gregorian.
/// </summary>
public sealed class EthiopianCalendar : IEthiopianCalendar
{
    private static readonly string[] MonthNamesEnglish =
    [
        "Meskerem", "Tikimt", "Hidar", "Tahsas", "Tir", "Yekatit",
        "Megabit", "Miazia", "Genbot", "Sene", "Hamle", "Nehase", "Pagume"
    ];

    private static readonly string[] MonthNamesAmharic =
    [
        "መስከረም", "ጥቅምት", "ኅዳር", "ታኅሣሥ", "ጥር", "የካቲት",
        "መጋቢት", "ሚያዝያ", "ግንቦት", "ሰኔ", "ሐምሌ", "ነሐሴ", "ጳጉሜ"
    ];

    private static readonly string[] YearNames =
    [
        "John", "Matthew", "Mark", "Luke"
    ];

    /// <summary>
    /// Number of days from Ethiopian epoch (August 29, 8 CE in Julian calendar).
    /// Used for conversion calculations.
    /// </summary>
    private const int EthiopianEpochOffset = 1723856;

    public DateOnly ToEthiopian(DateOnly gregorian)
    {
        var (year, month, day) = GetEthiopianComponents(gregorian);
        return new DateOnly(year, month, day);
    }

    public DateOnly ToGregorian(int ethiopianYear, int ethiopianMonth, int ethiopianDay)
    {
        if (ethiopianMonth < 1 || ethiopianMonth > 13)
        {
            throw new ArgumentOutOfRangeException(nameof(ethiopianMonth), "Ethiopian month must be between 1 and 13.");
        }

        var maxDay = ethiopianMonth == 13 && IsEthiopianLeapYear(ethiopianYear) ? 6
                    : ethiopianMonth == 13 ? 5
                    : 30;

        if (ethiopianDay < 1 || ethiopianDay > maxDay)
        {
            throw new ArgumentOutOfRangeException(nameof(ethiopianDay), $"Day must be between 1 and {maxDay} for Ethiopian month {ethiopianMonth}.");
        }

        // Convert Ethiopian to Julian day number
        var jdn = EthiopianToJdn(ethiopianYear, ethiopianMonth, ethiopianDay);

        // Convert Julian day number to Gregorian
        return JdnToGregorian(jdn);
    }

    public (int Year, int Month, int Day) GetEthiopianComponents(DateOnly gregorian)
    {
        // Convert Gregorian to Julian day number
        var jdn = GregorianToJdn(gregorian.Year, gregorian.Month, gregorian.Day);

        // Convert Julian day number to Ethiopian
        return JdnToEthiopian(jdn);
    }

    public string GetEthiopianMonthName(int month, bool inAmharic = false)
    {
        if (month < 1 || month > 13)
        {
            throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 13.");
        }

        return inAmharic ? MonthNamesAmharic[month - 1] : MonthNamesEnglish[month - 1];
    }

    public string GetEthiopianYearName(int year)
    {
        // Ethiopian years follow a 4-year cycle named after the evangelists
        var cycleIndex = (year - 1) % 4;
        return YearNames[cycleIndex];
    }

    public bool IsEthiopianHoliday(DateOnly gregorian, out string holidayName)
    {
        var (ethYear, ethMonth, ethDay) = GetEthiopianComponents(gregorian);

        // Ethiopian New Year (Meskerem 1)
        if (ethMonth == 1 && ethDay == 1)
        {
            holidayName = "Ethiopian New Year (Enkutatash)";
            return true;
        }

        // Ethiopian Christmas (Tahsas 29)
        if (ethMonth == 4 && ethDay == 29)
        {
            holidayName = "Ethiopian Christmas (Genna)";
            return true;
        }

        // Epiphany (Tir 11)
        if (ethMonth == 5 && ethDay == 11)
        {
            holidayName = "Epiphany (Timket)";
            return true;
        }

        // Victory of Adwa (Megabit 23)
        if (ethMonth == 7 && ethDay == 23)
        {
            holidayName = "Victory of Adwa";
            return true;
        }

        // Labor Day (Miazia 1)
        if (ethMonth == 8 && ethDay == 1)
        {
            holidayName = "Labor Day";
            return true;
        }

        // Patriots' Victory Day (Miazia 5)
        if (ethMonth == 8 && ethDay == 5)
        {
            holidayName = "Patriots' Victory Day";
            return true;
        }

        // Downfall of the Derg (Sene 26)
        if (ethMonth == 10 && ethDay == 26)
        {
            holidayName = "Downfall of the Derg";
            return true;
        }

        // Easter (calculated - variable date)
        var easterEthiopian = CalculateEthiopianEaster(ethYear);
        if (ethMonth == easterEthiopian.Month && ethDay == easterEthiopian.Day)
        {
            holidayName = "Ethiopian Easter (Fasika)";
            return true;
        }

        holidayName = string.Empty;
        return false;
    }

    public DateOnly GetEthiopianNewYearGregorian(int ethiopianYear)
    {
        // Ethiopian New Year is Meskerem 1
        return ToGregorian(ethiopianYear, 1, 1);
    }

    public (DateOnly Start, DateOnly End) GetEthiopianFiscalYear(int ethiopianYear)
    {
        // Ethiopian fiscal year starts on Hamle 1 (month 7, day 1)
        var start = ToGregorian(ethiopianYear, 7, 1);

        // Ethiopian fiscal year ends on Sene 30 (month 10, day 30)
        var end = ToGregorian(ethiopianYear, 10, 30);

        return (start, end);
    }

    public bool IsEthiopianLeapYear(int ethiopianYear)
    {
        // Ethiopian leap years occur every 4 years without exception
        return ethiopianYear % 4 == 3;
    }

    #region Conversion Algorithms

    private static int GregorianToJdn(int year, int month, int day)
    {
        var a = (14 - month) / 12;
        var y = year + 4800 - a;
        var m = month + 12 * a - 3;

        return day + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
    }

    private static DateOnly JdnToGregorian(int jdn)
    {
        var a = jdn + 32044;
        var b = (4 * a + 3) / 146097;
        var c = a - 146097 * b / 4;
        var d = (4 * c + 3) / 1461;
        var e = c - 1461 * d / 4;
        var m = (5 * e + 2) / 153;

        var day = e - (153 * m + 2) / 5 + 1;
        var month = m + 3 - 12 * (m / 10);
        var year = 100 * b + d - 4800 + m / 10;

        return new DateOnly(year, month, day);
    }

    private static int EthiopianToJdn(int year, int month, int day)
    {
        // Ethiopian year offset from epoch
        var era = year / 4;
        var yearInEra = year % 4;

        // Days in full eras (4 Ethiopian years = 1461 days)
        var daysFromEras = era * 1461;

        // Days in years within current era
        var daysFromYears = yearInEra * 365;

        // Days in months before current month
        var daysFromMonths = (month - 1) * 30;

        // Add the day
        var totalDays = EthiopianEpochOffset + daysFromEras + daysFromYears + daysFromMonths + day - 1;

        return totalDays;
    }

    private static (int Year, int Month, int Day) JdnToEthiopian(int jdn)
    {
        var daysSinceEpoch = jdn - EthiopianEpochOffset;

        // Calculate era (4-year cycles). Each era is 1461 days: four 365-day years plus one leap
        // day, which EthiopianToJdn folds into the era rather than into an individual year.
        var era = daysSinceEpoch / 1461;
        var daysInEra = daysSinceEpoch % 1461;

        // The final day of an era (index 1460) is Pagume 6 of its fourth year, so the year within
        // the era is the division by 365 capped at 3; a bare division would report year 4.
        var yearInEra = Math.Min(daysInEra / 365, 3);
        var dayOfYear = daysInEra - yearInEra * 365;

        var year = era * 4 + yearInEra;

        // Calculate month (each month has 30 days)
        var month = dayOfYear / 30 + 1;
        var day = dayOfYear % 30 + 1;

        return (year, month, day);
    }

    private static (int Month, int Day) CalculateEthiopianEaster(int ethiopianYear)
    {
        // Ethiopian Easter follows the Orthodox calculation
        // This is a simplified approximation - for production use a proper Orthodox Easter calculator
        // The calculation is complex and depends on the Paschal full moon

        // Approximate Ethiopian Easter falls between Tahsas 28 and Tir 3
        // This is a placeholder - implement proper Orthodox Easter calculation for production
        var gregorianYear = ethiopianYear + 7; // Ethiopian year is ~7-8 years behind Gregorian

        // Simple approximation (replace with proper Orthodox calculation)
        var easterGregorian = new DateOnly(gregorianYear, 4, 4); // Approximate

        var (ethMonth, ethDay) = GetEthiopianComponentsInternal(easterGregorian);
        return (ethMonth, ethDay);
    }

    private static (int Month, int Day) GetEthiopianComponentsInternal(DateOnly gregorian)
    {
        var jdn = GregorianToJdn(gregorian.Year, gregorian.Month, gregorian.Day);
        var (year, month, day) = JdnToEthiopian(jdn);
        return (month, day);
    }

    #endregion
}
