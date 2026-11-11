using System.Globalization;
using Ordinacija.Features.Doctors.Models;
using Ordinacija.Features.MedicalReports.Models;
using Ordinacija.Features.Patients.Models;

namespace Ordinacija.Helpers
{
    /// <summary>
    /// Decides whether a form holds anything different from when it was opened.
    /// A snapshot is taken when the form opens and compared when the user wants to close it.
    /// Null and empty text count as the same, surrounding spaces are ignored, and "01" equals "1".
    /// </summary>
    public static class ChangeDetection
    {
        private const char Separator = '\u001F';

        public static string Snapshot(params object?[] values) =>
            string.Join(Separator, values.Select(Normalize));

        public static bool HasChanged(string baseline, string current) =>
            !string.Equals(baseline, current, StringComparison.Ordinal);

        public static string ForPatient(Patient patient, string? day, string? month, string? year) => Snapshot(
            patient.FirstName,
            patient.LastName,
            patient.PlaceOfBirth,
            patient.Address,
            patient.PhoneNo,
            patient.FathersName,
            patient.FathersOccupation,
            patient.YearOfFathersBirth,
            patient.MothersName,
            patient.MothersOccupation,
            patient.YearOfMothersBirth,
            NumberText(day),
            NumberText(month),
            NumberText(year));

        public static string ForDoctor(Doctor doctor, string? day, string? month, string? year) => Snapshot(
            doctor.FirstName,
            doctor.LastName,
            doctor.PhoneNo,
            NumberText(day),
            NumberText(month),
            NumberText(year));

        public static string ForReport(MedicalReport report, string? doctorText, DateTime? date) => Snapshot(
            doctorText,
            report.Anamneza,
            report.DG,
            report.TH,
            report.Control,
            report.Description,
            date);

        private static string NumberText(string? text)
        {
            var trimmed = (text ?? string.Empty).Trim();
            return int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number.ToString(CultureInfo.InvariantCulture)
                : trimmed;
        }

        private static string Normalize(object? value) => value switch
        {
            null => string.Empty,
            string text => text.Trim(),
            DateTime date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture).Trim(),
            _ => value.ToString()?.Trim() ?? string.Empty
        };
    }
}
