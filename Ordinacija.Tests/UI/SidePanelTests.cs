using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    /// <summary>The "Prethodni nalazi" side panel of the report form.</summary>
    public class SidePanelTests : ReportTestBase
    {
        public SidePanelTests(TestDatabase db) : base(db) { }

        private static void Toggle(Window form) => form.Press("PreviousReportsToggle");

        private static bool PanelShown(Window form) => form.IsShown("ClosePanelButton");

        private static bool WaitForPanel(Window form) => Ui.WaitUntil(() => PanelShown(form));

        private static bool WaitForPanelGone(Window form) => Ui.WaitUntil(() => !PanelShown(form), TimeSpan.FromSeconds(8));

        /// <summary>The four read-only boxes of the panel: Anamneza, Dijagnoza, Terapija, Kontrola.</summary>
        private static List<AutomationElement> PanelBoxes(Window form) =>
            form.FindAllDescendants(form.ConditionFactory.ByControlType(ControlType.Edit))
                .Where(e => string.IsNullOrEmpty(e.Properties.AutomationId.ValueOrDefault))
                .ToList();

        private static string PanelText(Window form, int index) => PanelBoxes(form)[index].TextOf();

        // ------------------------------------------------------------ opening and closing

        [Fact]
        public async Task ThePanelIsClosedAtFirst_AndTheButtonOffersToOpenIt()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());

            Assert.False(PanelShown(form));
            Assert.True(form.IsShownByName("Prethodni nalazi"));
        }

        [Fact]
        public async Task TheButton_OpensThePanel_AndTheButtonBecomesHide()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());

            Toggle(form);

            Assert.True(WaitForPanel(form));
            Assert.True(Ui.WaitUntil(() => form.Find("PreviousReportsToggle").Name == "Sakrij nalaze"));
        }

        [Fact]
        public async Task TheButtonAgain_ClosesThePanel()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());
            Toggle(form);
            Assert.True(WaitForPanel(form));

            Toggle(form);

            Assert.True(WaitForPanelGone(form));
            Assert.True(Ui.WaitUntil(() => form.Find("PreviousReportsToggle").Name == "Prethodni nalazi"));
        }

        [Fact]
        public async Task TheXInThePanel_ClosesIt()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());
            Toggle(form);
            Assert.True(WaitForPanel(form));

            form.Press("ClosePanelButton");

            Assert.True(WaitForPanelGone(form));
        }

        [Fact]
        public async Task OpeningAndClosingThePanelSeveralTimes_WorksEveryTime()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());

            for (var i = 0; i < 3; i++)
            {
                Toggle(form);
                Assert.True(WaitForPanel(form), $"Opening failed the {i + 1}. time.");
                Toggle(form);
                Assert.True(WaitForPanelGone(form), $"Closing failed the {i + 1}. time.");
            }
        }

        // ------------------------------------------------------------ what it shows

        [Fact]
        public async Task ThePanelShowsThePatient_AndTheNewestReportFirst()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());

            Toggle(form);

            Assert.True(WaitForPanel(form));
            Assert.True(form.IsShownByName("Datum rođenja: 12.03.2015."));
            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Nalog 1 od 2")));
            Assert.True(Ui.WaitUntil(() => PanelBoxes(form).Count >= 4 && PanelText(form, 0) == "Anamneza jedan"));
            Assert.Equal("DG jedan", PanelText(form, 1));
            Assert.Equal("TH jedan", PanelText(form, 2));
            Assert.Equal("Kontrola jedan", PanelText(form, 3));
            Assert.True(form.IsShownByName(JelenaName));
            Assert.True(form.IsShownByName("10.11.2026."));
        }

        [Fact]
        public async Task ThePagerOfThePanel_MovesBetweenTheReports_AndStopsAtTheEnds()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());
            Toggle(form);
            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Nalog 1 od 2")));
            Assert.False(form.Find("PanelPreviousButton").IsEnabled);

            form.Press("PanelNextButton");

            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Nalog 2 od 2")));
            Assert.True(Ui.WaitUntil(() => PanelText(form, 0) == "Anamneza dva"));
            Assert.True(form.IsShownByName(PetarName));
            Assert.False(form.Find("PanelNextButton").IsEnabled);

            form.Press("PanelPreviousButton");

            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Nalog 1 od 2")));
        }

        [Fact]
        public async Task ThePanelOnlyShowsTheReportsOfThisPatient()
        {
            await SeedTwoReports();
            await Db.SeedReport("000003", OtherPatient, DoctorJelena, new DateTime(2026, 5, 5), "Anamneza Ane");
            var form = OpenNewReportForm(OpenReports());

            Toggle(form);

            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Nalog 1 od 2")));
            Assert.False(form.IsShownByName("Anamneza Ane"));
        }

        [Fact]
        public async Task ThePanelTextCanBeSelectedButNotChanged()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());
            Toggle(form);
            Assert.True(Ui.WaitUntil(() => PanelBoxes(form).Count >= 4));

            foreach (var box in PanelBoxes(form).Take(4))
                Assert.True(box.Patterns.Value.Pattern.IsReadOnly.Value, "A box of the panel can be edited.");
        }

        [Fact]
        public async Task ThePanelWorksWithNothingToShow()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            Toggle(form);

            Assert.True(WaitForPanel(form));
            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Pacijent nema nijedan nalog.")));
        }

        [Fact]
        public async Task WhenAReportIsEdited_ThePanelLeavesThatReportOut()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            var form = OpenEditReportForm(reports);

            Toggle(form);

            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Nalog 1 od 1")));
            Assert.True(Ui.WaitUntil(() => PanelText(form, 0) == "Anamneza dva"));
        }

        [Fact]
        public async Task WhenTheOnlyReportIsEdited_ThePanelHasNothingToShow()
        {
            await SeedBasics();
            await Db.SeedReport("000001", Patient, DoctorJelena, new DateTime(2026, 11, 10), "Jedini");
            var reports = OpenReports();
            WaitForReport(reports, "Jedini");
            var form = OpenEditReportForm(reports);

            Toggle(form);

            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Pacijent nema nijedan nalog.")));
        }

        [Fact]
        public async Task ThePanelAlsoWorksInTheUltrasoundForm()
        {
            await SeedTwoReports();
            await Db.SeedSchema("UZ ABDOMENA I BUBREGA", "Šablon");
            var form = OpenNewUltrasoundForm(OpenReports());

            Toggle(form);

            Assert.True(Ui.WaitUntil(() => form.IsShownByName("Nalog 1 od 2")));
        }

        // ------------------------------------------------------------ the draft stays untouched

        [Fact]
        public async Task WhatIsTypedInTheForm_IsIntactAfterOpeningAndClosingThePanel()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, PetarName);
            FillReport(form, "Moja anamneza", "Moja dijagnoza", "Moja terapija", "Moja kontrola", "Moj opis");

            Toggle(form);
            Assert.True(WaitForPanel(form));
            form.Press("PanelNextButton");
            Toggle(form);
            Assert.True(WaitForPanelGone(form));

            Assert.Equal("Moja anamneza", form.TextOf("Anamneza"));
            Assert.Equal("Moja dijagnoza", form.TextOf("DijagnozaBox"));
            Assert.Equal("Moja terapija", form.TextOf("TerapijaBox"));
            Assert.Equal("Moja kontrola", form.TextOf("KontrolaBox"));
            Assert.Equal("Moj opis", form.TextOf("OpisBox"));
            Assert.Equal(PetarName, SelectedDoctor(form));
        }

        [Fact]
        public async Task OpeningThePanel_DoesNotCountAsAChange()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());
            Toggle(form);
            Assert.True(WaitForPanel(form));

            form.Press("CancelButton");

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task SavingWithThePanelOpen_SavesAndClosesTheFormNormally()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            var form = OpenNewReportForm(reports);
            Toggle(form);
            Assert.True(WaitForPanel(form));
            FillValidReport(form);

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.Equal(3, (await StoredReports()).Count);
            Assert.Equal(1, App.Windows().Count(w => w.Title == ReportsTitle));
        }

        [Fact]
        public async Task CancellingWithThePanelOpen_ClosesTheFormAndLeavesNoStrayWindow()
        {
            await SeedTwoReports();
            var form = OpenNewReportForm(OpenReports());
            Toggle(form);
            Assert.True(WaitForPanel(form));

            form.Close();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.Equal(2, App.Windows().Count(w => w.Title == ReportsTitle || w.Title == PatientsTitle));
        }
    }
}
