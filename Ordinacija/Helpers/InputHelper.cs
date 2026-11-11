using System.Windows.Controls;
using System.Windows.Input;

namespace Ordinacija.Helpers
{
    public static class InputHelper
    {
        /// <summary>
        /// A text box writes its text into the bound model only when it loses focus. Call this before
        /// comparing a form with its snapshot so text typed in the focused box is not missed.
        /// </summary>
        public static void CommitFocusedInput()
        {
            if (Keyboard.FocusedElement is TextBox textBox)
            {
                textBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            }
        }
    }
}
