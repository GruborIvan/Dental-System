using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    public class ReportsWindowTests : ReportTestBase
    {
        public ReportsWindowTests(TestDatabase db) : base(db) { }

        // ------------------------------------------------------------ a patient without reports

        [Fact]
        public async Task WithoutReports_OnlyTheMessageAndTheTwoAddButtonsAreShown()
        {
            await SeedBasics();
            var reports = OpenReports();

            Assert.True(Ui.WaitUntil(() => Shows(reports, "Pacijent nema nijedan nalog.")));
            Assert.True(reports.IsShown("AddNewUZButton"));
            Assert.True(reports.IsShown("AddNewMedicalReportButton"));
            Assert.False(reports.IsShown("EditMedicalReportButton"), "'Uredi nalaz' must be hidden.");
            Assert.False(reports.IsShown("PrintButton"), "'Štampaj' must be hidden.");
            Assert.False(reports.IsShown("PreviousReportButton"), "The pager must be hidden.");
            Assert.False(reports.IsShown("NextReportButton"), "The pager must be hidden.");
        }

        [Fact]
        public async Task WithReports_TheMessageIsNotShown_AndTheButtonsAre()
        {
            await SeedTwoReports();
            var reports = OpenReports();

            WaitForReport(reports, "Anamneza jedan");
            Assert.False(Shows(reports, "Pacijent nema nijedan nalog."));
            Assert.True(reports.IsShown("EditMedicalReportButton"));
            Assert.True(reports.IsShown("PrintButton"));
            Assert.True(reports.IsShown("PreviousReportButton"));
            Assert.True(reports.IsShown("NextReportButton"));
        }

        // ------------------------------------------------------------ the patient

        [Fact]
        public async Task ThePatientsNameAndBirthDate_AreShownUnderTheRightLabels()
        {
            await SeedBasics();
            var reports = OpenReports();

            Assert.True(reports.IsShownByName("Ime:"));
            Assert.True(reports.IsShownByName("Marko"));
            Assert.True(reports.IsShownByName("Prezime:"));
            Assert.True(reports.IsShownByName("Petrović"));
            Assert.True(reports.IsShownByName("12.03.2015."));
        }

        [Fact]
        public async Task AnotherPatientShowsOnlyTheirOwnReports()
        {
            await SeedTwoReports();
            await Db.SeedReport("000003", OtherPatient, DoctorJelena, new DateTime(2026, 5, 5), "Anamneza Ane", "DG Ane", "TH Ane", "Kontrola Ane");
            var reports = OpenReports("Ana Anić");

            WaitForReport(reports, "Anamneza Ane");
            Assert.False(Shows(reports, "Anamneza jedan"));
            Assert.False(Shows(reports, "Anamneza dva"));
            Assert.True(reports.IsShownByName("1 / "));
        }

        // ------------------------------------------------------------ the reports and the pager

        [Fact]
        public async Task TheNewestReportIsShownFirst_WithAllItsFields_AndTheDoctor()
        {
            await SeedTwoReports();
            var reports = OpenReports();

            WaitForReport(reports, "Anamneza jedan");
            Assert.True(ShowsReport(reports, "Anamneza jedan", "DG jedan", "TH jedan", "Kontrola jedan", JelenaName));
            Assert.True(reports.IsShownByName("10.11.2026"));
            Assert.False(Shows(reports, "Anamneza dva"));
        }

        [Fact]
        public async Task ThePagerShowsThePositionAndTheTotal()
        {
            await SeedTwoReports();
            var reports = OpenReports();

            WaitForReport(reports, "Anamneza jedan");
            Assert.True(reports.IsShownByName("1 / "));
            Assert.True(reports.IsShownByName("2"));
        }

        [Fact]
        public async Task TheNextButton_ShowsTheOlderReport_AndThePreviousButtonGoesBack()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");

            reports.Press("NextReportButton");

            WaitForReport(reports, "Anamneza dva");
            Assert.True(ShowsReport(reports, "Anamneza dva", "DG dva", "TH dva", "Kontrola dva", PetarName));
            Assert.False(Shows(reports, "Anamneza jedan"));
            Assert.True(reports.IsShownByName("2 / "));

            reports.Press("PreviousReportButton");

            WaitForReport(reports, "Anamneza jedan");
        }

        [Fact]
        public async Task ThePagerButtons_AreDisabledAtTheEnds()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");

            Assert.False(reports.Find("PreviousReportButton").IsEnabled, "Back must be disabled at the first report.");
            Assert.True(reports.Find("NextReportButton").IsEnabled);

            reports.Press("NextReportButton");
            WaitForReport(reports, "Anamneza dva");

            Assert.True(reports.Find("PreviousReportButton").IsEnabled);
            Assert.False(reports.Find("NextReportButton").IsEnabled, "Forward must be disabled at the last report.");
        }

        [Fact]
        public async Task AllReportsOfOneDay_AreShownLatestEnteredFirst()
        {
            await SeedBasics();
            for (var i = 1; i <= 3; i++)
                await Db.SeedReport("00000" + i, Patient, DoctorJelena, new DateTime(2026, 11, 10), "Anamneza broj " + i);
            var reports = OpenReports();

            WaitForReport(reports, "Anamneza broj 3");
            reports.Press("NextReportButton");
            WaitForReport(reports, "Anamneza broj 2");
            reports.Press("NextReportButton");
            WaitForReport(reports, "Anamneza broj 1");
        }

        [Fact]
        public async Task ReportsAreOrderedByDate_NotByTheOrderTheyWereEntered()
        {
            await SeedBasics();
            await Db.SeedReport("000001", Patient, DoctorJelena, new DateTime(2026, 11, 10), "Najnoviji po datumu");
            await Db.SeedReport("000002", Patient, DoctorJelena, new DateTime(2020, 1, 1), "Najstariji po datumu");
            var reports = OpenReports();

            WaitForReport(reports, "Najnoviji po datumu");
            reports.Press("NextReportButton");
            WaitForReport(reports, "Najstariji po datumu");
        }

        [Fact]
        public async Task ManyReports_CanAllBePagedThrough()
        {
            await SeedBasics();
            for (var i = 1; i <= 30; i++)
                await Db.SeedReport(i.ToString("D6"), Patient, DoctorJelena, new DateTime(2026, 1, 1).AddDays(i), "Anamneza " + i.ToString("D3"));
            var reports = OpenReports();

            WaitForReport(reports, "Anamneza 030");
            Assert.True(reports.IsShownByName("30"));
            var next = reports.Find("NextReportButton");
            for (var i = 0; i < 29; i++)
                next.Press();

            WaitForReport(reports, "Anamneza 001");
            Assert.False(reports.Find("NextReportButton").IsEnabled);
        }

        [Fact]
        public async Task AVeryLongReport_IsShownInFull()
        {
            await SeedBasics();
            var longText = new string('d', 2000);
            await Db.SeedReport("000001", Patient, DoctorJelena, new DateTime(2026, 11, 10), new string('a', 30000), longText, longText, longText);
            var reports = OpenReports();

            Assert.True(Ui.WaitUntil(() => Shows(reports, longText)));
        }

        [Fact]
        public async Task AReportWithEmptyOptionalColumns_IsShownWithoutAFailure()
        {
            await SeedBasics();
            await Db.Query<int>(@"INSERT INTO dbo._css_Nalaz (acNalaz, acSubject, adDate, acLekar) VALUES ('000001', '000001', '2026-11-10', '000007'); SELECT 1");
            var reports = OpenReports();

            Assert.True(Ui.WaitUntil(() => reports.IsShown("EditMedicalReportButton")));
            Assert.False(App.HasExited);
            Assert.False(Shows(reports, "Pacijent nema nijedan nalog."));
        }

        [Fact]
        public async Task TheLineBreaksOfAReport_AreKept()
        {
            await SeedBasics();
            await Db.SeedReport("000001", Patient, DoctorJelena, new DateTime(2026, 11, 10), "Prvi red\r\nDrugi red\r\nTreći red");
            var reports = OpenReports();

            Assert.True(Ui.WaitUntil(() => Shows(reports, "Prvi red\r\nDrugi red\r\nTreći red") || Shows(reports, "Prvi red\nDrugi red\nTreći red")));
        }

        // ------------------------------------------------------------ buttons

        [Fact]
        public async Task EditButton_OpensTheCurrentReport_NotAlwaysTheFirst()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            reports.Press("NextReportButton");
            WaitForReport(reports, "Anamneza dva");

            var form = OpenEditReportForm(reports);

            Assert.True(Ui.WaitUntil(() => form.TextOf("Anamneza") == "Anamneza dva"));
        }

        [Fact]
        public async Task TheBackButton_ClosesTheReportsWindow_AndThePatientListRemains()
        {
            await SeedTwoReports();
            var reports = OpenReports();

            reports.Press("BackButton");

            Assert.True(App.WaitUntilClosed(ReportsTitle));
            Assert.True(App.IsWindowOpen(PatientsTitle));
        }

        [Fact]
        public async Task TheReportsOfTwoPatients_CanBeOpenAtTheSameTime()
        {
            await SeedTwoReports();
            await Db.SeedReport("000003", OtherPatient, DoctorJelena, new DateTime(2026, 5, 5), "Anamneza Ane");
            var patients = Start();
            Assert.True(Ui.WaitUntil(() => Rows(patients).Count == 6));
            Rows(patients).Single(r => r.FullName == "Marko Petrović").Button("OpenReportsButton").Press();
            Rows(patients).Single(r => r.FullName == "Ana Anić").Button("OpenReportsButton").Press();

            Assert.True(Ui.WaitUntil(() => App.Windows().Count(w => w.Title == ReportsTitle) == 2));
        }

        [Fact]
        public async Task TheNewReportAndNewUltrasoundButtons_OpenTheForm()
        {
            await SeedBasics();
            var reports = OpenReports();

            var form = OpenNewReportForm(reports);
            form.Close();
            Assert.True(App.WaitUntilClosed(NewReportTitle));
            var uz = OpenNewUltrasoundForm(reports);

            Assert.NotNull(uz);
        }
    }
}
