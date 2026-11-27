using FlaUI.Core.AutomationElements;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    public class PatientFormTests : UiTestBase
    {
        private class StoredPatient
        {
            public string AcSubject { get; set; } = "";
            public string AcName2 { get; set; } = "";
            public string AdBirthDate { get; set; } = "";
            public string? AcAddress { get; set; }
            public string? AcFieldSA { get; set; }
            public string? AcFieldSC { get; set; }
            public string? AcFieldSD { get; set; }
            public string? AcFieldSE { get; set; }
            public int AcFieldSF { get; set; }
            public string? AcFieldSG { get; set; }
            public string? AcFieldSH { get; set; }
            public int AcFieldSI { get; set; }
            public string AcSupplier { get; set; } = "";
        }

        public PatientFormTests(TestDatabase db) : base(db) { }

        // ------------------------------------------------------------ helpers

        private Window OpenAddForm(Window patients)
        {
            patients.FindByName("Dodaj pacijenta").Press();
            var form = App.WaitForWindow(NewPatientTitle);
            form.SetForeground();
            return form;
        }

        private Window OpenEditForm(Window patients, string fullName)
        {
            Assert.True(Ui.WaitUntil(() => Rows(patients).Any(r => r.FullName == fullName)), fullName + " is not in the list.");
            Rows(patients).Single(r => r.FullName == fullName).Button("EditPatientButton").Press();
            var form = App.WaitForWindow(EditPatientTitle);
            form.SetForeground();
            return form;
        }

        private static void Fill(Window form, string first = "", string last = "", string day = "", string month = "",
            string year = "", string place = "", string address = "", string phone = "", string father = "",
            string fatherJob = "", string fatherYear = "", string mother = "", string motherJob = "", string motherYear = "")
        {
            void Put(string id, string value)
            {
                if (value.Length > 0) form.Find(id).Paste(value);
            }

            Put("FirstNameBox", first);
            Put("LastNameBox", last);
            Put("DayTextBox", day);
            Put("MonthTextBox", month);
            Put("YearTextBox", year);
            Put("PlaceOfBirthBox", place);
            Put("AddressBox", address);
            Put("PhoneBox", phone);
            Put("FathersNameBox", father);
            Put("FathersOccupationBox", fatherJob);
            Put("FathersYearBox", fatherYear);
            Put("MothersNameBox", mother);
            Put("MothersOccupationBox", motherJob);
            Put("MothersYearBox", motherYear);
        }

        private static void Save(Window form) => form.Press("ConfirmButton");

        private async Task<List<StoredPatient>> StoredPatients() =>
            await Db.Query<StoredPatient>("SELECT * FROM dbo.THE_SetSubj WHERE acSupplier = 'F' ORDER BY acSubject");

        // ============================================================ adding a patient

        [Fact]
        public async Task TheAddForm_OpensEmpty()
        {
            await SeedBasics();
            var form = OpenAddForm(Start());

            Assert.Equal("", form.TextOf("FirstNameBox"));
            Assert.Equal("", form.TextOf("LastNameBox"));
            Assert.Equal("", form.TextOf("DayTextBox"));
            Assert.Equal("", form.TextOf("MonthTextBox"));
            Assert.Equal("", form.TextOf("YearTextBox"));
            Assert.Equal("", form.TextOf("AddressBox"));
            Assert.Equal("", form.TextOf("PhoneBox"));
        }

        [Fact]
        public async Task SavingAnEmptyForm_ListsWhatIsMissing_KeepsTheFormOpen_AndSavesNothing()
        {
            await SeedBasics();
            var form = OpenAddForm(Start());

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("Obavezno je uneti ime pacijenta", message.Text);
            Assert.Contains("Obavezno je uneti prezime pacijenta", message.Text);
            Assert.Contains("Polje za dan je obavezno", message.Text);
            Assert.Contains("Polje za mesec je obavezno", message.Text);
            Assert.Contains("Polje za godinu je obavezno", message.Text);
            message.ClickOk();
            Assert.True(App.IsWindowOpen(NewPatientTitle));
            Assert.Equal(6, (await StoredPatients()).Count);
        }

        [Fact]
        public async Task WithoutAFirstName_OnlyTheFirstNameIsAskedFor()
        {
            var form = OpenAddForm(Start());
            Fill(form, last: "Petrović", day: "12", month: "03", year: "2015");

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("Obavezno je uneti ime pacijenta", message.Text);
            Assert.DoesNotContain("Obavezno je uneti prezime", message.Text);
            message.ClickOk();
            Assert.Empty(await StoredPatients());
        }

        [Fact]
        public async Task WithoutALastName_OnlyTheLastNameIsAskedFor()
        {
            var form = OpenAddForm(Start());
            Fill(form, first: "Marko", day: "12", month: "03", year: "2015");

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("Obavezno je uneti prezime pacijenta", message.Text);
            Assert.DoesNotContain("Obavezno je uneti ime pacijenta", message.Text);
            message.ClickOk();
            Assert.Empty(await StoredPatients());
        }

        [Fact]
        public async Task AValidPatient_IsSaved_TheFormCloses_AndThePatientAppearsInTheList()
        {
            var patients = Start();
            var form = OpenAddForm(patients);
            Fill(form, first: "Nikola", last: "Nikolić", day: "5", month: "9", year: "2012");

            Save(form);

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            AssertListShows(patients, "Nikola Nikolić");
            var saved = Assert.Single(await StoredPatients());
            Assert.Equal("000001", saved.AcSubject);
            Assert.Equal("Nikola Nikolić", saved.AcName2.Trim());
            Assert.Equal("2012-09-05", saved.AdBirthDate);
            Assert.Equal("F", saved.AcSupplier);
        }

        [Fact]
        public async Task EveryFieldOfTheForm_EndsUpInTheRightColumn()
        {
            var patients = Start();
            var form = OpenAddForm(patients);
            Fill(form, "Jovana", "Jovanović", "28", "02", "2010", "Novi Sad", "Zmaj Jovina 4", "063 123 456",
                "Petar", "Inženjer", "1980", "Marija", "Lekar", "1982");

            Save(form);

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            var saved = Assert.Single(await StoredPatients());
            Assert.Equal("Jovana Jovanović", saved.AcName2);
            Assert.Equal("2010-02-28", saved.AdBirthDate);
            Assert.Equal("Novi Sad", saved.AcFieldSA);
            Assert.Equal("Zmaj Jovina 4", saved.AcAddress);
            Assert.Equal("063 123 456", saved.AcFieldSC);
            Assert.Equal("Petar", saved.AcFieldSD);
            Assert.Equal("Inženjer", saved.AcFieldSE);
            Assert.Equal(1980, saved.AcFieldSF);
            Assert.Equal("Marija", saved.AcFieldSG);
            Assert.Equal("Lekar", saved.AcFieldSH);
            Assert.Equal(1982, saved.AcFieldSI);
        }

        [Fact]
        public async Task SerbianLetters_SurviveTheWholeWay()
        {
            var patients = Start();
            var form = OpenAddForm(patients);
            Fill(form, first: "Šćepan", last: "Đurđević-Čolić", day: "1", month: "1", year: "2000", address: "Žabalj, Ćirpanova");

            Save(form);

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            AssertListShows(patients, "Šćepan Đurđević-Čolić");
            Assert.Equal("Žabalj, Ćirpanova", (await StoredPatients()).Single().AcAddress);
        }

        [Fact]
        public async Task TheNumbersOfTheNewPatients_CountUp()
        {
            var patients = Start();
            foreach (var name in new[] { "Prvi", "Drugi", "Treći" })
            {
                var form = OpenAddForm(patients);
                Fill(form, first: name, last: "Test", day: "1", month: "1", year: "2000");
                Save(form);
                Assert.True(App.WaitUntilClosed(NewPatientTitle));
            }

            Assert.Equal(new[] { "000001", "000002", "000003" }, (await StoredPatients()).Select(p => p.AcSubject));
        }

        // ---------- the birth date

        [Theory]
        [InlineData("", "3", "2015", "Polje za dan je obavezno")]
        [InlineData("12", "", "2015", "Polje za mesec je obavezno")]
        [InlineData("12", "3", "", "Polje za godinu je obavezno")]
        [InlineData("31", "2", "2015", "nije validan")]
        [InlineData("30", "2", "2016", "nije validan")]
        [InlineData("29", "2", "2015", "nije validan")]
        [InlineData("0", "3", "2015", "nije validan")]
        [InlineData("32", "3", "2015", "nije validan")]
        [InlineData("12", "0", "2015", "nije validan")]
        [InlineData("12", "13", "2015", "nije validan")]
        [InlineData("31", "4", "2015", "nije validan")]
        public async Task AnImpossibleOrIncompleteBirthDate_IsRefused_AndNothingIsSaved(string day, string month, string year, string expected)
        {
            var form = OpenAddForm(Start());
            Fill(form, first: "Marko", last: "Marković", day: day, month: month, year: year);

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains(expected, message.Text);
            message.ClickOk();
            Assert.True(App.IsWindowOpen(NewPatientTitle));
            Assert.Empty(await StoredPatients());
        }

        [Fact]
        public async Task ABirthDateInTheFuture_IsRefused()
        {
            var form = OpenAddForm(Start());
            var tomorrow = DateTime.Today.AddDays(1);
            Fill(form, first: "Marko", last: "Marković",
                day: tomorrow.Day.ToString(), month: tomorrow.Month.ToString(), year: tomorrow.Year.ToString());

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("ne može biti u budućnosti", message.Text);
            message.ClickOk();
            Assert.Empty(await StoredPatients());
        }

        [Fact]
        public async Task TodayAsTheBirthDate_IsAccepted()
        {
            var form = OpenAddForm(Start());
            var today = DateTime.Today;
            Fill(form, first: "Novorođenče", last: "Danas",
                day: today.Day.ToString(), month: today.Month.ToString(), year: today.Year.ToString());

            Save(form);

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Assert.Equal(today.ToString("yyyy-MM-dd"), (await StoredPatients()).Single().AdBirthDate);
        }

        [Fact]
        public async Task The29thOfFebruaryOfALeapYear_IsAccepted()
        {
            var form = OpenAddForm(Start());
            Fill(form, first: "Prestupni", last: "Dan", day: "29", month: "2", year: "2016");

            Save(form);

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Assert.Equal("2016-02-29", (await StoredPatients()).Single().AdBirthDate);
        }

        [Theory]
        [InlineData("1", "1", "1900", "1900-01-01")]
        [InlineData("31", "12", "1999", "1999-12-31")]
        [InlineData("01", "01", "2000", "2000-01-01")]
        public async Task OrdinaryDates_AreSavedInTheSameWayWhateverHowTheyAreTyped(string day, string month, string year, string stored)
        {
            var form = OpenAddForm(Start());
            Fill(form, first: "Marko", last: "Marković", day: day, month: month, year: year);

            Save(form);

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Assert.Equal(stored, (await StoredPatients()).Single().AdBirthDate);
        }

        [Theory]
        [InlineData("abc", "3", "2015", "Dan mora biti broj")]
        [InlineData("12", "xx", "2015", "Mesec mora biti broj")]
        [InlineData("12", "3", "godina", "Godina mora biti broj")]
        public async Task LettersInTheDateBoxes_AreRefused_WhenTheyGetThroughTheKeyboardFilter(string day, string month, string year, string expected)
        {
            // The boxes only accept digits when typed; this checks the program also copes with letters that
            // arrive another way (pasting).
            var form = OpenAddForm(Start());
            Fill(form, first: "Marko", last: "Marković", day: day, month: month, year: year);

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains(expected, message.Text);
            message.ClickOk();
            Assert.Empty(await StoredPatients());
        }

        // ---------- cancelling

        [Fact]
        public async Task CancellingTheNewPatientFormAfterTyping_Asks_AndNoKeepsTheForm()
        {
            var form = OpenAddForm(Start());
            Fill(form, first: "Nešto");

            form.Press("PonistiButton");

            var question = App.WaitForMessageBox("Confirm Exit");
            question.ClickNo();
            Assert.True(App.IsWindowOpen(NewPatientTitle));
            Assert.Equal("Nešto", form.TextOf("FirstNameBox"));
        }

        [Fact]
        public async Task CancellingAnUntouchedNewPatientForm_ClosesWithoutAsking()
        {
            var form = OpenAddForm(Start());

            form.Press("PonistiButton");

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task CancellingANewPatientFormWhereTheTextWasTypedAndThenErased_ClosesWithoutAsking()
        {
            var form = OpenAddForm(Start());
            Fill(form, first: "Nešto", day: "5");
            form.Find("FirstNameBox").Paste("");
            form.Find("DayTextBox").Paste("");

            form.Press("PonistiButton");

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task CancellingANewPatientFormWithOnlyTheBirthYearTyped_Asks()
        {
            var form = OpenAddForm(Start());
            Fill(form, year: "2000");

            form.Press("PonistiButton");

            Assert.NotNull(App.WaitForMessageBox("Confirm Exit"));
        }

        [Fact]
        public async Task CancellingTheNewPatientForm_AndAnsweringYes_ClosesItWithoutSaving()
        {
            await SeedBasics();
            var form = OpenAddForm(Start());
            Fill(form, first: "Nece", last: "Biti", day: "1", month: "1", year: "2000");

            form.Press("PonistiButton");
            App.WaitForMessageBox("Confirm Exit").ClickYes();

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Assert.Equal(6, (await StoredPatients()).Count);
        }

        [Fact]
        public async Task TheXButtonOfTheForm_ClosesItWithoutAsking()
        {
            var form = OpenAddForm(Start());
            Fill(form, first: "Nešto");

            form.Close();

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        // ---------- when the database refuses

        [Fact]
        public async Task ATooLongName_ShowsADatabaseMessage_KeepsTheForm_AndSavesNothing()
        {
            var form = OpenAddForm(Start());
            Fill(form, first: new string('a', 200), last: new string('b', 100), day: "1", month: "1", year: "2000");

            Save(form);

            var message = App.WaitForMessageBox("Greška u bazi podataka");
            message.ClickOk();
            Assert.True(App.IsWindowOpen(NewPatientTitle));
            Assert.False(App.HasExited);
            Assert.Empty(await StoredPatients());
        }

        [Fact]
        public async Task PressingSaveTwiceQuickly_SavesThePatientOnlyOnce()
        {
            var patients = Start();
            var form = OpenAddForm(patients);
            Fill(form, first: "Dvaput", last: "Kliknut", day: "1", month: "1", year: "2000");

            var button = form.Find("ConfirmButton");
            button.Press();
            try { button.Press(); } catch { /* the form may already be gone */ }

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            Thread.Sleep(1000);
            Assert.Single(await StoredPatients());
        }

        [Fact]
        public async Task AfterSaving_TheListRunsTheCurrentSearchAgain()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "ana");
            AssertListShows(patients, "Ana Anić");

            var form = OpenAddForm(patients);
            Fill(form, first: "Anabela", last: "Nova", day: "1", month: "1", year: "2000");
            Save(form);

            Assert.True(App.WaitUntilClosed(NewPatientTitle));
            AssertListShows(patients, "Ana Anić", "Anabela Nova");
        }

        // ============================================================ editing a patient

        [Fact]
        public async Task TheEditForm_IsFilledWithEverythingAboutThePatient()
        {
            await Db.SeedPatient("000001", "Marko", "Petrović", "2015-03-12", "Knez Mihailova 5", "064 111 222");
            var form = OpenEditForm(Start(), "Marko Petrović");

            Assert.Equal("Marko", form.TextOf("FirstNameBox"));
            Assert.Equal("Petrović", form.TextOf("LastNameBox"));
            Assert.Equal("12", form.TextOf("DayTextBox"));
            Assert.Equal("3", form.TextOf("MonthTextBox"));
            Assert.Equal("2015", form.TextOf("YearTextBox"));
            Assert.Equal("Knez Mihailova 5", form.TextOf("AddressBox"));
            Assert.Equal("064 111 222", form.TextOf("PhoneBox"));
        }

        [Fact]
        public async Task EditingWithoutChangingAnything_ClosesSilently()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");

            form.Press("PonistiButton");

            Assert.True(App.WaitUntilClosed(EditPatientTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task EditingAndChangingSomething_AsksBeforeClosing()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            Fill(form, address: "Nova adresa 99");

            form.Press("PonistiButton");

            var question = App.WaitForMessageBox("Confirm Exit");
            question.ClickNo();
            Assert.True(App.IsWindowOpen(EditPatientTitle));
            Assert.Equal("Nova adresa 99", form.TextOf("AddressBox"));
        }

        [Fact]
        public async Task EditingAndAnsweringYes_ClosesWithoutSavingTheChange()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            Fill(form, address: "Nova adresa 99");

            form.Press("PonistiButton");
            App.WaitForMessageBox("Confirm Exit").ClickYes();

            Assert.True(App.WaitUntilClosed(EditPatientTitle));
            Assert.Equal("Knez Mihailova 5", (await StoredPatients()).Single(p => p.AcSubject == "000001").AcAddress);
        }

        [Fact]
        public async Task ChangingAValueAndChangingItBack_CountsAsNoChange()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            Fill(form, address: "Nova adresa 99");
            Fill(form, address: "Knez Mihailova 5");

            form.Press("PonistiButton");

            Assert.True(App.WaitUntilClosed(EditPatientTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Theory]
        [InlineData("DayTextBox", "13")]
        [InlineData("MonthTextBox", "4")]
        [InlineData("YearTextBox", "2014")]
        public async Task ChangingAPartOfTheBirthDate_CountsAsAChange(string box, string value)
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            form.Find(box).Paste(value);

            form.Press("PonistiButton");

            Assert.NotNull(App.WaitForMessageBox("Confirm Exit"));
        }

        [Fact]
        public async Task TheDayWrittenWithALeadingZero_IsTheSameDay()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            form.Find("DayTextBox").Paste("012");
            form.Find("DayTextBox").Paste("12");
            form.Find("MonthTextBox").Paste("03");

            form.Press("PonistiButton");

            Assert.True(App.WaitUntilClosed(EditPatientTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task SavingAnEdit_ChangesThatPatientOnly_AndTheListShowsIt()
        {
            await SeedBasics();
            var patients = Start();
            var form = OpenEditForm(patients, "Marko Petrović");
            Fill(form, first: "Marko", last: "Petrović-Njegoš", address: "Nova adresa 99", phone: "065 000 111");

            Save(form);

            Assert.True(App.WaitUntilClosed(EditPatientTitle));
            AssertListShows(patients, "Marko Petrović-Njegoš", "Ana Anić", "Đorđe Ćosić", "Šćepan Čolić", "Žarko Živković", "Marko Marković");
            var all = await StoredPatients();
            var changed = all.Single(p => p.AcSubject == "000001");
            Assert.Equal("Marko Petrović-Njegoš", changed.AcName2);
            Assert.Equal("Nova adresa 99", changed.AcAddress);
            Assert.Equal("065 000 111", changed.AcFieldSC);
            Assert.Equal("2015-03-12", changed.AdBirthDate);
            Assert.Equal("Ana Anić", all.Single(p => p.AcSubject == "000002").AcName2);
            Assert.Equal(6, all.Count);
        }

        [Fact]
        public async Task EditingTheDate_IsSavedInTheSameFormatAsANewPatient()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            Fill(form, day: "1", month: "2", year: "2013");

            Save(form);

            Assert.True(App.WaitUntilClosed(EditPatientTitle));
            Assert.Equal("2013-02-01", (await StoredPatients()).Single(p => p.AcSubject == "000001").AdBirthDate);
        }

        [Fact]
        public async Task EditingARowWithAnUnreadableBirthDate_LeavesTheDateEmpty_AndAsksForOne()
        {
            await Db.SeedPatient("000001", "Los", "Datum", "nepoznato");
            var form = OpenEditForm(Start(), "Los Datum");

            Assert.Equal("", form.TextOf("DayTextBox"));
            Assert.Equal("", form.TextOf("MonthTextBox"));
            Assert.Equal("", form.TextOf("YearTextBox"));

            Save(form);

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("Polje za dan je obavezno", message.Text);
            message.ClickOk();
        }

        [Fact]
        public async Task AFirstNameOfTwoWords_IsShownInTheEditFormSplitAtTheFirstSpace()
        {
            await Db.SeedPatient("000001", "Ana", "Marija Kovač", "2000-01-01");
            var form = OpenEditForm(Start(), "Ana Marija Kovač");

            Assert.Equal("Ana", form.TextOf("FirstNameBox"));
            Assert.Equal("Marija Kovač", form.TextOf("LastNameBox"));
        }

        [Fact]
        public async Task EditingAPatientThatWasRemovedElsewhere_ShowsAMessage_AndTheProgramKeepsRunning()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            await Db.Query<int>("DELETE FROM dbo.THE_SetSubj WHERE acSubject = '000001'; SELECT 1");
            Fill(form, address: "Nova adresa");

            Save(form);

            var message = App.WaitForMessageBox("Neočekivana greška");
            message.ClickOk();
            Assert.False(App.HasExited);
        }

        [Fact]
        public async Task TheXButtonOfTheEditForm_ClosesItWithoutAsking()
        {
            await SeedBasics();
            var form = OpenEditForm(Start(), "Marko Petrović");
            Fill(form, address: "Nova adresa");

            form.Close();

            Assert.True(App.WaitUntilClosed(EditPatientTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }
    }
}
