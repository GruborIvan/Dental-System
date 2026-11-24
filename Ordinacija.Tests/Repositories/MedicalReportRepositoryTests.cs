using Microsoft.Data.SqlClient;
using Ordinacija.Features.MedicalReports.Models;
using Ordinacija.Features.MedicalReports.Repository.Implementations;

namespace Ordinacija.Tests.Repositories
{
    [Collection(DatabaseCollection.Name)]
    public class MedicalReportRepositoryTests : IAsyncLifetime
    {
        private const string Patient = "000001";
        private const string OtherPatient = "000002";
        private const string Doctor = "000003";

        private readonly TestDatabase _db;
        private readonly MedicalReportRepository _repository;

        public MedicalReportRepositoryTests(TestDatabase db)
        {
            _db = db;
            _repository = new MedicalReportRepository(db.Configuration, db.Mapper);
        }

        public async Task InitializeAsync()
        {
            await _db.ResetAsync();
            await _db.SeedSubject(Patient, "Marko Petrović", "F");
            await _db.SeedSubject(OtherPatient, "Ana Anić", "F");
            await _db.SeedSubject(Doctor, "Jelena Đorđević", "T");
        }

        public Task DisposeAsync() => Task.CompletedTask;

        private static MedicalReport NewReport(string patientId = Patient, DateTime? date = null) => new()
        {
            PatientId = patientId,
            DoctorId = Doctor,
            DateOfReport = date ?? new DateTime(2026, 11, 10),
            Anamneza = "Bol u grlu tri dana.",
            DG = "Angina",
            TH = "Antibiotik",
            Control = "Za sedam dana",
            Description = "Bez komplikacija."
        };

        private async Task<IReadOnlyList<MedicalReport>> ReportsOf(string patientId) =>
            (await _repository.GetMedicalReportsForPatient(patientId)).ToList();

        [Fact]
        public async Task FirstReport_GetsId000001_AndNextOnesCountUp()
        {
            await _repository.InsertMedicalReport(NewReport());
            await _repository.InsertMedicalReport(NewReport());

            var ids = (await ReportsOf(Patient)).Select(r => r.ReportId).OrderBy(x => x);
            Assert.Equal(new[] { "000001", "000002" }, ids);
        }

        [Fact]
        public async Task AllFields_SurviveSavingAndLoading_IncludingTheDoctorsName()
        {
            await _repository.InsertMedicalReport(NewReport());

            var saved = Assert.Single(await ReportsOf(Patient));

            Assert.Equal(Patient, saved.PatientId);
            Assert.Equal(Doctor, saved.DoctorId);
            Assert.Equal("Jelena Đorđević", saved.DoctorName);
            Assert.Equal(new DateTime(2026, 11, 10), saved.DateOfReport);
            Assert.Equal("Bol u grlu tri dana.", saved.Anamneza);
            Assert.Equal("Angina", saved.DG);
            Assert.Equal("Antibiotik", saved.TH);
            Assert.Equal("Za sedam dana", saved.Control);
            Assert.Equal("Bez komplikacija.", saved.Description);
        }

        [Fact]
        public async Task EachPatientSeesOnlyTheirOwnReports()
        {
            await _repository.InsertMedicalReport(NewReport(Patient));
            await _repository.InsertMedicalReport(NewReport(OtherPatient));
            await _repository.InsertMedicalReport(NewReport(OtherPatient));

            Assert.Single(await ReportsOf(Patient));
            Assert.Equal(2, (await ReportsOf(OtherPatient)).Count);
        }

        [Fact]
        public async Task ReportsAreListedNewestFirst()
        {
            await _repository.InsertMedicalReport(NewReport(date: new DateTime(2026, 1, 5)));
            await _repository.InsertMedicalReport(NewReport(date: new DateTime(2026, 11, 5)));
            await _repository.InsertMedicalReport(NewReport(date: new DateTime(2026, 6, 5)));

            var dates = (await ReportsOf(Patient)).Select(r => r.DateOfReport).ToList();

            Assert.Equal(dates.OrderByDescending(d => d), dates);
            Assert.Equal(new DateTime(2026, 11, 5), dates[0]);
        }

        [Fact]
        public async Task ReportsOfTheSameDay_AreListedLatestEnteredFirst()
        {
            // The form saves the date without a time, so several reports of one day have the same date.
            foreach (var anamneza in new[] { "prvi", "drugi", "treci", "cetvrti" })
            {
                var report = NewReport(date: new DateTime(2026, 11, 10));
                report.Anamneza = anamneza;
                await _repository.InsertMedicalReport(report);
            }

            var order = (await ReportsOf(Patient)).Select(r => r.Anamneza).ToList();

            Assert.Equal(new[] { "cetvrti", "treci", "drugi", "prvi" }, order);
        }

        [Fact]
        public async Task ANewerDateStillComesBeforeAnOlderOneEnteredLater()
        {
            await _repository.InsertMedicalReport(NewReport(date: new DateTime(2026, 11, 10)));
            await _repository.InsertMedicalReport(NewReport(date: new DateTime(2026, 3, 1)));

            var dates = (await ReportsOf(Patient)).Select(r => r.DateOfReport).ToList();

            Assert.Equal(new[] { new DateTime(2026, 11, 10), new DateTime(2026, 3, 1) }, dates);
        }

        [Fact]
        public async Task PatientWithoutReports_GetsAnEmptyList()
        {
            Assert.Empty(await ReportsOf(Patient));
        }

        [Fact]
        public async Task Update_ChangesTheStoredReport_AndOnlyThatOne()
        {
            await _repository.InsertMedicalReport(NewReport());
            await _repository.InsertMedicalReport(NewReport());
            var first = (await ReportsOf(Patient)).Single(r => r.ReportId == "000001");

            first.DG = "Promenjena dijagnoza";
            first.Control = "Za mesec dana";
            await _repository.UpdateMedicalReport(first);

            var all = await ReportsOf(Patient);
            Assert.Equal("Promenjena dijagnoza", all.Single(r => r.ReportId == "000001").DG);
            Assert.Equal("Za mesec dana", all.Single(r => r.ReportId == "000001").Control);
            Assert.Equal("Angina", all.Single(r => r.ReportId == "000002").DG);
        }

        [Fact]
        public async Task Dijagnoza_Terapija_Kontrola_AcceptExactly2000Characters()
        {
            var report = NewReport();
            report.DG = new string('d', MedicalReportLimits.Dijagnoza);
            report.TH = new string('t', MedicalReportLimits.Terapija);
            report.Control = new string('k', MedicalReportLimits.Kontrola);

            await _repository.InsertMedicalReport(report);

            var saved = Assert.Single(await ReportsOf(Patient));
            Assert.Equal(2000, saved.DG.Length);
            Assert.Equal(2000, saved.TH.Length);
            Assert.Equal(2000, saved.Control.Length);
        }

        [Theory]
        [InlineData("DG")]
        [InlineData("TH")]
        [InlineData("Control")]
        public async Task OneCharacterOver2000_IsRejectedByTheDatabase_AndNothingIsSaved(string field)
        {
            var report = NewReport();
            var tooLong = new string('x', MedicalReportLimits.Dijagnoza + 1);
            if (field == "DG") report.DG = tooLong;
            if (field == "TH") report.TH = tooLong;
            if (field == "Control") report.Control = tooLong;

            var error = await Assert.ThrowsAsync<SqlException>(() => _repository.InsertMedicalReport(report));

            Assert.Equal(2628, error.Number);
            Assert.Equal(0, await _db.CountReports());
        }

        [Fact]
        public async Task TheApplicationLimit_IsNotLargerThanTheDatabaseColumns()
        {
            // If someone raises MedicalReportLimits without widening the columns, this fails.
            await using var connection = _db.Open();
            var sizes = (await Dapper.SqlMapper.QueryAsync<(string Name, int Size)>(connection,
                    @"SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH FROM INFORMATION_SCHEMA.COLUMNS
                      WHERE TABLE_NAME = '_css_Nalaz' AND COLUMN_NAME IN ('acDG', 'acTH', 'acKontrola')"))
                .ToDictionary(c => c.Name, c => c.Size);

            Assert.True(sizes["acDG"] >= MedicalReportLimits.Dijagnoza);
            Assert.True(sizes["acTH"] >= MedicalReportLimits.Terapija);
            Assert.True(sizes["acKontrola"] >= MedicalReportLimits.Kontrola);
        }

        [Fact]
        public async Task VeryLongAnamnezaAndOpis_AreSavedInFull()
        {
            var report = NewReport();
            report.Anamneza = new string('a', 100_000);
            report.Description = new string('o', 100_000);

            await _repository.InsertMedicalReport(report);

            var saved = Assert.Single(await ReportsOf(Patient));
            Assert.Equal(100_000, saved.Anamneza.Length);
            Assert.Equal(100_000, saved.Description.Length);
        }

        [Fact]
        public async Task SerbianLettersAndLineBreaks_SurviveSavingAndLoading()
        {
            var report = NewReport();
            report.Anamneza = "Žalba: čest kašalj, šum na plućima.\r\nĐurđevdan, ćevapi.";

            await _repository.InsertMedicalReport(report);

            var saved = Assert.Single(await ReportsOf(Patient));
            Assert.Equal("Žalba: čest kašalj, šum na plućima.\r\nĐurđevdan, ćevapi.", saved.Anamneza);
        }

        [Fact]
        public async Task ReportForADoctorThatDoesNotExist_IsRejected_AndNothingIsSaved()
        {
            var report = NewReport();
            report.DoctorId = "999999";

            var error = await Assert.ThrowsAsync<SqlException>(() => _repository.InsertMedicalReport(report));

            Assert.Equal(547, error.Number); // foreign key
            Assert.Equal(0, await _db.CountReports());
        }

        [Fact]
        public async Task ReportForAPatientThatDoesNotExist_IsRejected_AndNothingIsSaved()
        {
            var error = await Assert.ThrowsAsync<SqlException>(() => _repository.InsertMedicalReport(NewReport("999999")));

            Assert.Equal(547, error.Number);
            Assert.Equal(0, await _db.CountReports());
        }

        [Fact]
        public async Task ReportDatedBefore1753_IsRejected_AndNothingIsSaved()
        {
            // SQL Server's datetime cannot hold such dates; the date picker in the form does not prevent them.
            var report = NewReport(date: new DateTime(1500, 1, 1));

            await Assert.ThrowsAnyAsync<Exception>(() => _repository.InsertMedicalReport(report));

            Assert.Equal(0, await _db.CountReports());
        }

        [Fact]
        public async Task SavingSeveralReportsAtTheSameTime_GivesThemDifferentNumbers()
        {
            await _repository.InsertMedicalReport(NewReport());

            var inserts = Enumerable.Range(0, 5).Select(_ => _repository.InsertMedicalReport(NewReport()));
            await Task.WhenAll(inserts);

            var ids = (await ReportsOf(Patient)).Select(r => r.ReportId).ToList();
            Assert.Equal(6, ids.Count);
            Assert.Equal(6, ids.Distinct().Count());
        }
    }
}
