using System.Globalization;

namespace Ordinacija.Helpers
{
    /// <summary>
    /// Reads the birth date column, which is plain text in the database. The application writes "yyyy-MM-dd",
    /// but rows entered by hand or by older tools can hold other shapes or nothing at all. A row that cannot be read
    /// must not stop the whole patient list from loading, so it gets <see cref="Unknown"/> instead of an error.
    /// </summary>
    public static class BirthDateParser
    {
        /// <summary>The date given to a row whose birth date is empty or unreadable.</summary>
        public static readonly DateTime Unknown = DateTime.MinValue;

        private static readonly string[] Formats =
        {
            "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss",
            "dd.MM.yyyy.", "dd.MM.yyyy", "d.M.yyyy.", "d.M.yyyy",
            "dd/MM/yyyy", "d/M/yyyy"
        };

        public static DateTime Parse(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Unknown;

            // Fixed formats and the invariant culture on purpose: "07.03.1985." is the 7th of March,
            // whatever the regional settings of the PC are.
            return DateTime.TryParseExact(text.Trim(), Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date
                : Unknown;
        }
    }
}
