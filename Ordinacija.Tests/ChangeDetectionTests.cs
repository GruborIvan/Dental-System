using Ordinacija.Features.Doctors.Models;
using Ordinacija.Features.MedicalReports.Models;
using Ordinacija.Features.Patients.Models;
using Ordinacija.Helpers;

namespace Ordinacija.Tests
{
    public class ChangeDetectionTests
    {
        private static Patient SamplePatient() => new()
        {
            FirstName = "Marko",
            LastName = "Marković",
            Address = "Bulevar 1",
            PlaceOfBirth = "Novi Sad",
            PhoneNo = "064 123 4567",
            FathersName = "Petar",
            FathersOccupation = "Inženjer",
            YearOfFathersBirth = 1980,
            MothersName = "Ana",
            MothersOccupation = "Lekar",
            YearOfMothersBirth = 1982
        };

        private static string Baseline(Patient p) => ChangeDetection.ForPatient(p, "12", "3", "2015");

        [Fact]
        public void UntouchedPatient_IsNotChanged()
        {
            var p = SamplePatient();
            Assert.False(ChangeDetection.HasChanged(Baseline(p), Baseline(p)));
        }

        [Fact]
        public void NullAndEmptyText_AreTheSame()
        {
            var a = SamplePatient(); a.Address = null!;
            var b = SamplePatient(); b.Address = "";
            Assert.False(ChangeDetection.HasChanged(Baseline(a), Baseline(b)));
        }

        [Fact]
        public void SurroundingSpaces_AreIgnored()
        {
            var a = SamplePatient();
            var b = SamplePatient(); b.FirstName = "  Marko ";
            Assert.False(ChangeDetection.HasChanged(Baseline(a), Baseline(b)));
        }

        [Theory]
        [InlineData("FirstName")]
        [InlineData("LastName")]
        [InlineData("Address")]
        [InlineData("PlaceOfBirth")]
        [InlineData("PhoneNo")]
        [InlineData("FathersName")]
        [InlineData("FathersOccupation")]
        [InlineData("MothersName")]
        [InlineData("MothersOccupation")]
        public void ChangedTextField_IsDetected(string property)
        {
            var original = SamplePatient();
            var edited = SamplePatient();
            typeof(Patient).GetProperty(property)!.SetValue(edited, "nešto drugo");

            Assert.True(ChangeDetection.HasChanged(Baseline(original), Baseline(edited)));
        }

        [Fact]
        public void ChangedParentsBirthYear_IsDetected()
        {
            var original = SamplePatient();
            var edited = SamplePatient(); edited.YearOfMothersBirth = 1990;
            Assert.True(ChangeDetection.HasChanged(Baseline(original), Baseline(edited)));
        }

        [Fact]
        public void ChangedAndChangedBack_CountsAsUnchanged()
        {
            var p = SamplePatient();
            var before = Baseline(p);

            p.FirstName = "Petar";
            Assert.True(ChangeDetection.HasChanged(before, Baseline(p)));

            p.FirstName = "Marko";
            Assert.False(ChangeDetection.HasChanged(before, Baseline(p)));
        }

        [Theory]
        [InlineData("5", "05")]
        [InlineData("05", "5")]
        [InlineData(" 7 ", "7")]
        public void DateOfBirthBox_LeadingZeroAndSpaces_AreTheSame(string a, string b)
        {
            var p = SamplePatient();
            Assert.False(ChangeDetection.HasChanged(
                ChangeDetection.ForPatient(p, a, "3", "2015"),
                ChangeDetection.ForPatient(p, b, "3", "2015")));
        }

        [Theory]
        [InlineData("13", "3", "2015")]
        [InlineData("12", "4", "2015")]
        [InlineData("12", "3", "2016")]
        [InlineData("", "3", "2015")]
        public void ChangedDateOfBirthBox_IsDetected(string day, string month, string year)
        {
            var p = SamplePatient();
            Assert.True(ChangeDetection.HasChanged(
                ChangeDetection.ForPatient(p, "12", "3", "2015"),
                ChangeDetection.ForPatient(p, day, month, year)));
        }

        [Fact]
        public void EmptyNewPatientForm_IsNotChanged_UntilSomethingIsTyped()
        {
            var empty = new Patient();
            var before = ChangeDetection.ForPatient(empty, "", "", "");
            Assert.False(ChangeDetection.HasChanged(before, ChangeDetection.ForPatient(new Patient(), "", "", "")));

            var typed = new Patient { FirstName = "A" };
            Assert.True(ChangeDetection.HasChanged(before, ChangeDetection.ForPatient(typed, "", "", "")));
        }

        [Fact]
        public void Doctor_UnchangedAndChanged()
        {
            var d = new Doctor { FirstName = "Ana", LastName = "Petrović", PhoneNo = "021" };
            var before = ChangeDetection.ForDoctor(d, "1", "2", "1980");

            Assert.False(ChangeDetection.HasChanged(before, ChangeDetection.ForDoctor(d, "01", "2", "1980")));

            var edited = d.Clone();
            edited.PhoneNo = "022";
            Assert.True(ChangeDetection.HasChanged(before, ChangeDetection.ForDoctor(edited, "1", "2", "1980")));
        }

        [Fact]
        public void Report_ChangesInEachFieldAreDetected()
        {
            var date = new DateTime(2026, 9, 14);
            var report = new MedicalReport { Anamneza = "a", DG = "d", TH = "t", Control = "c", Description = "o" };
            var before = ChangeDetection.ForReport(report, "Ana Petrović", date);

            Assert.False(ChangeDetection.HasChanged(before, ChangeDetection.ForReport(report, "Ana Petrović", date)));
            Assert.True(ChangeDetection.HasChanged(before, ChangeDetection.ForReport(report, "Jovan Ilić", date)));
            Assert.True(ChangeDetection.HasChanged(before, ChangeDetection.ForReport(report, "Ana Petrović", date.AddDays(1))));

            foreach (var edit in new Action<MedicalReport>[]
            {
                r => r.Anamneza = "x", r => r.DG = "x", r => r.TH = "x", r => r.Control = "x", r => r.Description = "x"
            })
            {
                var edited = report.Clone();
                edit(edited);
                Assert.True(ChangeDetection.HasChanged(before, ChangeDetection.ForReport(edited, "Ana Petrović", date)));
            }
        }

        [Fact]
        public void Clone_IsIndependentFromTheOriginal()
        {
            var original = SamplePatient();
            var copy = original.Clone();
            copy.FirstName = "Petar";

            Assert.Equal("Marko", original.FirstName);
            Assert.Equal("Petar", copy.FirstName);
        }
    }
}
