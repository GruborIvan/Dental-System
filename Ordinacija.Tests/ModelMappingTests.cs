using Ordinacija.Extensions;
using Ordinacija.Features.Doctors.Models;
using Ordinacija.Features.MedicalReports.Models;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Helpers;

namespace Ordinacija.Tests
{
    public class ModelMappingTests
    {
        [Theory]
        [InlineData("Marko Petrović", "Marko", "Petrović")]
        [InlineData("Ana Marija Kovač", "Ana", "Marija Kovač")]
        [InlineData("Samoime", "Samoime", "")]
        [InlineData("", "", "")]
        [InlineData("   ", "", "")]
        [InlineData(null, "", "")]
        public void TheNameColumnIsSplitAtTheFirstSpace(string? full, string first, string last)
        {
            Assert.Equal(first, ModelMapping.FirstNameOf(full));
            Assert.Equal(last, ModelMapping.LastNameOf(full));
        }

        [Fact]
        public void Patient_SurvivesTheRoundTripThroughTheDatabaseRow()
        {
            var patient = new Patient
            {
                AcSubject = "000012", FirstName = "Šćepan", LastName = "Đurđević-Čolić",
                DateOfBirth = new DateTime(2015, 3, 12), Address = "Ulica 1", PlaceOfBirth = "Niš", PhoneNo = "064 123",
                FathersName = "Otac", FathersOccupation = "Zanat", YearOfFathersBirth = 1980,
                MothersName = "Majka", MothersOccupation = "Posao", YearOfMothersBirth = 1985,
            };

            var row = patient.ToDbo();
            var back = row.ToPatient();

            Assert.Equal("Šćepan Đurđević-Čolić", row.AcName2);
            Assert.Equal("2015-03-12", row.AdBirthDate);
            Assert.Equal("Zanat", row.AcFieldSE);
            Assert.Equal("Posao", row.AcFieldSH);
            Assert.Equal(patient.FullName, back.FullName);
            Assert.Equal(patient.DateOfBirth, back.DateOfBirth);
            Assert.Equal(1980, back.YearOfFathersBirth);
            Assert.Equal(1985, back.YearOfMothersBirth);
            Assert.Equal("Otac", back.FathersName);
            Assert.Equal("Majka", back.MothersName);
            Assert.Equal("Zanat", back.FathersOccupation);
            Assert.Equal("Posao", back.MothersOccupation);
            Assert.Equal("Niš", back.PlaceOfBirth);
            Assert.Equal("064 123", back.PhoneNo);
            Assert.Equal("Ulica 1", back.Address);
            Assert.Equal("000012", back.AcSubject);
        }

        [Fact]
        public void Patient_WithAnUnreadableDate_GetsTheUnknownDate()
        {
            var row = new PatientDbo { AcSubject = "000001", AcName2 = "Ana Anić", AdBirthDate = "nepoznato" };

            Assert.Equal(BirthDateParser.Unknown, row.ToPatient().DateOfBirth);
        }

        [Fact]
        public void BirthDateIsWrittenTheSameWhateverTheCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("sr-Latn-RS");
                var row = new Patient { FirstName = "A", LastName = "B", DateOfBirth = new DateTime(2001, 2, 3) }.ToDbo();
                Assert.Equal("2001-02-03", row.AdBirthDate);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Doctor_SurvivesTheRoundTripThroughTheDatabaseRow()
        {
            var doctor = new Doctor
            {
                Id = "000007", FirstName = "Jelena", LastName = "Doktorić",
                DateOfBirth = new DateTime(1980, 5, 6), PhoneNo = "011 555",
            };

            var row = doctor.ToDbo();
            var back = row.ToDoctor();

            Assert.Equal("Jelena Doktorić", row.AcName2);
            Assert.Equal("000007", row.AcSubject);
            Assert.Equal("011 555", row.AcFieldSC);
            Assert.Equal(doctor.Id, back.Id);
            Assert.Equal(doctor.FullName, back.FullName);
            Assert.Equal(doctor.DateOfBirth, back.DateOfBirth);
            Assert.Equal(doctor.PhoneNo, back.PhoneNo);
        }

        [Fact]
        public void Report_SurvivesTheRoundTripThroughTheDatabaseRow()
        {
            var report = new MedicalReport
            {
                ReportId = "000003", PatientId = "000001", DoctorId = "000007", DoctorName = "Jelena Doktorić",
                DateOfReport = new DateTime(2026, 11, 10), Description = "Opis", DG = "Dijagnoza", TH = "Terapija",
                Control = "Kontrola", Anamneza = "Anamneza",
            };

            var row = report.ToDbo();
            var back = row.ToReport();

            Assert.Equal("000003", row.AcNalaz);
            Assert.Equal("000001", row.AcSubject);
            Assert.Equal("000007", row.AcLekar);
            Assert.Equal("Dijagnoza", row.AcDG);
            Assert.Equal("Terapija", row.AcTH);
            Assert.Equal("Kontrola", row.AcKontrola);
            Assert.Equal("Opis", row.AcDescription);
            Assert.Equal(report.ReportId, back.ReportId);
            Assert.Equal(report.PatientId, back.PatientId);
            Assert.Equal(report.DoctorId, back.DoctorId);
            Assert.Equal(report.DoctorName, back.DoctorName);
            Assert.Equal(report.DateOfReport, back.DateOfReport);
            Assert.Equal(report.Description, back.Description);
            Assert.Equal(report.DG, back.DG);
            Assert.Equal(report.TH, back.TH);
            Assert.Equal(report.Control, back.Control);
            Assert.Equal(report.Anamneza, back.Anamneza);
        }

        [Fact]
        public void EmptyFieldsFromTheDatabase_StayEmpty_AndDoNotBreakTheConversion()
        {
            var patient = new PatientDbo { AcSubject = "000001", AcName2 = "Ana Anić" }.ToPatient();
            var report = new MedicalReportDbo { AcNalaz = "000001", AcSubject = "000001" }.ToReport();

            Assert.Null(patient.Address);
            Assert.Equal(0, patient.YearOfFathersBirth);
            Assert.Null(report.Anamneza);
            Assert.Null(report.DoctorName);
        }
    }
}
