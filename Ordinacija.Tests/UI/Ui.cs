using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;

namespace Ordinacija.Tests.UI
{
    /// <summary>Small helpers on top of FlaUI, so the tests read like what a person does on screen.</summary>
    public static class Ui
    {
        public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(100);

        // ---------- finding ----------

        public static AutomationElement? TryFind(this AutomationElement root, string automationId) =>
            root.FindFirstDescendant(root.ConditionFactory.ByAutomationId(automationId));

        /// <summary>Waits for a control with this AutomationId (x:Name) to exist.</summary>
        public static AutomationElement Find(this AutomationElement root, string automationId) =>
            Retry.WhileNull(() => root.TryFind(automationId), Timeout, Poll).Result
            ?? throw new InvalidOperationException($"Control '{automationId}' was not found.");

        public static AutomationElement? TryFindByName(this AutomationElement root, string name) =>
            root.FindFirstDescendant(root.ConditionFactory.ByName(name));

        public static AutomationElement FindByName(this AutomationElement root, string name) =>
            Retry.WhileNull(() => root.TryFindByName(name), Timeout, Poll).Result
            ?? throw new InvalidOperationException($"Control with the text '{name}' was not found.");

        public static bool Exists(this AutomationElement root, string automationId) => root.TryFind(automationId) != null;

        public static bool ExistsByName(this AutomationElement root, string name) => root.TryFindByName(name) != null;

        /// <summary>True when the control exists, is on screen and is not collapsed.</summary>
        public static bool IsShown(this AutomationElement root, string automationId)
        {
            var element = root.TryFind(automationId);
            return element != null && !element.Properties.IsOffscreen.ValueOrDefault;
        }

        public static bool IsShownByName(this AutomationElement root, string name)
        {
            var element = root.TryFindByName(name);
            return element != null && !element.Properties.IsOffscreen.ValueOrDefault;
        }

        // ---------- acting ----------

        /// <summary>
        /// Presses a button the way a click does: the focus moves to the button first (so a box that was being typed
        /// in is committed), then the button is invoked.
        /// </summary>
        public static void Press(this AutomationElement button)
        {
            try { button.Focus(); } catch { /* a control that cannot take focus is still pressed */ }
            button.AsButton().Invoke();
        }

        public static void Press(this AutomationElement root, string automationId) => root.Find(automationId).Press();

        /// <summary>The text of an edit box, a text block or any control that has a text value.</summary>
        public static string TextOf(this AutomationElement element)
        {
            if (element.Patterns.Value.IsSupported)
                return element.Patterns.Value.Pattern.Value.ValueOrDefault ?? string.Empty;
            return element.Name ?? string.Empty;
        }

        public static string TextOf(this AutomationElement root, string automationId) => root.Find(automationId).TextOf();

        /// <summary>
        /// Sets the text of a box directly (no keyboard needed). For boxes whose value reaches the program at once
        /// (the search box); other boxes are only handed over to the program when they lose focus, use
        /// <see cref="Paste(AutomationElement, string)"/> for those.
        /// </summary>
        public static void SetText(this AutomationElement box, string text) =>
            box.Patterns.Value.Pattern.SetValue(text);

        public static void SetText(this AutomationElement root, string automationId, string text) =>
            root.Find(automationId).SetText(text);

        /// <summary>Types the text the way a person does: click into the box, select what is there, type.</summary>
        public static void TypeInto(this AutomationElement box, string text)
        {
            box.Focus();
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
            if (text.Length == 0)
                Keyboard.Type(VirtualKeyShort.DELETE);
            else
                Keyboard.Type(text);
        }

        public static void TypeInto(this AutomationElement root, string automationId, string text) =>
            root.Find(automationId).TypeInto(text);

        /// <summary>
        /// Puts a whole text into a box in one step (like pasting it): the box gets the focus, the value is set.
        /// The program takes the value over when the focus moves on to the next box or button, as it does for a person.
        /// </summary>
        public static void Paste(this AutomationElement box, string text)
        {
            box.Focus();
            box.Patterns.Value.Pattern.SetValue(text);
        }

        public static void Paste(this AutomationElement root, string automationId, string text) =>
            root.Find(automationId).Paste(text);

        public static void PressEnter() => Keyboard.Type(VirtualKeyShort.ENTER);

        /// <summary>Waits until the condition holds. Returns whether it did.</summary>
        public static bool WaitUntil(Func<bool> condition, TimeSpan? timeout = null) =>
            Retry.WhileFalse(condition, timeout ?? Timeout, Poll).Success;

        // ---------- combo boxes ----------

        public static IReadOnlyList<string> ItemTexts(this ComboBox combo)
        {
            combo.Expand();
            try
            {
                return combo.Items.Select(i => i.Text).ToList();
            }
            finally
            {
                combo.Collapse();
            }
        }
    }

    /// <summary>A Windows message box (OK / Yes-No) shown by the application.</summary>
    public sealed class MessageBoxWindow
    {
        private readonly Window _window;

        public MessageBoxWindow(Window window) => _window = window;

        public string Title => _window.Title ?? string.Empty;

        /// <summary>All the text shown in the box.</summary>
        public string Text => string.Join("\n", _window
            .FindAllDescendants(_window.ConditionFactory.ByControlType(ControlType.Text))
            .Select(t => t.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n)));

        // The buttons of a Windows message box have the ids of the standard buttons.
        // A box with only an OK button gives that button the id of "Cancel" (2), so that Esc closes it.
        public void ClickOk() => (_window.TryFind("1") ?? _window.Find("2")).Press();
        public void ClickCancel() => _window.Find("2").Press();
        public void ClickYes() => _window.Find("6").Press();
        public void ClickNo() => _window.Find("7").Press();
    }

    public static class AppDriverMessageBoxes
    {
        /// <summary>Waits for a message box whose title contains the text.</summary>
        public static MessageBoxWindow WaitForMessageBox(this AppDriver app, string titleContains) =>
            new(app.WaitForWindow(titleContains));

        public static bool IsMessageBoxOpen(this AppDriver app, string titleContains) =>
            app.IsWindowOpen(titleContains);
    }
}
