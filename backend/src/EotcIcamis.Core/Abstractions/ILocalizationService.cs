namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Localization service for formatting dates and text in different locales.
/// Supports Ethiopian and Gregorian calendar formats with Amharic localization.
/// </summary>
public interface ILocalizationService
{
    /// <summary>
    /// Formats a Gregorian date for display, optionally in Ethiopian calendar format.
    /// </summary>
    string FormatDate(DateOnly date, bool useEthiopianCalendar = false, bool inAmharic = false);

    /// <summary>
    /// Formats a date range for display.
    /// </summary>
    string FormatDateRange(DateOnly start, DateOnly end, bool useEthiopianCalendar = false, bool inAmharic = false);

    /// <summary>
    /// Gets the localized month name for a Gregorian month.
    /// </summary>
    string GetMonthName(int month, bool inAmharic = false);

    /// <summary>
    /// Gets the localized day of week name.
    /// </summary>
    string GetDayOfWeekName(DayOfWeek dayOfWeek, bool inAmharic = false);
}
