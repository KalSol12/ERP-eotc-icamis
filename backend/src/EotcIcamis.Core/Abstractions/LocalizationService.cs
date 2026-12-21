using System.Globalization;

namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Implementation of localization service for Ethiopian and Gregorian calendar formatting.
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    private readonly IEthiopianCalendar _ethiopianCalendar;

    private static readonly string[] GregorianMonthNamesAmharic =
    [
        "ጃንዋሪ", "ፌብሩወሪ", "ማርች", "ኤፕሪል", "ሜይ", "ጁን",
        "ጁላይ", "ኦገስት", "ሴፕቴምበር", "ኦክቶበር", "ኖቬምበር", "ዲሴምበር"
    ];

    private static readonly string[] DayNamesAmharic =
    [
        "እሑድ", "ሰኞ", "ማክሰኞ", "ረቡዕ", "ሐሙስ", "ዓርብ", "ቅዳሜ"
    ];

    public LocalizationService(IEthiopianCalendar ethiopianCalendar)
    {
        _ethiopianCalendar = ethiopianCalendar;
    }

    public string FormatDate(DateOnly date, bool useEthiopianCalendar = false, bool inAmharic = false)
    {
        if (useEthiopianCalendar)
        {
            var (year, month, day) = _ethiopianCalendar.GetEthiopianComponents(date);
            var monthName = _ethiopianCalendar.GetEthiopianMonthName(month, inAmharic);
            return inAmharic
                ? $"{day} {monthName} {year}"
                : $"{monthName} {day}, {year}";
        }

        var culture = inAmharic ? new CultureInfo("am-ET") : CultureInfo.InvariantCulture;
        return date.ToString("MMMM d, yyyy", culture);
    }

    public string FormatDateRange(DateOnly start, DateOnly end, bool useEthiopianCalendar = false, bool inAmharic = false)
    {
        var startFormatted = FormatDate(start, useEthiopianCalendar, inAmharic);
        var endFormatted = FormatDate(end, useEthiopianCalendar, inAmharic);

        return inAmharic
            ? $"ከ {startFormatted} እስከ {endFormatted}"
            : $"{startFormatted} - {endFormatted}";
    }

    public string GetMonthName(int month, bool inAmharic = false)
    {
        if (month < 1 || month > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");
        }

        if (inAmharic)
        {
            return GregorianMonthNamesAmharic[month - 1];
        }

        return CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);
    }

    public string GetDayOfWeekName(DayOfWeek dayOfWeek, bool inAmharic = false)
    {
        if (inAmharic)
        {
            return DayNamesAmharic[(int)dayOfWeek];
        }

        return CultureInfo.InvariantCulture.DateTimeFormat.GetDayName(dayOfWeek);
    }
}
