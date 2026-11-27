using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    /// <summary>Shared helpers of the tests that work with reports (nalazi).</summary>
    public abstract class ReportTestBase : UiTestBase
    {
        protected const string Patient = "000001";
        protected const string OtherPatient = "000002";
        protected const string DoctorJelena = "000007";
        protected const string DoctorPetar = "000008";
        protected const string JelenaName = "Jelena Doktorić";
        protected const string PetarName = "Petar Lekarić";

        protected class StoredReport
        {
            public string acNalaz { get; set; } = "";
            public string acSubject { get; set; } = "";
            public DateTime adDate { get; set; }
            public string? acDescription { get; set; }
            public string? acDG { get; set; }
            public string? acTH { get; set; }
            public string? acKontrola { get; set; }
            public string acLekar { get; set; } = "";
            public string? Anamneza { get; set; }
        }

        protected ReportTestBase(TestDatabase db) : base(db) { }

        protected Task<List<StoredReport>> StoredReports() =>
            Db.Query<StoredReport>("SELECT acNalaz, acSubject, adDate, CAST(acDescription AS varchar(max)) AS acDescription, acDG, acTH, acKontrola, acLekar, Anamneza FROM dbo._css_Nalaz ORDER BY acNalaz");

        /// <summary>Marko Petrović with two reports (newest: "jedan" 10.11.2026., older: "dva" 1.10.2026.).</summary>
        protected async Task SeedTwoReports()
        {
            await SeedBasics();
            await Db.SeedReport("000001", Patient, DoctorJelena, new DateTime(2026, 11, 10), "Anamneza jedan", "DG jedan", "TH jedan", "Kontrola jedan", "Opis jedan");
            await Db.SeedReport("000002", Patient, DoctorPetar, new DateTime(2026, 10, 1), "Anamneza dva", "DG dva", "TH dva", "Kontrola dva", "Opis dva");
        }

        // ---------- opening windows

        protected Window OpenReports(string patientName = "Marko Petrović")
        {
            var patients = Start();
            Assert.True(Ui.WaitUntil(() => Rows(patients).Any(r => r.FullName == patientName)), patientName + " is not listed.");
            Rows(patients).Single(r => r.FullName == patientName).Button("OpenReportsButton").Press();
            var reports = App.WaitForWindow(ReportsTitle);
            reports.SetForeground();
            return reports;
        }

        protected Window OpenNewReportForm(Window reports)
        {
            reports.Find("AddNewMedicalReportButton").Press();
            var form = App.WaitForWindow(NewReportTitle);
            form.SetForeground();
            return form;
        }

        protected Window OpenNewUltrasoundForm(Window reports)
        {
            reports.Find("AddNewUZButton").Press();
            var form = App.WaitForWindow(NewReportTitle);
            form.SetForeground();
            return form;
        }

        protected Window OpenEditReportForm(Window reports)
        {
            reports.Find("EditMedicalReportButton").Press();
            var form = App.WaitForWindow(EditReportTitle);
            form.SetForeground();
            return form;
        }

        // ---------- the reports window

        /// <summary>True when the reports window currently shows this text (report fields are shown as plain text).</summary>
        protected static bool Shows(Window reports, string text) => reports.IsShownByName(text);

        protected static bool ShowsReport(Window reports, string anamneza, string dg, string th, string control, string doctor) =>
            Shows(reports, anamneza) && Shows(reports, dg) && Shows(reports, th) && Shows(reports, control) && Shows(reports, doctor);

        protected static void WaitForReport(Window reports, string anamneza) =>
            Assert.True(Ui.WaitUntil(() => Shows(reports, anamneza)),
                $"The reports window does not show '{anamneza}'.");

        // ---------- the form

        protected static void SelectDoctor(Window form, string doctorName)
        {
            var combo = form.Find("DoctorComboBox").AsComboBox();
            combo.Select(doctorName);
        }

        protected static string SelectedDoctor(Window form) =>
            form.Find("DoctorComboBox").AsComboBox().Items.FirstOrDefault(i => i.IsSelected)?.Text ?? "";

        protected static void SetDate(Window form, DateTime date)
        {
            var picker = form.Find("DatumNalazaDatePicker");
            var box = InnerDateBox(picker);
            box.Focus();
            // typed the way the PC writes a short date (the box reads dates with the PC's regional settings)
            box.Patterns.Value.Pattern.SetValue(date.ToString("d", System.Globalization.CultureInfo.CurrentCulture));
        }

        // The date picker holds a box inside a box; the inner one is the one the user types into.
        private static AutomationElement InnerDateBox(AutomationElement picker) =>
            picker.FindAllDescendants(picker.ConditionFactory.ByAutomationId("PART_TextBox")).LastOrDefault()
            ?? throw new InvalidOperationException("The date box was not found.");

        protected static string DateBoxText(Window form)
        {
            var picker = form.Find("DatumNalazaDatePicker");
            return InnerDateBox(picker).TextOf();
        }

        protected static void FillReport(Window form, string anamneza = "", string dg = "", string th = "",
            string control = "", string description = "")
        {
            void Put(string id, string value)
            {
                if (value.Length > 0) form.Find(id).Paste(value);
            }
            Put("Anamneza", anamneza);
            Put("DijagnozaBox", dg);
            Put("TerapijaBox", th);
            Put("KontrolaBox", control);
            Put("OpisBox", description);
        }

        /// <summary>The usual complete valid report.</summary>
        protected static void FillValidReport(Window form, string doctor = JelenaName)
        {
            SelectDoctor(form, doctor);
            FillReport(form, "Bol u grlu", "Angina", "Antibiotik", "Za sedam dana", "Bez komplikacija");
        }

        protected static void Save(Window form) => form.Press("ConfirmCreateMedicalReportButton");

        /// <summary>After a successful save the program asks whether to print; the tests answer "no".</summary>
        protected void AnswerNoToPrint() => App.WaitForMessageBox("Kreiran novi nalaz").ClickNo();

        protected static ComboBox DoctorCombo(Window form) => form.Find("DoctorComboBox").AsComboBox();
    }
}
