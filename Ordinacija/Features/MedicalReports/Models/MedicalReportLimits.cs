namespace Ordinacija.Features.MedicalReports.Models
{
    /// <summary>A text field of a report that has more characters than the database column allows.</summary>
    public record TooLongField(string Name, int Length, int Max)
    {
        public int Excess => Length - Max;
    }

    /// <summary>
    /// How many characters the text fields of a report may hold. The numbers match the columns of
    /// _css_Nalaz (see alter-nalaz-text-length.sql in the repository root); a longer text would be rejected by the
    /// database when the report is saved, so it is checked first and the user is told what to shorten.
    /// Anamneza (varchar(MAX)) and Opis (text) have no practical limit.
    /// </summary>
    public static class MedicalReportLimits
    {
        public const int Dijagnoza = 2000;
        public const int Terapija = 2000;
        public const int Kontrola = 2000;

        public static IReadOnlyList<TooLongField> FindTooLongFields(MedicalReport report)
        {
            var result = new List<TooLongField>();

            Check(result, "Dijagnoza", report.DG, Dijagnoza);
            Check(result, "Terapija", report.TH, Terapija);
            Check(result, "Kontrola", report.Control, Kontrola);

            return result;
        }

        /// <summary>The message shown to the user, naming each field and how far over the limit it is.</summary>
        public static string Describe(IEnumerable<TooLongField> fields)
        {
            var lines = fields.Select(f =>
                $"- {f.Name}: uneto je {f.Length} znakova, a dozvoljeno je do {f.Max} (višak: {f.Excess}).");

            return "Neka polja su predugačka. Skratite tekst pa ponovo sačuvajte nalaz:\n\n"
                   + string.Join("\n", lines);
        }

        private static void Check(List<TooLongField> result, string name, string? text, int max)
        {
            // Length counts characters the same way the database does (a line break is two characters).
            var length = text?.Length ?? 0;
            if (length > max)
                result.Add(new TooLongField(name, length, max));
        }
    }
}
