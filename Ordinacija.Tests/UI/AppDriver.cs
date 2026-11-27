using System.Diagnostics;
using System.IO;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using Ordinacija.Tests.Repositories;
using Application = FlaUI.Core.Application;

namespace Ordinacija.Tests.UI
{
    /// <summary>
    /// Starts the real application for a UI test and gives helpers to find windows and controls.
    ///
    /// The application is started from a COPY of its build folder, with its own appsettings.Local.json that points
    /// at the throwaway test database. That way the test application can never reach the developer's real database,
    /// whatever appsettings.Local.json the developer has next to the project.
    /// </summary>
    public sealed class AppDriver : IDisposable
    {
        private static readonly TimeSpan Wait = TimeSpan.FromSeconds(15);

        // The program is copied once per test run and every test starts it from that copy (copying it for each
        // test would take more time than the test itself). The copy is removed when the test run ends.
        private static readonly object CopyLock = new();
        private static string? _sharedCopy;
        private static string? _sharedConnection;

        private readonly string _folder;
        public Application App { get; }
        public UIA3Automation Automation { get; } = new();
        public ConditionFactory Cf => Automation.ConditionFactory;

        private AppDriver(string folder, Application app)
        {
            _folder = folder;
            App = app;
        }

        public static AppDriver Start(
            TestDatabase database, bool skipLogin = true, string? connectionString = null, string? workingDirectory = null)
        {
            var folder = SharedCopy(connectionString ?? database.ConnectionString);

            var info = new ProcessStartInfo(Path.Combine(folder, "Ordinacija.exe"))
            {
                WorkingDirectory = workingDirectory ?? folder,
                UseShellExecute = false
            };
            if (skipLogin)
                info.Environment["ORDINACIJA_UITEST_SKIP_LOGIN"] = "1";

            var app = Application.Launch(info);
            return new AppDriver(folder, app);
        }

        /// <summary>The main window of the patient list (or of the login screen when login is not skipped).</summary>
        public Window MainWindow() => App.GetMainWindow(Automation, Wait)
            ?? throw new InvalidOperationException("The application did not show a window.");

        /// <summary>
        /// All windows of the program, including the dialogs and message boxes: those belong to the window that
        /// opened them and are listed under it, not on the desktop.
        /// </summary>
        public IEnumerable<Window> Windows()
        {
            var result = new List<Window>();
            foreach (var top in App.GetAllTopLevelWindows(Automation))
                Collect(top, result);
            return result;
        }

        private static void Collect(Window window, List<Window> result)
        {
            result.Add(window);
            foreach (var child in window.FindAllChildren(window.ConditionFactory.ByControlType(ControlType.Window)))
                Collect(child.AsWindow(), result);
        }

        /// <summary>Waits for a window whose title contains the text.</summary>
        public Window WaitForWindow(string titleContains) =>
            Retry.WhileNull(
                () => Windows().FirstOrDefault(w => (w.Title ?? "").Contains(titleContains, StringComparison.OrdinalIgnoreCase)),
                Wait, TimeSpan.FromMilliseconds(100)).Result
            ?? throw new InvalidOperationException($"No window with '{titleContains}' in its title appeared. Open: " +
                string.Join(", ", Windows().Select(w => $"'{w.Title}'")));

        public bool IsWindowOpen(string titleContains) =>
            Windows().Any(w => (w.Title ?? "").Contains(titleContains, StringComparison.OrdinalIgnoreCase));

        /// <summary>True when no window with that title is left (after a short wait for it to close).</summary>
        public bool WaitUntilClosed(string titleContains) =>
            Retry.WhileTrue(() => IsWindowOpen(titleContains), Wait, TimeSpan.FromMilliseconds(100)).Success;

        public bool HasExited => App.HasExited;

        public void Dispose()
        {
            try { if (!App.HasExited) App.Kill(); } catch { /* already gone */ }
            try { Automation.Dispose(); } catch { }
            // the shared copy stays for the next test
        }

        private static string SharedCopy(string connectionString)
        {
            lock (CopyLock)
            {
                // A test that needs another database gets its own configuration file, so the copy is rebuilt
                // whenever the connection string differs from the one the copy was made for.
                if (_sharedCopy != null && _sharedConnection == connectionString && Directory.Exists(_sharedCopy))
                    return _sharedCopy;

                if (_sharedCopy == null)
                {
                    _sharedCopy = Path.Combine(Path.GetTempPath(), "OrdinacijaUiTests", Guid.NewGuid().ToString("N"));
                    CopyFolder(FindAppBuildFolder(), _sharedCopy);
                    AppDomain.CurrentDomain.ProcessExit += (_, _) =>
                    {
                        try { Directory.Delete(_sharedCopy, true); } catch { }
                    };
                }

                // The copy gets the test database, and only that.
                var settings = Path.Combine(_sharedCopy, "appsettings.Local.json");
                File.Delete(settings);
                File.WriteAllText(
                    settings,
                    "{ \"ConnectionStrings\": { \"PantheonDB\": \"" + connectionString.Replace("\\", "\\\\") + "\" } }");
                _sharedConnection = connectionString;
                return _sharedCopy;
            }
        }

        private static string FindAppBuildFolder()
        {
            // .../Ordinacija.Tests/bin/<Configuration>/net8.0-windows/
            var testOutput = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
            var configuration = testOutput.Parent!.Name;

            var root = testOutput;
            while (root != null && !File.Exists(Path.Combine(root.FullName, "Ordinacija.sln")))
                root = root.Parent;
            if (root == null)
                throw new InvalidOperationException("Ordinacija.sln was not found above " + AppContext.BaseDirectory);

            var folder = Path.Combine(root.FullName, "Ordinacija", "bin", configuration, "net8.0-windows");
            if (!File.Exists(Path.Combine(folder, "Ordinacija.exe")))
                throw new InvalidOperationException("Build the Ordinacija project first: " + folder + " has no Ordinacija.exe");
            return folder;
        }

        private static void CopyFolder(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var file in Directory.GetFiles(from))
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            foreach (var directory in Directory.GetDirectories(from))
                CopyFolder(directory, Path.Combine(to, Path.GetFileName(directory)));
        }
    }
}
