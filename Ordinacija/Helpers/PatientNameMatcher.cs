using System.Globalization;
using System.Text;

namespace Ordinacija.Helpers
{
    /// <summary>
    /// Matches a typed search against a patient's full name.
    /// Every typed word must appear somewhere in the name, in any order, ignoring case and diacritics
    /// (c finds ć and č, s finds š, z finds ž, dj finds đ).
    /// </summary>
    public static class PatientNameMatcher
    {
        public static bool Matches(string? fullName, string? query)
        {
            var words = Words(query);
            if (words.Count == 0)
                return true;

            var name = Normalize(fullName);
            return words.All(word => name.Contains(word, StringComparison.Ordinal));
        }

        public static IReadOnlyList<string> Words(string? query) =>
            Normalize(query)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        public static string Normalize(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var lower = text.Trim().ToLowerInvariant().Replace("đ", "dj");
            var decomposed = lower.Normalize(NormalizationForm.FormD);

            var builder = new StringBuilder(decomposed.Length);
            foreach (var ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    builder.Append(ch);
            }

            return builder.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
