namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Ethiopian calendar conversion and utility service. The Ethiopian calendar has 13 months:
/// 12 months of 30 days each, and a 13th month (Pagume) of 5 or 6 days.
/// The Ethiopian New Year is September 11 (or 12 in leap years) in the Gregorian calendar.
/// </summary>
public interface IEthiopianCalendar
{
    /// <summary>
    /// Converts a Gregorian date to its Ethiopian date representation.
    /// </summary>
    DateOnly ToEthiopian(DateOnly gregorian);

    /// <summary>
    /// Converts an Ethiopian date to a Gregorian date.
    /// </summary>
    DateOnly ToGregorian(int ethiopianYear, int ethiopianMonth, int ethiopianDay);

    /// <summary>
    /// Gets the Ethiopian year, month, and day components from a Gregorian date.
    /// </summary>
    (int Year, int Month, int Day) GetEthiopianComponents(DateOnly gregorian);

    /// <summary>
    /// Gets the Ethiopian month name in English or Amharic.
    /// </summary>
    string GetEthiopianMonthName(int month, bool inAmharic = false);

    /// <summary>
    /// Gets the Ethiopian year name (from the traditional 4-year cycle).
    /// </summary>
    string GetEthiopianYearName(int year);

    /// <summary>
    /// Checks if a Gregorian date is an Ethiopian holiday and returns the holiday name.
    /// </summary>
    bool IsEthiopianHoliday(DateOnly gregorian, out string holidayName);

    /// <summary>
    /// Gets the Gregorian date of Ethiopian New Year for a given Ethiopian year.
    /// </summary>
    DateOnly GetEthiopianNewYearGregorian(int ethiopianYear);

    /// <summary>
    /// Gets the start and end Gregorian dates of an Ethiopian fiscal year.
    /// The Ethiopian fiscal year starts on Hamle 1 (approximately July 8).
    /// </summary>
    (DateOnly Start, DateOnly End) GetEthiopianFiscalYear(int ethiopianYear);

    /// <summary>
    /// Determines if an Ethiopian year is a leap year (has 6 days in Pagume).
    /// </summary>
    bool IsEthiopianLeapYear(int ethiopianYear);
}
