using Ordinacija.Features.Doctors.Models;
using Ordinacija.Features.MedicalReports.Models;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Helpers;
using System.Globalization;

namespace Ordinacija.Extensions
{
    /// <summary>
    /// Conversions between the database rows (*Dbo, Pantheon column names) and the models the screens use.
    /// Written out by hand: every field is visible here, and nothing is matched by name behind the scenes.
    /// </summary>
    public static class ModelMapping
    {
        // ---------- patients

        public static Patient ToPatient(this PatientDbo dbo) => new()
        {
            AcSubject = dbo.AcSubject,
            FirstName = FirstNameOf(dbo.AcName2),
            LastName = LastNameOf(dbo.AcName2),
            DateOfBirth = BirthDateParser.Parse(dbo.AdBirthDate),
            Address = dbo.AcAddress,
            PlaceOfBirth = dbo.AcFieldSA,
            PhoneNo = dbo.AcFieldSC,
            FathersName = dbo.AcFieldSD,
            FathersOccupation = dbo.AcFieldSE,
            YearOfFathersBirth = dbo.AcFieldSF,
            MothersName = dbo.AcFieldSG,
            MothersOccupation = dbo.AcFieldSH,
            YearOfMothersBirth = dbo.AcFieldSI,
        };

        public static PatientDbo ToDbo(this Patient patient) => new()
        {
            AcSubject = patient.AcSubject,
            AcName2 = patient.FirstName + " " + patient.LastName,
            AcAddress = patient.Address,
            AdBirthDate = patient.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            AcFieldSA = patient.PlaceOfBirth,
            AcFieldSC = patient.PhoneNo,
            AcFieldSD = patient.FathersName,
            AcFieldSE = patient.FathersOccupation,
            AcFieldSF = patient.YearOfFathersBirth,
            AcFieldSG = patient.MothersName,
            AcFieldSH = patient.MothersOccupation,
            AcFieldSI = patient.YearOfMothersBirth,
        };

        // ---------- doctors

        public static Doctor ToDoctor(this DoctorDbo dbo) => new()
        {
            Id = dbo.AcSubject,
            FirstName = FirstNameOf(dbo.AcName2),
            LastName = LastNameOf(dbo.AcName2),
            DateOfBirth = BirthDateParser.Parse(dbo.AdBirthDate),
            PhoneNo = dbo.AcFieldSC,
        };

        public static DoctorDbo ToDbo(this Doctor doctor) => new()
        {
            AcSubject = doctor.Id,
            AcName2 = $"{doctor.FirstName} {doctor.LastName}",
            AdBirthDate = doctor.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            AcFieldSC = doctor.PhoneNo,
        };

        // ---------- reports

        public static MedicalReport ToReport(this MedicalReportDbo dbo) => new()
        {
            ReportId = dbo.AcNalaz,
            PatientId = dbo.AcSubject,
            DoctorId = dbo.AcLekar,
            DoctorName = dbo.DoctorName,
            DateOfReport = dbo.AdDate,
            Description = dbo.AcDescription,
            DG = dbo.AcDG,
            TH = dbo.AcTH,
            Control = dbo.AcKontrola,
            Anamneza = dbo.Anamneza,
        };

        public static MedicalReportDbo ToDbo(this MedicalReport report) => new()
        {
            AcNalaz = report.ReportId,
            AcSubject = report.PatientId,
            AcLekar = report.DoctorId,
            DoctorName = report.DoctorName,
            AdDate = report.DateOfReport,
            AcDescription = report.Description,
            AcDG = report.DG,
            AcTH = report.TH,
            AcKontrola = report.Control,
            Anamneza = report.Anamneza,
        };

        // ---------- names: the database keeps "FirstName LastName" in one column

        /// <summary>The first word is the first name.</summary>
        public static string FirstNameOf(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return string.Empty;

            return fullName.Split(' ').First();
        }

        /// <summary>Everything after the first word is the last name.</summary>
        public static string LastNameOf(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return string.Empty;

            var parts = fullName.Split(' ');
            return parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : string.Empty;
        }
    }
}
