using FlaUI.Core.AutomationElements;
using Ordinacija.Tests.Repositories;

namespace Ordinacija.Tests.UI
{
    /// <summary>
    /// The login window. The test database (LocalDB) does not accept SQL logins, so every login here is refused,
    /// which is exactly what these tests need: they check the keyboard behavior and what happens after a refusal.
    /// </summary>
    public class LoginTests : UiTestBase
    {
        public LoginTests(TestDatabase db) : base(db) { }

        private Window StartAtLogin()
        {
            App = AppDriver.Start(Db, skipLogin: false);
            var window = App.MainWindow();
            window.SetForeground();
            return window;
        }

        [Fact]
        public void TheKeyboardFocusIsOnTheUsernameBox_Immediately()
        {
            var login = StartAtLogin();

            Assert.True(Ui.WaitUntil(() => App.Automation.FocusedElement()?.Properties.AutomationId.ValueOrDefault == "txtUsername"),
                "The username box does not have the keyboard focus when the window opens.");
        }

        [Fact]
        public void TheLoginWindowIsShown_NotThePatientList()
        {
            var login = StartAtLogin();

            Assert.True(login.IsShown("txtUsername"));
            Assert.True(login.IsShown("txtPassword"));
            Assert.True(login.IsShown("btnLogin"));
            Assert.False(App.IsWindowOpen(PatientsTitle));
        }

        [Fact]
        public void EnterInThePasswordBox_SubmitsTheLogin()
        {
            var login = StartAtLogin();
            login.Find("txtUsername").TypeInto("nekoJe");
            login.Find("txtPassword").TypeInto("pogresnaLozinka");

            Ui.PressEnter();

            var message = App.WaitForMessageBox("Neuspešna prijava");
            Assert.Contains("Pogrešno korisničko ime ili lozinka", message.Text);
        }

        [Fact]
        public void EnterInTheUsernameBox_SubmitsTheLogin()
        {
            var login = StartAtLogin();
            login.Find("txtUsername").TypeInto("nekoJe");

            Ui.PressEnter();

            Assert.NotNull(App.WaitForMessageBox("Neuspešna prijava"));
        }

        [Fact]
        public void ThePrijavaButton_SubmitsTheLogin()
        {
            var login = StartAtLogin();
            login.Find("txtUsername").TypeInto("nekoJe");
            login.Find("txtPassword").TypeInto("lozinka");

            login.Press("btnLogin");

            Assert.NotNull(App.WaitForMessageBox("Neuspešna prijava"));
        }

        [Fact]
        public void AfterARefusedLogin_TheWindowStaysOpen_TheNameIsKept_AndTheButtonWorksAgain()
        {
            var login = StartAtLogin();
            login.Find("txtUsername").TypeInto("nekoJe");
            login.Find("txtPassword").TypeInto("lozinka");
            Ui.PressEnter();
            App.WaitForMessageBox("Neuspešna prijava").ClickOk();

            Assert.True(App.IsWindowOpen("LoginView"));
            Assert.False(App.IsWindowOpen(PatientsTitle));
            Assert.Equal("nekoJe", login.TextOf("txtUsername"));
            Assert.True(Ui.WaitUntil(() => login.Find("btnLogin").IsEnabled));

            // and it can be tried again
            Ui.PressEnter();
            Assert.NotNull(App.WaitForMessageBox("Neuspešna prijava"));
        }

        [Fact]
        public void EmptyUsernameAndPassword_AreRefused_WithoutAFailure()
        {
            var login = StartAtLogin();

            login.Press("btnLogin");

            var message = App.WaitForMessageBox("Neuspešna prijava");
            message.ClickOk();
            Assert.False(App.HasExited);
        }

        [Fact]
        public void ASpaceAroundTheUsername_DoesNotCauseAFailure()
        {
            var login = StartAtLogin();
            login.Find("txtUsername").TypeInto("   nekoJe   ");
            Ui.PressEnter();

            Assert.NotNull(App.WaitForMessageBox("Neuspešna prijava"));
            Assert.False(App.HasExited);
        }

        [Fact]
        public void AVeryLongUsernameAndPassword_AreRefused_WithoutAFailure()
        {
            var login = StartAtLogin();
            login.Find("txtUsername").Paste(new string('u', 3000));
            login.Find("txtPassword").TypeInto(new string('p', 200));
            login.Press("btnLogin");

            // either a refusal or a plain database message, never a crash of the program
            Assert.True(Ui.WaitUntil(() => App.IsWindowOpen("Neuspešna prijava") || App.IsWindowOpen("baz") ||
                                           App.IsWindowOpen("Neočekivana")));
            Assert.False(App.HasExited);
        }

        [Theory]
        [InlineData("abc;def")]
        [InlineData("abc'def")]
        [InlineData("abc\"def")]
        [InlineData("a=b")]
        [InlineData("x;Server=elsewhere")]
        [InlineData("  ")]
        public void APasswordWithSpecialCharacters_IsAnOrdinaryWrongPassword_NotAnError(string password)
        {
            var login = StartAtLogin();
            login.Find("txtUsername").TypeInto("nekoJe");
            login.Find("txtPassword").TypeInto(password);
            Ui.PressEnter();

            var message = App.WaitForMessageBox("Neuspešna prijava");
            Assert.Contains("Pogrešno korisničko ime ili lozinka", message.Text);
        }

        [Fact]
        public void AnEmptyUsername_IsRefused_ItDoesNotFallBackToTheWindowsAccount()
        {
            var login = StartAtLogin();
            login.Find("txtPassword").TypeInto("bilosta");

            login.Press("btnLogin");

            App.WaitForMessageBox("Neuspešna prijava");
            Assert.False(App.IsWindowOpen(PatientsTitle));
        }
    }
}
