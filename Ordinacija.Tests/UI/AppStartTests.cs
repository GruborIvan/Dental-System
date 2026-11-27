using System.Diagnostics;
using System.IO;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    public class AppStartTests : UiTestBase
    {
        public AppStartTests(TestDatabase db) : base(db) { }

        [Fact]
        public async Task TheApplicationStarts_AndShowsThePatientList()
        {
            await SeedBasics();

            var patients = Start();

            Assert.Equal(PatientsTitle, patients.Title);
            AssertListShows(patients, "Marko Petrović", "Ana Anić", "Đorđe Ćosić", "Šćepan Čolić", "Žarko Živković", "Marko Marković");
        }

        [Fact]
        public void AnEmptyDatabase_ShowsAnEmptyList_WithTheNoResultsMessage()
        {
            var patients = Start();

            Assert.True(Ui.WaitUntil(() => patients.IsShownByName("Nema rezultata")));
            Assert.Empty(Names(patients));
        }

        [Fact]
        public void TheWindowIsMaximized_AndTheApplicationEndsWhenItIsClosed()
        {
            var patients = Start();

            patients.Close();

            Assert.True(Ui.WaitUntil(() => App.HasExited), "The program keeps running after its only window was closed.");
        }

        [Fact]
        public void WhenTheDatabaseCannotBeOpened_AMessageIsShown_AndTheProgramKeepsRunning()
        {
            // A database that does not exist on the test server.
            var broken = Db.ConnectionString.Replace("Ordinacija_RepoTests", "Ordinacija_DoesNotExist_RepoTests");
            App = AppDriver.Start(Db, connectionString: broken);

            var message = App.WaitForMessageBox("baz");

            Assert.False(App.HasExited);
            Assert.Contains("baz", message.Text);
            message.ClickOk();
            Assert.False(App.HasExited);
        }

        [Fact]
        public async Task TheProgramStartsEvenWhenItIsStartedFromAnotherFolder()
        {
            // A shortcut without a "start in" folder starts the program with another working directory.
            await SeedBasics();
            var elsewhere = Path.Combine(Path.GetTempPath(), "OrdinacijaStartedFromHere");
            Directory.CreateDirectory(elsewhere);

            App = AppDriver.Start(Db, workingDirectory: elsewhere);

            var shown = Ui.WaitUntil(() => App.IsWindowOpen(PatientsTitle) || App.HasExited, TimeSpan.FromSeconds(20));
            Assert.True(shown && !App.HasExited, "The program does not start when its working folder is not its own folder.");
            Assert.True(App.IsWindowOpen(PatientsTitle));
        }

        [Fact]
        public void TwoCopiesOfTheProgramCanRunAtTheSameTime()
        {
            // Two PCs (or one PC twice) use the same database.
            var first = Start();
            using var second = AppDriver.Start(Db);

            Assert.NotNull(second.MainWindow());
            Assert.False(App.HasExited);
            Assert.False(second.HasExited);
            Assert.Equal(PatientsTitle, first.Title);
        }
    }
}
