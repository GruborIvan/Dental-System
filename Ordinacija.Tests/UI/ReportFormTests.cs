using FlaUI.Core.AutomationElements;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    public class ReportFormTests : ReportTestBase
    {
        public ReportFormTests(TestDatabase db) : base(db) { }

        // ============================================================ a new report: the form

        [Fact]
        public async Task TheNewReportForm_ShowsThePatientsNameAndBirthDate_AndIsEmpty()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            Assert.True(form.IsShownByName("Marko Petrović · Datum rođenja: 12.03.2015."));
            Assert.True(form.IsShownByName("Unos novog nalaza"));
            Assert.Equal("", form.TextOf("Anamneza"));
            Assert.Equal("", form.TextOf("DijagnozaBox"));
            Assert.Equal("", form.TextOf("TerapijaBox"));
            Assert.Equal("", form.TextOf("KontrolaBox"));
            Assert.Equal("", form.TextOf("OpisBox"));
        }

        [Fact]
        public async Task TheDateStartsAsToday()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            Assert.Contains(DateTime.Today.ToString("dd.MM.yyyy"), DateBoxText(form));
        }

        [Fact]
        public async Task TheDoctorList_HasEveryDoctor_AndNoPatients()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            var names = DoctorCombo(form).Items.Select(i => i.Text).ToList();

            Assert.Equal(new[] { JelenaName, PetarName }.OrderBy(x => x), names.OrderBy(x => x));
        }

        [Fact]
        public async Task ADoctorAddedAfterTheProgramStarted_IsInTheList()
        {
            await SeedBasics();
            var reports = OpenReports();
            await Db.SeedSubject("000009", "Novi Doktor", "T");

            var form = OpenNewReportForm(reports);

            Assert.Contains("Novi Doktor", DoctorCombo(form).Items.Select(i => i.Text));
        }

        [Fact]
        public async Task TheFormCannotBeMinimizedAndLeftBehind()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            var minimize = form.FindFirstDescendant(form.ConditionFactory.ByName("Minimize"));

            Assert.True(minimize == null || !minimize.IsEnabled, "The minimize button of the report form must be disabled.");
        }

        // ============================================================ a new report: saving

        [Fact]
        public async Task SavingAnEmptyForm_ListsEveryMissingField_AndSavesNothing()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("anamnezu", message.Text);
            Assert.Contains("dijagnozu", message.Text);
            Assert.Contains("terapiju", message.Text);
            Assert.Contains("kontrolu", message.Text);
            message.ClickOk();
            Assert.True(App.IsWindowOpen(NewReportTitle));
            Assert.Empty(await StoredReports());
        }

        [Theory]
        [InlineData("anamnezu")]
        [InlineData("dijagnozu")]
        [InlineData("terapiju")]
        [InlineData("kontrolu")]
        public async Task OneMissingRequiredField_IsTheOnlyOneNamed(string missing)
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, JelenaName);
            FillReport(form,
                anamneza: missing == "anamnezu" ? "" : "A",
                dg: missing == "dijagnozu" ? "" : "D",
                th: missing == "terapiju" ? "" : "T",
                control: missing == "kontrolu" ? "" : "K");

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains(missing, message.Text);
            foreach (var other in new[] { "anamnezu", "dijagnozu", "terapiju", "kontrolu" }.Where(x => x != missing))
                Assert.DoesNotContain(other, message.Text);
            message.ClickOk();
            Assert.Empty(await StoredReports());
        }

        [Fact]
        public async Task WithoutADoctor_TheDoctorIsAskedFor_AndNothingIsSaved()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            FillReport(form, "A", "D", "T", "K");

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("polje lekara", message.Text);
            message.ClickOk();
            Assert.True(App.IsWindowOpen(NewReportTitle));
            Assert.Empty(await StoredReports());
        }

        [Fact]
        public async Task OpisIsOptional()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, JelenaName);
            FillReport(form, "A", "D", "T", "K");

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.Single(await StoredReports());
        }

        [Fact]
        public async Task AValidReport_IsSaved_ThePrintQuestionIsAsked_TheFormCloses_AndTheReportIsShownFirst()
        {
            await SeedBasics();
            var reports = OpenReports();
            var form = OpenNewReportForm(reports);
            FillValidReport(form);

            Save(form);

            var question = App.WaitForMessageBox("Kreiran novi nalaz");
            Assert.Contains("uspešno sačuvan", question.Text);
            question.ClickNo();
            Assert.True(App.WaitUntilClosed(NewReportTitle));
            WaitForReport(reports, "Bol u grlu");
            Assert.True(ShowsReport(reports, "Bol u grlu", "Angina", "Antibiotik", "Za sedam dana", JelenaName));
            Assert.False(Shows(reports, "Pacijent nema nijedan nalog."), "After the first report the normal view must appear.");
            Assert.Single(await StoredReports());
        }

        [Fact]
        public async Task EveryFieldOfTheReport_EndsUpInTheRightColumn()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, PetarName);
            SetDate(form, new DateTime(2026, 3, 7));
            FillReport(form, "Anamneza tekst", "Dijagnoza tekst", "Terapija tekst", "Kontrola tekst", "Opis tekst");

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            var saved = Assert.Single(await StoredReports());
            Assert.Equal("000001", saved.acNalaz);
            Assert.Equal(Patient, saved.acSubject);
            Assert.Equal(DoctorPetar, saved.acLekar);
            Assert.Equal(new DateTime(2026, 3, 7), saved.adDate.Date);
            Assert.Equal("Anamneza tekst", saved.Anamneza);
            Assert.Equal("Dijagnoza tekst", saved.acDG);
            Assert.Equal("Terapija tekst", saved.acTH);
            Assert.Equal("Kontrola tekst", saved.acKontrola);
            Assert.Equal("Opis tekst", saved.acDescription);
        }

        [Fact]
        public async Task TheReportBelongsToThePatientWhoseWindowItWasOpenedFrom()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports("Ana Anić"));
            FillValidReport(form);

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.Equal(OtherPatient, Assert.Single(await StoredReports()).acSubject);
        }

        [Fact]
        public async Task SerbianLettersAndLineBreaks_SurviveTheWholeWay()
        {
            await SeedBasics();
            var reports = OpenReports();
            var form = OpenNewReportForm(reports);
            SelectDoctor(form, JelenaName);
            FillReport(form, "Žalba: čest kašalj.\r\nŠum na plućima, ćevapi.", "Đurđevdan", "Šljivovica", "Čaj");

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            var saved = Assert.Single(await StoredReports());
            Assert.Equal("Žalba: čest kašalj.\r\nŠum na plućima, ćevapi.", saved.Anamneza);
            Assert.Equal("Đurđevdan", saved.acDG);
        }

        [Fact]
        public async Task AnamnezaAndOpis_HaveNoPracticalLimit()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, JelenaName);
            FillReport(form, new string('a', 100_000), "D", "T", "K", new string('o', 100_000));

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            var saved = Assert.Single(await StoredReports());
            Assert.Equal(100_000, saved.Anamneza!.Length);
            Assert.Equal(100_000, saved.acDescription!.Length);
        }

        [Fact]
        public async Task PressingSaveTwiceQuickly_SavesTheReportOnlyOnce()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            FillValidReport(form);

            var save = form.Find("ConfirmCreateMedicalReportButton");
            save.Press();
            try { save.Press(); } catch { /* the form may already be busy or gone */ }
            App.WaitForMessageBox("Kreiran novi nalaz").ClickNo();
            Thread.Sleep(1500);
            if (App.IsWindowOpen("Kreiran novi nalaz"))
                App.WaitForMessageBox("Kreiran novi nalaz").ClickNo();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.Single(await StoredReports());
        }

        // ============================================================ the length limit

        [Theory]
        [InlineData("DijagnozaBox")]
        [InlineData("TerapijaBox")]
        [InlineData("KontrolaBox")]
        public async Task ExactlyTwoThousandCharacters_AreAccepted(string box)
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, JelenaName);
            FillReport(form, "A", "D", "T", "K");
            form.Find(box).Paste(new string('x', 2000));

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            var saved = Assert.Single(await StoredReports());
            Assert.Contains(2000, new[] { saved.acDG!.Length, saved.acTH!.Length, saved.acKontrola!.Length });
        }

        [Theory]
        [InlineData("DijagnozaBox", "Dijagnoza")]
        [InlineData("TerapijaBox", "Terapija")]
        [InlineData("KontrolaBox", "Kontrola")]
        public async Task OneCharacterOverTheLimit_IsRefused_NamesTheField_AndKeepsTheText(string box, string fieldName)
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, JelenaName);
            FillReport(form, "A", "D", "T", "K");
            var tooLong = new string('x', 2001);
            form.Find(box).Paste(tooLong);

            Save(form);

            var message = App.WaitForMessageBox("Predugačak unos");
            Assert.Contains(fieldName, message.Text);
            Assert.Contains("2001", message.Text);
            Assert.Contains("2000", message.Text);
            Assert.Contains("višak: 1", message.Text);
            message.ClickOk();
            Assert.True(App.IsWindowOpen(NewReportTitle));
            Assert.Equal(2001, form.TextOf(box).Length);
            Assert.Empty(await StoredReports());
        }

        [Fact]
        public async Task SeveralTooLongFields_AreAllNamedTogether_AndAfterShorteningTheReportIsSaved()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, JelenaName);
            FillReport(form, "A", new string('d', 2100), new string('t', 2112), "K");

            Save(form);

            var message = App.WaitForMessageBox("Predugačak unos");
            Assert.Contains("Dijagnoza", message.Text);
            Assert.Contains("Terapija", message.Text);
            Assert.DoesNotContain("Kontrola", message.Text);
            Assert.Contains("višak: 112", message.Text);
            message.ClickOk();

            form.Find("DijagnozaBox").Paste("kratko");
            form.Find("TerapijaBox").Paste("kratko");
            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.Single(await StoredReports());
        }

        [Fact]
        public async Task TheRequiredFieldMessage_ComesBeforeTheLengthMessage()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            FillReport(form, anamneza: "", dg: new string('x', 3000), th: "T", control: "K");

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("anamnezu", message.Text);
            message.ClickOk();
            Assert.False(App.IsWindowOpen("Predugačak unos"));
        }

        // ============================================================ cancelling

        [Fact]
        public async Task CancellingAnUntouchedForm_ClosesSilently()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            form.Press("CancelButton");

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task TheBackButtonOfAnUntouchedForm_ClosesSilently()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            form.Press("BackButton");

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Theory]
        [InlineData("CancelButton")]
        [InlineData("BackButton")]
        public async Task AfterTyping_CancelAndBack_Ask_AndNoKeepsEverythingTyped(string button)
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            FillReport(form, anamneza: "Počeo sam da pišem");

            form.Press(button);

            App.WaitForMessageBox("Confirm Exit").ClickNo();
            Assert.True(App.IsWindowOpen(NewReportTitle));
            Assert.Equal("Počeo sam da pišem", form.TextOf("Anamneza"));
        }

        [Theory]
        [InlineData("CancelButton")]
        [InlineData("BackButton")]
        public async Task AfterTyping_AnsweringYes_ClosesWithoutSaving(string button)
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            FillValidReport(form);

            form.Press(button);
            App.WaitForMessageBox("Confirm Exit").ClickYes();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.Empty(await StoredReports());
        }

        [Fact]
        public async Task ChoosingADoctor_CountsAsAChange()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SelectDoctor(form, JelenaName);

            form.Press("CancelButton");

            Assert.NotNull(App.WaitForMessageBox("Confirm Exit"));
        }

        [Fact]
        public async Task ChangingTheDate_CountsAsAChange()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            SetDate(form, new DateTime(2020, 2, 2));

            form.Press("CancelButton");

            Assert.NotNull(App.WaitForMessageBox("Confirm Exit"));
        }

        [Fact]
        public async Task TheXButton_ClosesTheFormWithoutAsking()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());
            FillReport(form, anamneza: "Nešto");

            form.Close();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task TheDoctorBox_DoesNotAcceptTypedText()
        {
            await SeedBasics();
            var form = OpenNewReportForm(OpenReports());

            form.Find("DoctorComboBox").Focus();
            FlaUI.Core.Input.Keyboard.Type("zzz");

            Assert.NotEqual("zzz", SelectedDoctor(form));
        }

        // ============================================================ editing a report

        [Fact]
        public async Task TheEditForm_IsFilledWithTheReport()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");

            var form = OpenEditReportForm(reports);

            Assert.True(Ui.WaitUntil(() => form.TextOf("Anamneza") == "Anamneza jedan"));
            Assert.Equal("DG jedan", form.TextOf("DijagnozaBox"));
            Assert.Equal("TH jedan", form.TextOf("TerapijaBox"));
            Assert.Equal("Kontrola jedan", form.TextOf("KontrolaBox"));
            Assert.Equal("Opis jedan", form.TextOf("OpisBox"));
            Assert.True(Ui.WaitUntil(() => SelectedDoctor(form) == JelenaName), "The doctor of the report must be selected.");
            Assert.Contains("10.11.2026", DateBoxText(form));
            Assert.True(form.IsShownByName("Izmena podataka o nalazu"));
        }

        [Fact]
        public async Task EditingWithoutChanges_ClosesSilently()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            var form = OpenEditReportForm(reports);
            Assert.True(Ui.WaitUntil(() => SelectedDoctor(form) == JelenaName));

            form.Press("CancelButton");

            Assert.True(App.WaitUntilClosed(EditReportTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task EditingWithAChange_AsksBeforeClosing_AndYesLeavesTheReportAsItWas()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            var form = OpenEditReportForm(reports);
            Assert.True(Ui.WaitUntil(() => SelectedDoctor(form) == JelenaName));
            FillReport(form, dg: "Izmenjena dijagnoza");

            form.Press("CancelButton");
            App.WaitForMessageBox("Confirm Exit").ClickYes();

            Assert.True(App.WaitUntilClosed(EditReportTitle));
            Assert.Equal("DG jedan", (await StoredReports()).Single(r => r.acNalaz == "000001").acDG);
            Assert.True(Shows(reports, "DG jedan"), "The reports window must still show the old text.");
        }

        [Fact]
        public async Task ChangingAFieldAndChangingItBack_CountsAsNoChange()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            var form = OpenEditReportForm(reports);
            Assert.True(Ui.WaitUntil(() => SelectedDoctor(form) == JelenaName));
            FillReport(form, dg: "Nešto drugo");
            FillReport(form, dg: "DG jedan");

            form.Press("CancelButton");

            Assert.True(App.WaitUntilClosed(EditReportTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task SavingAnEdit_ChangesThatReportOnly_AndTheWindowShowsIt()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            var form = OpenEditReportForm(reports);
            Assert.True(Ui.WaitUntil(() => SelectedDoctor(form) == JelenaName));
            FillReport(form, anamneza: "Nova anamneza", dg: "Nova dijagnoza", description: "Novi opis");
            SelectDoctor(form, PetarName);
            SetDate(form, new DateTime(2026, 11, 12));

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(EditReportTitle));
            WaitForReport(reports, "Nova anamneza");
            var all = await StoredReports();
            var changed = all.Single(r => r.acNalaz == "000001");
            Assert.Equal("Nova anamneza", changed.Anamneza);
            Assert.Equal("Nova dijagnoza", changed.acDG);
            Assert.Equal("Novi opis", changed.acDescription);
            Assert.Equal("TH jedan", changed.acTH);
            Assert.Equal(DoctorPetar, changed.acLekar);
            Assert.Equal(new DateTime(2026, 11, 12), changed.adDate.Date);
            var untouched = all.Single(r => r.acNalaz == "000002");
            Assert.Equal("Anamneza dva", untouched.Anamneza);
            Assert.Equal(2, all.Count);
        }

        [Fact]
        public async Task EditingTheSecondReport_ChangesTheSecondReport()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            reports.Press("NextReportButton");
            WaitForReport(reports, "Anamneza dva");
            var form = OpenEditReportForm(reports);
            Assert.True(Ui.WaitUntil(() => form.TextOf("Anamneza") == "Anamneza dva"));
            FillReport(form, kontrolaOrNothing(form));

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(EditReportTitle));
            var all = await StoredReports();
            Assert.Equal("Promenjena kontrola", all.Single(r => r.acNalaz == "000002").acKontrola);
            Assert.Equal("Kontrola jedan", all.Single(r => r.acNalaz == "000001").acKontrola);

            static string kontrolaOrNothing(Window f)
            {
                f.Find("KontrolaBox").Paste("Promenjena kontrola");
                return "";
            }
        }

        [Fact]
        public async Task AnEditedReportWithAFieldMadeTooLong_IsRefusedLikeANewOne()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            var form = OpenEditReportForm(reports);
            Assert.True(Ui.WaitUntil(() => SelectedDoctor(form) == JelenaName));
            form.Find("TerapijaBox").Paste(new string('t', 2001));

            Save(form);

            App.WaitForMessageBox("Predugačak unos").ClickOk();
            Assert.Equal("TH jedan", (await StoredReports()).Single(r => r.acNalaz == "000001").acTH);
        }

        [Fact]
        public async Task AReportWithTwoThousandCharacters_CanBeOpenedAndSavedAgain()
        {
            await SeedBasics();
            var text = new string('z', 2000);
            await Db.SeedReport("000001", Patient, DoctorJelena, new DateTime(2026, 11, 10), "A", text, text, text);
            var reports = OpenReports();
            Assert.True(Ui.WaitUntil(() => reports.IsShown("EditMedicalReportButton")));
            var form = OpenEditReportForm(reports);
            Assert.True(Ui.WaitUntil(() => SelectedDoctor(form) == JelenaName));
            form.Find("OpisBox").Paste("dodat opis");

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(EditReportTitle));
            Assert.Equal(2000, (await StoredReports()).Single().acDG!.Length);
        }

        [Fact(Skip = "Known problem: saving a report that was removed on another PC does nothing and says nothing " +
                     "(the update changes zero rows and the form simply closes). Enable after the update checks the row count.")]
        public async Task EditingAReportThatWasRemovedElsewhere_TellsTheUser()
        {
            await SeedTwoReports();
            var reports = OpenReports();
            WaitForReport(reports, "Anamneza jedan");
            var form = OpenEditReportForm(reports);
            await Db.Query<int>("DELETE FROM dbo._css_Nalaz WHERE acNalaz = '000001'; SELECT 1");
            FillReport(form, dg: "Izmena");

            Save(form);

            Assert.NotNull(App.WaitForMessageBox("greška"));
        }

        // ============================================================ ultrasound (UZ)

        [Fact]
        public async Task TheUltrasoundForm_StartsWithTheTemplateInTheAnamneza()
        {
            await SeedBasics();
            await Db.SeedSchema("UZ ABDOMENA I BUBREGA", "Jetra: uredna\r\nBubrezi: uredni");
            var form = OpenNewUltrasoundForm(OpenReports());

            Assert.True(Ui.WaitUntil(() => form.TextOf("Anamneza") == "Jetra: uredna\r\nBubrezi: uredni"));
        }

        [Fact]
        public async Task AnUltrasoundReport_IsSavedLikeAnyOtherReport_ForThePatient()
        {
            await SeedBasics();
            await Db.SeedSchema("UZ ABDOMENA I BUBREGA", "Jetra: uredna");
            var reports = OpenReports();
            var form = OpenNewUltrasoundForm(reports);
            Assert.True(Ui.WaitUntil(() => form.TextOf("Anamneza") == "Jetra: uredna"));
            SelectDoctor(form, JelenaName);
            FillReport(form, dg: "Uredan nalaz", th: "Nema", control: "Po potrebi");

            Save(form);
            AnswerNoToPrint();

            Assert.True(App.WaitUntilClosed(NewReportTitle));
            var saved = Assert.Single(await StoredReports());
            Assert.Equal(Patient, saved.acSubject);
            Assert.Equal("Jetra: uredna", saved.Anamneza);
        }

        [Fact]
        public async Task AMissingUltrasoundTemplate_ShowsAMessage_AndTheProgramKeepsRunning()
        {
            await SeedBasics();
            var reports = OpenReports();

            reports.Press("AddNewUZButton");

            Assert.True(Ui.WaitUntil(() => App.IsWindowOpen("greška") || App.IsWindowOpen("Greška")));
            Assert.False(App.HasExited);
        }
    }
}
