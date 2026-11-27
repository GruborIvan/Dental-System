using System.Diagnostics;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    public class PatientListTests : UiTestBase
    {
        private static readonly string[] AllSix =
            { "Marko Petrović", "Ana Anić", "Đorđe Ćosić", "Šćepan Čolić", "Žarko Živković", "Marko Marković" };

        public PatientListTests(TestDatabase db) : base(db) { }

        // ------------------------------------------------------------ what is shown

        [Fact]
        public async Task AllPatientsAreListed_AndNoDoctors()
        {
            await SeedBasics();
            var patients = Start();

            AssertListShows(patients, AllSix);
        }

        [Fact]
        public async Task TheBirthDateIsShownAsDayMonthYearWithADotAtTheEnd()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            var row = Rows(patients).Single(r => r.FullName == "Marko Petrović");

            Assert.Equal("12.03.2015.", row.BirthDate);
        }

        [Fact]
        public async Task EveryRow_HasTheFourActionButtons()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            var row = Rows(patients).First();

            Assert.NotNull(row.Button("EditPatientButton"));
            Assert.NotNull(row.Button("AddNewMedicalReportButton"));
            Assert.NotNull(row.Button("OpenReportsButton"));
            Assert.NotNull(row.Button("PrintButton"));
        }

        [Fact]
        public async Task ThePatientsStayInTheOrderTheDatabaseGivesThem()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            var order = Names(patients);

            Assert.Equal(new[] { "Marko Petrović", "Ana Anić", "Đorđe Ćosić", "Šćepan Čolić", "Žarko Živković", "Marko Marković" }, order);
        }

        [Fact]
        public async Task APatientWhoseBirthDateCannotBeRead_IsStillListed_WithoutBreakingTheList()
        {
            await Db.SeedPatient("000001", "Dobar", "Pacijent", "2000-01-01");
            await Db.SeedPatient("000002", "Los", "Datum", "nepoznato");
            await Db.SeedPatient("000003", "Prazan", "Datum", "");
            var patients = Start();

            AssertListShows(patients, "Dobar Pacijent", "Los Datum", "Prazan Datum");
        }

        [Fact]
        public async Task ANameWithSeveralWords_IsShownInTheListSplitAtTheFirstSpace()
        {
            await Db.SeedPatient("000001", "Ana", "Marija Kovač");
            var patients = Start();

            AssertListShows(patients, "Ana Marija Kovač");
            var row = Rows(patients).Single();
            Assert.Equal("Ana", row.First);
            Assert.Equal("Marija Kovač", row.Last);
        }

        // ------------------------------------------------------------ typing does not search

        [Fact]
        public async Task TypingWithoutEnter_DoesNotChangeTheList()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            patients.Find("SearchTextBox").SetText("ana");
            Thread.Sleep(1500);

            AssertListShows(patients, AllSix);
        }

        // ------------------------------------------------------------ emptying the box brings everyone back

        [Fact]
        public async Task EmptyingTheBoxAfterASearch_ShowsEveryoneAgain_WithoutPressingSearch()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "ana");
            AssertListShows(patients, "Ana Anić");

            patients.Find("SearchTextBox").SetText("");

            AssertListShows(patients, AllSix);
        }

        [Fact]
        public async Task ABoxWithOnlySpaces_CountsAsEmpty_AndShowsEveryone()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "ana");
            AssertListShows(patients, "Ana Anić");

            patients.Find("SearchTextBox").SetText("   ");

            AssertListShows(patients, AllSix);
        }

        [Fact]
        public async Task EmptyingTheBoxAfterASearchWithoutResults_ShowsEveryone_AndTheEmptyMessageGoes()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "zzzz");
            Assert.True(Ui.WaitUntil(() => patients.IsShownByName("Nema rezultata")));

            patients.Find("SearchTextBox").SetText("");

            AssertListShows(patients, AllSix);
            Assert.True(Ui.WaitUntil(() => !patients.IsShownByName("Nema rezultata")), "The empty-list message is still shown.");
        }

        [Fact]
        public async Task EmptyingTheBox_ReadsTheDatabaseAgain_SoPatientsAddedElsewhereAppear()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "ana");
            AssertListShows(patients, "Ana Anić");
            await Db.SeedPatient("000099", "Nova", "Osoba");

            patients.Find("SearchTextBox").SetText("");

            AssertListShows(patients, AllSix.Append("Nova Osoba").ToArray());
        }

        [Fact]
        public async Task TypingAndThenEmptyingTheBoxWithoutEverSearching_LeavesTheFullListAsItWas()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            patients.Find("SearchTextBox").SetText("ana");
            patients.Find("SearchTextBox").SetText("");
            Thread.Sleep(1000);

            AssertListShows(patients, AllSix);
        }

        [Fact]
        public async Task AfterEmptyingTheBox_TypingANewTextStillWaitsForSearch_AndSearchWorksAgain()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "ana");
            AssertListShows(patients, "Ana Anić");
            patients.Find("SearchTextBox").SetText("");
            AssertListShows(patients, AllSix);

            patients.Find("SearchTextBox").SetText("zarko");
            Thread.Sleep(1000);
            AssertListShows(patients, AllSix);

            patients.Find("SearchButton").Press();
            AssertListShows(patients, "Žarko Živković");
        }

        [Fact]
        public async Task ShorteningTheTextWithoutEmptyingIt_DoesNotSearch()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "ana");
            AssertListShows(patients, "Ana Anić");

            patients.Find("SearchTextBox").SetText("a");
            Thread.Sleep(1000);

            AssertListShows(patients, "Ana Anić");
        }

        // ------------------------------------------------------------ search by the button

        [Fact]
        public async Task SearchButton_FindsTheMatchingPatient()
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, "ana");

            AssertListShows(patients, "Ana Anić");
        }

        [Theory]
        [InlineData("MARKO", new[] { "Marko Petrović", "Marko Marković" })]
        [InlineData("marko", new[] { "Marko Petrović", "Marko Marković" })]
        [InlineData("MaRkO", new[] { "Marko Petrović", "Marko Marković" })]
        [InlineData("mar", new[] { "Marko Petrović", "Marko Marković" })]
        [InlineData("kovic", new[] { "Marko Marković", "Žarko Živković" })]
        public async Task Search_IgnoresCase_AndFindsPartOfAWord(string text, string[] expected)
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, text);

            AssertListShows(patients, expected);
        }

        [Theory]
        [InlineData("petrovic", "Marko Petrović")]
        [InlineData("cosic", "Đorđe Ćosić")]
        [InlineData("colic", "Šćepan Čolić")]
        [InlineData("scepan", "Šćepan Čolić")]
        [InlineData("zarko", "Žarko Živković")]
        [InlineData("zivkovic", "Žarko Živković")]
        [InlineData("djordje", "Đorđe Ćosić")]
        [InlineData("dj", "Đorđe Ćosić")]
        [InlineData("Đorđe", "Đorđe Ćosić")]
        [InlineData("ĆOSIĆ", "Đorđe Ćosić")]
        public async Task Search_TreatsLettersWithAndWithoutDiacriticsAsTheSame(string text, string expected)
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, text);

            AssertListShows(patients, expected);
        }

        [Theory]
        [InlineData("petrovic marko")]
        [InlineData("marko petrovic")]
        [InlineData("  marko    petrovic  ")]
        [InlineData("PETROVIC   MARKO")]
        public async Task Search_FindsWordsInAnyOrder_IgnoringExtraSpaces(string text)
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, text);

            AssertListShows(patients, "Marko Petrović");
        }

        [Fact]
        public async Task Search_RequiresEveryWordToMatch()
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, "marko ana");

            AssertListShows(patients);
            Assert.True(Ui.WaitUntil(() => patients.IsShownByName("Nema rezultata")));
        }

        [Fact]
        public async Task Search_LooksAtTheNameOnly_NotTheAddressOrPhone()
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, "bulevar");
            AssertListShows(patients);

            SearchWithButton(patients, "064");
            AssertListShows(patients);
        }

        [Fact]
        public async Task NothingFound_ShowsTheMessage_AndAnEmptySearchShowsEveryoneAgain()
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, "zzzz");
            Assert.True(Ui.WaitUntil(() => patients.IsShownByName("Nema rezultata")));
            AssertListShows(patients);

            SearchWithButton(patients, "");
            AssertListShows(patients, AllSix);
            Assert.True(Ui.WaitUntil(() => !patients.IsShownByName("Nema rezultata")));
        }

        [Fact]
        public async Task TheNoResultsMessage_IsNotShownWhileThereAreResults()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            Assert.False(patients.IsShownByName("Nema rezultata"));
        }

        [Fact]
        public async Task SearchingOnlyWhitespace_ShowsEveryone()
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, "     ");

            AssertListShows(patients, AllSix);
        }

        [Theory]
        [InlineData("'; DROP TABLE THE_SetSubj; --")]
        [InlineData("%")]
        [InlineData("_")]
        [InlineData("[a-z]")]
        [InlineData("\\")]
        [InlineData("<b>marko</b>")]
        [InlineData("😀")]
        public async Task SpecialCharactersInTheSearch_NeverBreakAnything(string text)
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, text);

            Assert.True(Ui.WaitUntil(() => patients.IsShownByName("Nema rezultata")));
            Assert.False(App.HasExited);

            // the table is still there
            Assert.Equal(8, await Db.CountSubjects());
        }

        [Fact]
        public async Task AVeryLongSearchText_IsHandled()
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, new string('a', 5000));

            Assert.True(Ui.WaitUntil(() => patients.IsShownByName("Nema rezultata")));
            Assert.False(App.HasExited);
        }

        // ------------------------------------------------------------ freshness

        [Fact]
        public async Task APatientAddedElsewhereAfterStart_IsFoundWhenSearching()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            await Db.SeedPatient("000020", "Novi", "Pacijent");
            SearchWithButton(patients, "novi");

            AssertListShows(patients, "Novi Pacijent");
        }

        [Fact]
        public async Task APatientRemovedElsewhere_DisappearsAtTheNextSearch()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            await Db.Query<int>("DELETE FROM dbo.THE_SetSubj WHERE acSubject = '000002'; SELECT 1");
            SearchWithButton(patients, "");

            AssertListShows(patients, AllSix.Where(n => n != "Ana Anić").ToArray());
        }

        [Fact]
        public async Task ASearchResultStaysTheSearchResult_UntilTheNextSearch()
        {
            await SeedBasics();
            var patients = Start();

            SearchWithButton(patients, "marko");
            AssertListShows(patients, "Marko Petrović", "Marko Marković");
            patients.Find("SearchTextBox").SetText("nesto drugo");
            Thread.Sleep(1000);

            AssertListShows(patients, "Marko Petrović", "Marko Marković");
        }

        // ------------------------------------------------------------ size

        [Fact]
        public async Task ThousandPatients_LoadAndSearchQuickly()
        {
            await SeedBasics();
            await Db.SeedManyPatients(1000, 100);

            var clock = Stopwatch.StartNew();
            var patients = Start();
            var shown = Ui.WaitUntil(() => Rows(patients).Count > 5, TimeSpan.FromSeconds(20));
            var loadSeconds = clock.Elapsed.TotalSeconds;
            Assert.True(shown, "The list did not appear.");
            Assert.True(loadSeconds < 10, $"Loading 1000 patients took {loadSeconds:0.0} s.");

            clock.Restart();
            SearchWithButton(patients, "ime0042 prezime42");
            AssertListShows(patients, "Ime0042 Prezime42");
            var searchSeconds = clock.Elapsed.TotalSeconds;
            // includes the time the test itself needs to read the screen
            Assert.True(searchSeconds < 15, $"A search among 1000 patients took {searchSeconds:0.0} s.");

            clock.Restart();
            SearchWithButton(patients, "zzzz");
            Assert.True(Ui.WaitUntil(() => patients.IsShownByName("Nema rezultata")));
            Assert.True(clock.Elapsed.TotalSeconds < 15, $"A search without results took {clock.Elapsed.TotalSeconds:0.0} s.");
        }

        // ------------------------------------------------------------ buttons

        [Fact]
        public async Task AddPatient_OpensTheEmptyForm()
        {
            await SeedBasics();
            var patients = Start();

            patients.FindByName("Dodaj pacijenta").Press();

            var form = App.WaitForWindow(NewPatientTitle);
            Assert.NotNull(form);
        }

        [Fact]
        public async Task EditButton_OpensTheFormOfThatPatient()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            Rows(patients).Single(r => r.FullName == "Ana Anić").Button("EditPatientButton").Press();

            var form = App.WaitForWindow(EditPatientTitle);
            Assert.Equal("Ana", form.TextOf("FirstNameBox"));
            Assert.Equal("Anić", form.TextOf("LastNameBox"));
        }

        [Fact]
        public async Task ReportsButton_OpensTheReportsOfThatPatient()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            Rows(patients).Single(r => r.FullName == "Ana Anić").Button("OpenReportsButton").Press();

            var reports = App.WaitForWindow(ReportsTitle);
            Assert.True(Ui.WaitUntil(() => reports.IsShownByName("Anić") || reports.IsShownByName("Ana")));
        }

        [Fact]
        public async Task PrintButton_OpensTheDocumentsWindow()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            Rows(patients).First().Button("PrintButton").Press();

            Assert.NotNull(App.WaitForWindow(DocumentsTitle));
        }

        [Fact]
        public async Task DoctorsButton_OpensTheDoctorsWindow()
        {
            await SeedBasics();
            var patients = Start();

            patients.FindByName("Pregled doktora").Press();

            Assert.NotNull(App.WaitForWindow(DoctorsTitle));
        }

        [Fact]
        public async Task AddReportButton_OpensTheReportsWindow_WithTheNewReportFormOnTop()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            Rows(patients).First().Button("AddNewMedicalReportButton").Press();

            Assert.NotNull(App.WaitForWindow(NewReportTitle));
            Assert.True(App.IsWindowOpen(ReportsTitle));
        }

        // ------------------------------------------------------------ Enter

        [Fact]
        [Trait("Needs", "Keyboard")]
        public async Task EnterInTheSearchBox_Searches()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            SearchWithEnter(patients, "ana");

            AssertListShows(patients, "Ana Anić");
        }

        [Fact]
        [Trait("Needs", "Keyboard")]
        public async Task TypingWithTheKeyboard_DoesNotSearch_UntilEnter()
        {
            await SeedBasics();
            var patients = Start();
            AssertListShows(patients, AllSix);

            patients.Find("SearchTextBox").TypeInto("ana");
            Thread.Sleep(1500);
            AssertListShows(patients, AllSix);

            Ui.PressEnter();
            AssertListShows(patients, "Ana Anić");
        }

        [Fact]
        [Trait("Needs", "Keyboard")]
        public async Task EnterInAnEmptySearchBox_ShowsEveryoneAgain()
        {
            await SeedBasics();
            var patients = Start();
            SearchWithButton(patients, "ana");
            AssertListShows(patients, "Ana Anić");

            SearchWithEnter(patients, "");

            AssertListShows(patients, AllSix);
        }
    }
}
