using FlaUI.Core.AutomationElements;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    /// <summary>
    /// Base of all UI tests. Every test gets an empty database and its own freshly started application, so a test
    /// can never be affected by another one. The tests take over the keyboard and the mouse while they run:
    /// do not use the computer meanwhile.
    /// </summary>
    [Collection(DatabaseCollection.Name)]
    public abstract class UiTestBase : IAsyncLifetime
    {
        protected const string PatientsTitle = "Pregled pacijenata";
        protected const string NewPatientTitle = "Unos novog pacijenta";
        protected const string EditPatientTitle = "Izmena podataka o pacijentu";
        protected const string DoctorsTitle = "DoctorsView";
        protected const string NewDoctorTitle = "Dodavanje novog doktora";
        protected const string EditDoctorTitle = "Izmena podataka o doktoru";
        protected const string ReportsTitle = "Prikaz nalaza po pacijentu";
        protected const string NewReportTitle = "Unos novog nalaza";
        protected const string EditReportTitle = "Izmena podataka o nalazu";
        protected const string DocumentsTitle = "Štampanje potvrda";

        protected readonly TestDatabase Db;
        protected AppDriver App { get; set; } = null!;

        protected UiTestBase(TestDatabase db) => Db = db;

        public virtual Task InitializeAsync() => Db.ResetAsync();

        public Task DisposeAsync()
        {
            App?.Dispose();
            return Task.CompletedTask;
        }

        /// <summary>Starts the application (login skipped) and returns the patient list window.</summary>
        protected Window Start()
        {
            App = AppDriver.Start(Db);
            var window = App.MainWindow();
            window.SetForeground();
            return window;
        }

        /// <summary>The usual small data set, so tests do not each repeat it.</summary>
        protected async Task SeedBasics()
        {
            await Db.SeedPatient("000001", "Marko", "Petrović", "2015-03-12", "Knez Mihailova 5", "064 111 222");
            await Db.SeedPatient("000002", "Ana", "Anić", "1990-01-05", "Bulevar Oslobođenja 1");
            await Db.SeedPatient("000003", "Đorđe", "Ćosić", "1985-12-31");
            await Db.SeedPatient("000004", "Šćepan", "Čolić", "2001-07-07");
            await Db.SeedPatient("000005", "Žarko", "Živković", "1975-06-30");
            await Db.SeedPatient("000006", "Marko", "Marković", "2010-10-10");
            await Db.SeedSubject("000007", "Jelena Doktorić", "T", "1978-11-02");
            await Db.SeedSubject("000008", "Petar Lekarić", "T", "1970-02-02");
        }

        // ---------- patient list helpers ----------

        protected static IReadOnlyList<PatientRow> Rows(Window patients)
        {
            var list = patients.Find("PatientsListView");
            return list
                .FindAllChildren(list.ConditionFactory.ByControlType(FlaUI.Core.Definitions.ControlType.DataItem))
                .Select(item =>
                {
                    var texts = item
                        .FindAllDescendants(item.ConditionFactory.ByControlType(FlaUI.Core.Definitions.ControlType.Text))
                        .Select(t => t.Name)
                        .Where(n => !string.IsNullOrEmpty(n))
                        .ToList();
                    return new PatientRow(
                        texts.ElementAtOrDefault(0) ?? "", texts.ElementAtOrDefault(1) ?? "", texts.ElementAtOrDefault(2) ?? "", item);
                })
                .ToList();
        }

        protected static List<string> Names(Window patients) =>
            Rows(patients).Select(r => r.FullName).ToList();

        /// <summary>Waits until the list shows exactly these patients (in any order).</summary>
        protected static void AssertListShows(Window patients, params string[] expected)
        {
            var ok = Ui.WaitUntil(() => Names(patients).OrderBy(n => n).SequenceEqual(expected.OrderBy(n => n)));
            Assert.True(ok, "The list shows: [" + string.Join(", ", Names(patients)) + "] but should show: [" +
                            string.Join(", ", expected) + "]");
        }

        /// <summary>Types into the search box and presses Enter, like a person.</summary>
        protected static void SearchWithEnter(Window patients, string text)
        {
            patients.Find("SearchTextBox").TypeInto(text);
            Ui.PressEnter();
        }

        protected static void SearchWithButton(Window patients, string text)
        {
            patients.Find("SearchTextBox").SetText(text);
            patients.Find("SearchButton").Press();
        }
    }

    public sealed record PatientRow(string First, string Last, string BirthDate, AutomationElement Element)
    {
        public string FullName => $"{First} {Last}";

        public AutomationElement Button(string automationId) => Element.Find(automationId);
    }
}
