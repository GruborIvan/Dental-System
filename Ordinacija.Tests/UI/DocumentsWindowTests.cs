using FlaUI.Core.AutomationElements;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    /// <summary>
    /// The window for printing certificates. The "Štampanje" button is not pressed here: it opens the
    /// finished PDF in the PC's PDF program, which a test must not do.
    /// </summary>
    public class DocumentsWindowTests : UiTestBase
    {
        private const string Exemption = "Lekarska potvrda";
        private const string PreSchool = "Potvrda za predskolsku ustanovu";
        private const string Allergy = "Preporuke za ishranu - Alergije";
        private const string Jelena = "Jelena Doktorić";
        private const string Petar = "Petar Lekarić";

        public DocumentsWindowTests(TestDatabase db) : base(db) { }

        private async Task<Window> OpenDocuments(string patient = "Marko Petrović")
        {
            await SeedBasics();
            var patients = Start();
            Assert.True(Ui.WaitUntil(() => Rows(patients).Any(r => r.FullName == patient)));
            Rows(patients).Single(r => r.FullName == patient).Button("PrintButton").Press();
            var window = App.WaitForWindow(DocumentsTitle);
            window.SetForeground();
            Assert.True(Ui.WaitUntil(() => window.Find("DoctorComboBox").AsComboBox().Items.Length == 2), "The doctors did not load.");
            return window;
        }

        private static void ChooseType(Window w, string type) => w.Find("DocumentTypesComboBox").AsComboBox().Select(type);

        private static void ChooseDoctor(Window w, string doctor) => w.Find("DoctorComboBox").AsComboBox().Select(doctor);

        private static string Text(Window w) => w.TextOf("SchemaTextBox");

        // ------------------------------------------------------------ the choices

        [Fact]
        public async Task TheDocumentTypes_AreTheThreeCertificates()
        {
            var w = await OpenDocuments();

            var types = w.Find("DocumentTypesComboBox").AsComboBox().Items.Select(i => i.Text).ToList();

            Assert.Equal(new[] { Exemption, PreSchool, Allergy }, types);
        }

        [Fact]
        public async Task TheDoctorList_HasTheDoctorsOnly()
        {
            var w = await OpenDocuments();

            var doctors = w.Find("DoctorComboBox").AsComboBox().Items.Select(i => i.Text).OrderBy(x => x).ToList();

            Assert.Equal(new[] { Jelena, Petar }.OrderBy(x => x), doctors);
        }

        [Fact]
        public async Task AtFirst_NothingIsChosen_AndTheTextIsEmpty()
        {
            var w = await OpenDocuments();

            Assert.Equal("", Text(w));
        }

        [Fact]
        public async Task TheBackButton_ClosesTheWindow()
        {
            var w = await OpenDocuments();

            w.Press("CancelButton");

            Assert.True(App.WaitUntilClosed(DocumentsTitle));
            Assert.True(App.IsWindowOpen(PatientsTitle));
        }

        // ------------------------------------------------------------ the text of each document

        [Theory]
        [InlineData(Exemption)]
        [InlineData(PreSchool)]
        [InlineData(Allergy)]
        public async Task EveryDocument_NamesThePatient(string type)
        {
            var w = await OpenDocuments();

            ChooseType(w, type);

            Assert.Contains("Marko Petrović", Text(w));
        }

        [Fact]
        public async Task ThePreSchoolCertificate_ShowsTheBirthDate()
        {
            var w = await OpenDocuments();

            ChooseType(w, PreSchool);

            Assert.Contains("12.03.2015.", Text(w));
        }

        [Fact]
        public async Task EachDocument_HasItsOwnTemplate()
        {
            var w = await OpenDocuments();

            ChooseType(w, Exemption);
            Assert.Contains("pravdanja izostanka iz škole", Text(w));

            ChooseType(w, PreSchool);
            Assert.Contains("sposoban/a za boravak u kolektivu", Text(w));

            ChooseType(w, Allergy);
            Assert.Contains("Alergija na namirnice", Text(w));
        }

        [Fact]
        public async Task ChangingTheDocumentType_ReplacesTheText()
        {
            var w = await OpenDocuments();
            ChooseType(w, Exemption);

            ChooseType(w, Allergy);

            Assert.DoesNotContain("pravdanja izostanka", Text(w));
            Assert.Contains("Alergija na namirnice", Text(w));
        }

        [Fact]
        public async Task ADifferentPatient_GetsTheirOwnName()
        {
            var w = await OpenDocuments("Đorđe Ćosić");

            ChooseType(w, PreSchool);

            Assert.Contains("Đorđe Ćosić", Text(w));
            Assert.Contains("31.12.1985.", Text(w));
            Assert.DoesNotContain("Marko", Text(w));
        }

        // ------------------------------------------------------------ the doctor as the signature

        [Theory]
        [InlineData(Exemption)]
        [InlineData(PreSchool)]
        [InlineData(Allergy)]
        public async Task DoctorChosenAfterTheType_EndsTheDocument(string type)
        {
            var w = await OpenDocuments();
            ChooseType(w, type);

            ChooseDoctor(w, Jelena);

            Assert.True(Ui.WaitUntil(() => Text(w).TrimEnd().EndsWith(Jelena)), "Text: " + Text(w));
        }

        [Theory]
        [InlineData(Exemption)]
        [InlineData(PreSchool)]
        [InlineData(Allergy)]
        public async Task DoctorChosenBeforeTheType_EndsTheDocument(string type)
        {
            var w = await OpenDocuments();
            ChooseDoctor(w, Jelena);

            ChooseType(w, type);

            Assert.True(Text(w).TrimEnd().EndsWith(Jelena), "Text: " + Text(w));
        }

        [Theory]
        [InlineData(Exemption)]
        [InlineData(PreSchool)]
        [InlineData(Allergy)]
        public async Task WithoutADoctor_TheDocumentEndsWithABlankLine_AndNothingFails(string type)
        {
            var w = await OpenDocuments();

            ChooseType(w, type);

            Assert.True(Text(w).TrimEnd().EndsWith("________________"));
            Assert.False(App.IsWindowOpen("greška"));
            Assert.True(w.Find("SaveButton").IsEnabled);
        }

        [Fact]
        public async Task ChoosingAnotherDoctor_ReplacesTheName()
        {
            var w = await OpenDocuments();
            ChooseType(w, Exemption);
            ChooseDoctor(w, Jelena);
            Assert.True(Ui.WaitUntil(() => Text(w).Contains(Jelena)));

            ChooseDoctor(w, Petar);

            Assert.True(Ui.WaitUntil(() => Text(w).TrimEnd().EndsWith(Petar)));
            Assert.DoesNotContain(Jelena, Text(w));
        }

        [Fact]
        public async Task WhatTheUserTyped_IsNotOverwrittenWhenTheDoctorIsChosen()
        {
            var w = await OpenDocuments();
            ChooseType(w, Exemption);
            var typed = Text(w) + "\nMoja dopuna";
            w.Find("SchemaTextBox").Paste(typed);

            ChooseDoctor(w, Jelena);
            Thread.Sleep(800);

            Assert.Equal(typed, Text(w));
        }

        [Fact]
        public async Task ChoosingATypeAgain_StartsTheTextOver_EvenAfterTyping()
        {
            var w = await OpenDocuments();
            ChooseType(w, Exemption);
            w.Find("SchemaTextBox").Paste("Potpuno moj tekst");

            ChooseType(w, Allergy);

            Assert.DoesNotContain("Potpuno moj tekst", Text(w));
            Assert.Contains("Alergija na namirnice", Text(w));
        }

        // ------------------------------------------------------------ pressing "Štampanje" with nothing chosen

        [Fact]
        public async Task PressingPrintWithoutAType_DoesNothing_AndTheButtonStaysUsable()
        {
            var w = await OpenDocuments();

            w.Press("SaveButton");
            Thread.Sleep(1000);

            Assert.False(App.HasExited);
            Assert.True(w.Find("SaveButton").IsEnabled);
            Assert.False(App.Windows().Any(x => (x.Title ?? "").Contains("greška", StringComparison.OrdinalIgnoreCase)));
        }
    }
}
