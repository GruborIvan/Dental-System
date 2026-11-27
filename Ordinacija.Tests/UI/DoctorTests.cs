using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    public class DoctorTests : UiTestBase
    {
        private class StoredDoctor
        {
            public string AcSubject { get; set; } = "";
            public string AcName2 { get; set; } = "";
            public string AdBirthDate { get; set; } = "";
            public string? AcFieldSC { get; set; }
            public string AcSupplier { get; set; } = "";
        }

        public DoctorTests(TestDatabase db) : base(db) { }

        // ------------------------------------------------------------ helpers

        private Window OpenDoctors()
        {
            var patients = Start();
            patients.FindByName("Pregled doktora").Press();
            var doctors = App.WaitForWindow(DoctorsTitle);
            doctors.SetForeground();
            return doctors;
        }

        private static List<string> DoctorNames(Window doctors)
        {
            var list = doctors.Find("DoctorsListView");
            return list.FindAllChildren(list.ConditionFactory.ByControlType(ControlType.DataItem))
                .Select(item => string.Join(" ", item
                    .FindAllDescendants(item.ConditionFactory.ByControlType(ControlType.Text))
                    .Select(t => t.Name).Where(n => !string.IsNullOrEmpty(n)).Take(2)))
                .ToList();
        }

        private static void AssertDoctorsShown(Window doctors, params string[] expected)
        {
            var ok = Ui.WaitUntil(() => DoctorNames(doctors).OrderBy(n => n).SequenceEqual(expected.OrderBy(n => n)));
            Assert.True(ok, "The doctors list shows [" + string.Join(", ", DoctorNames(doctors)) + "]");
        }

        private Window OpenAddForm(Window doctors)
        {
            doctors.FindByName("Dodaj novog doktora").Press();
            var form = App.WaitForWindow(NewDoctorTitle);
            form.SetForeground();
            return form;
        }

        private Window OpenEditForm(Window doctors, string name)
        {
            Assert.True(Ui.WaitUntil(() => DoctorNames(doctors).Contains(name)));
            var list = doctors.Find("DoctorsListView");
            var row = list.FindAllChildren(list.ConditionFactory.ByControlType(ControlType.DataItem))
                .Single(i => string.Join(" ", i.FindAllDescendants(i.ConditionFactory.ByControlType(ControlType.Text))
                    .Select(t => t.Name).Where(n => !string.IsNullOrEmpty(n)).Take(2)) == name);
            row.Find("EditDoctorButton").Press();
            var form = App.WaitForWindow(EditDoctorTitle);
            form.SetForeground();
            return form;
        }

        private static void Fill(Window form, string first = "", string last = "", string day = "", string month = "",
            string year = "", string phone = "")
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
            Put("PhoneBox", phone);
        }

        private async Task<List<StoredDoctor>> StoredDoctors() =>
            await Db.Query<StoredDoctor>("SELECT acSubject, acName2, AdBirthDate, acFieldSC, acSupplier FROM dbo.THE_SetSubj WHERE acSupplier = 'T' ORDER BY acSubject");

        // ============================================================ the list

        [Fact]
        public async Task OnlyDoctorsAreListed_NotPatients()
        {
            await SeedBasics();
            var doctors = OpenDoctors();

            AssertDoctorsShown(doctors, "Jelena Doktorić", "Petar Lekarić");
        }

        [Fact]
        public void WithoutDoctors_TheListIsEmpty()
        {
            var doctors = OpenDoctors();

            Thread.Sleep(1000);
            Assert.Empty(DoctorNames(doctors));
        }

        [Fact]
        public async Task TheBirthDateOfADoctor_IsShownAsDayMonthYear()
        {
            await SeedBasics();
            var doctors = OpenDoctors();
            Assert.True(Ui.WaitUntil(() => DoctorNames(doctors).Count == 2));

            Assert.True(doctors.IsShownByName("02.11.1978."));
        }

        [Fact]
        public async Task ADoctorWithAnUnreadableBirthDate_DoesNotStopTheListFromLoading()
        {
            await Db.SeedSubject("000001", "Dobar Doktor", "T");
            await Db.SeedSubject("000002", "Los Datum", "T", "nepoznato");
            var doctors = OpenDoctors();

            AssertDoctorsShown(doctors, "Dobar Doktor", "Los Datum");
        }

        [Fact]
        public async Task TheBackButton_ClosesTheDoctorsWindow_AndThePatientListRemains()
        {
            await SeedBasics();
            var doctors = OpenDoctors();

            doctors.Press("ReturnButton");

            Assert.True(App.WaitUntilClosed(DoctorsTitle));
            Assert.True(App.IsWindowOpen(PatientsTitle));
        }

        // ============================================================ adding

        [Fact]
        public async Task SavingAnEmptyDoctorForm_ListsWhatIsMissing_AndSavesNothing()
        {
            var form = OpenAddForm(OpenDoctors());

            form.Press("ConfirmButton");

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("Obavezno je uneti ime doktora", message.Text);
            Assert.Contains("Obavezno je uneti prezime doktora", message.Text);
            Assert.Contains("Polje za dan je obavezno", message.Text);
            message.ClickOk();
            Assert.True(App.IsWindowOpen(NewDoctorTitle));
            Assert.Empty(await StoredDoctors());
        }

        [Fact]
        public async Task AValidDoctor_IsSaved_AsADoctor_AndAppearsInTheList()
        {
            var doctors = OpenDoctors();
            var form = OpenAddForm(doctors);
            Fill(form, "Milica", "Milić", "15", "6", "1980", "064 555 666");

            form.Press("ConfirmButton");

            Assert.True(App.WaitUntilClosed(NewDoctorTitle));
            AssertDoctorsShown(doctors, "Milica Milić");
            var saved = Assert.Single(await StoredDoctors());
            Assert.Equal("000001", saved.AcSubject);
            Assert.Equal("Milica Milić", saved.AcName2.Trim());
            Assert.Equal("1980-06-15", saved.AdBirthDate);
            Assert.Equal("064 555 666", saved.AcFieldSC);
            Assert.Equal("T", saved.AcSupplier);
        }

        [Fact]
        public async Task ANewDoctor_IsNotListedAsAPatient()
        {
            var doctors = OpenDoctors();
            var form = OpenAddForm(doctors);
            Fill(form, "Milica", "Milić", "15", "6", "1980");
            form.Press("ConfirmButton");
            Assert.True(App.WaitUntilClosed(NewDoctorTitle));
            doctors.Close();

            var patients = App.WaitForWindow(PatientsTitle);
            patients.Find("SearchButton").Press();
            Thread.Sleep(1000);

            Assert.Empty(Names(patients));
        }

        [Fact]
        public async Task SerbianLettersInADoctorsName_AreKept()
        {
            var doctors = OpenDoctors();
            var form = OpenAddForm(doctors);
            Fill(form, "Đorđe", "Šćekić", "1", "1", "1970");

            form.Press("ConfirmButton");

            Assert.True(App.WaitUntilClosed(NewDoctorTitle));
            AssertDoctorsShown(doctors, "Đorđe Šćekić");
        }

        [Theory]
        [InlineData("31", "2", "1980", "nije validan")]
        [InlineData("0", "5", "1980", "nije validan")]
        [InlineData("10", "13", "1980", "nije validan")]
        [InlineData("", "5", "1980", "Polje za dan je obavezno")]
        [InlineData("10", "", "1980", "Polje za mesec je obavezno")]
        [InlineData("10", "5", "", "Polje za godinu je obavezno")]
        public async Task AnImpossibleOrIncompleteBirthDate_IsRefused(string day, string month, string year, string expected)
        {
            var form = OpenAddForm(OpenDoctors());
            Fill(form, "Marko", "Marković", day, month, year);

            form.Press("ConfirmButton");

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains(expected, message.Text);
            message.ClickOk();
            Assert.Empty(await StoredDoctors());
        }

        [Fact]
        public async Task ABirthDateInTheFuture_IsRefused()
        {
            var form = OpenAddForm(OpenDoctors());
            var tomorrow = DateTime.Today.AddDays(1);
            Fill(form, "Marko", "Marković", tomorrow.Day.ToString(), tomorrow.Month.ToString(), tomorrow.Year.ToString());

            form.Press("ConfirmButton");

            var message = App.WaitForMessageBox("Nepotpun unos");
            Assert.Contains("ne može biti u budućnosti", message.Text);
            message.ClickOk();
            Assert.Empty(await StoredDoctors());
        }

        [Fact]
        public async Task ATooLongName_ShowsADatabaseMessage_KeepsTheForm_AndSavesNothing()
        {
            var form = OpenAddForm(OpenDoctors());
            Fill(form, new string('a', 200), new string('b', 100), "1", "1", "1970");

            form.Press("ConfirmButton");

            App.WaitForMessageBox("Greška u bazi podataka").ClickOk();
            Assert.True(App.IsWindowOpen(NewDoctorTitle));
            Assert.Empty(await StoredDoctors());
        }

        [Fact]
        public async Task PressingSaveTwiceQuickly_SavesTheDoctorOnlyOnce()
        {
            var doctors = OpenDoctors();
            var form = OpenAddForm(doctors);
            Fill(form, "Dvaput", "Kliknut", "1", "1", "1970");

            var button = form.Find("ConfirmButton");
            button.Press();
            try { button.Press(); } catch { /* the form may already be gone */ }

            Assert.True(App.WaitUntilClosed(NewDoctorTitle));
            Thread.Sleep(1000);
            Assert.Single(await StoredDoctors());
        }

        // ---------- cancelling the add form

        [Fact]
        public void CancellingAnUntouchedAddForm_ClosesSilently()
        {
            var form = OpenAddForm(OpenDoctors());

            form.Press("PonistiButton");

            Assert.True(App.WaitUntilClosed(NewDoctorTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public void CancellingAfterTyping_Asks_AndNoKeepsTheForm()
        {
            var form = OpenAddForm(OpenDoctors());
            Fill(form, first: "Nešto");

            form.Press("PonistiButton");

            App.WaitForMessageBox("Confirm Exit").ClickNo();
            Assert.True(App.IsWindowOpen(NewDoctorTitle));
            Assert.Equal("Nešto", form.TextOf("FirstNameBox"));
        }

        [Fact]
        public async Task CancellingAfterTyping_AndAnsweringYes_ClosesWithoutSaving()
        {
            var form = OpenAddForm(OpenDoctors());
            Fill(form, "Nece", "Biti", "1", "1", "1970");

            form.Press("PonistiButton");
            App.WaitForMessageBox("Confirm Exit").ClickYes();

            Assert.True(App.WaitUntilClosed(NewDoctorTitle));
            Assert.Empty(await StoredDoctors());
        }

        // ============================================================ editing

        [Fact]
        public async Task TheEditForm_IsFilledWithTheDoctor()
        {
            await Db.SeedSubject("000001", "Jelena Doktorić", "T", "1978-11-02");
            var form = OpenEditForm(OpenDoctors(), "Jelena Doktorić");

            Assert.Equal("Jelena", form.TextOf("FirstNameBox"));
            Assert.Equal("Doktorić", form.TextOf("LastNameBox"));
            Assert.Equal("2", form.TextOf("DayTextBox"));
            Assert.Equal("11", form.TextOf("MonthTextBox"));
            Assert.Equal("1978", form.TextOf("YearTextBox"));
        }

        [Fact]
        public async Task EditingWithoutChanges_ClosesSilently()
        {
            await SeedBasics();
            var form = OpenEditForm(OpenDoctors(), "Jelena Doktorić");

            form.Press("PonistiButton");

            Assert.True(App.WaitUntilClosed(EditDoctorTitle));
            Assert.False(App.IsWindowOpen("Confirm Exit"));
        }

        [Fact]
        public async Task EditingWithAChange_AsksBeforeClosing()
        {
            await SeedBasics();
            var form = OpenEditForm(OpenDoctors(), "Jelena Doktorić");
            Fill(form, phone: "060 123 456");

            form.Press("PonistiButton");

            App.WaitForMessageBox("Confirm Exit").ClickNo();
            Assert.True(App.IsWindowOpen(EditDoctorTitle));
        }

        [Fact]
        public async Task SavingAnEdit_ChangesThatDoctorOnly()
        {
            await SeedBasics();
            var doctors = OpenDoctors();
            var form = OpenEditForm(doctors, "Jelena Doktorić");
            Fill(form, last: "Nova-Prezimenić", phone: "060 123 456");

            form.Press("ConfirmButton");

            Assert.True(App.WaitUntilClosed(EditDoctorTitle));
            AssertDoctorsShown(doctors, "Jelena Nova-Prezimenić", "Petar Lekarić");
            var all = await StoredDoctors();
            Assert.Equal("060 123 456", all.Single(d => d.AcSubject == "000007").AcFieldSC);
            Assert.Equal("Petar Lekarić", all.Single(d => d.AcSubject == "000008").AcName2.Trim());
            Assert.Equal("1978-11-02", all.Single(d => d.AcSubject == "000007").AdBirthDate);
        }
    }
}
