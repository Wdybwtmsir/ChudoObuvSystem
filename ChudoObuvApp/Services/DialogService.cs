using System.Windows;
using ChudoObuvApp.Views;

namespace ChudoObuvApp.Services
{
    public class DialogService : IDialogService
    {
        public void ShowInfo(string title, string message, string? details = null)
        {
            ShowDialogInternal(DialogMessageKind.Information, title, message, details);
        }

        public void ShowWarning(string title, string message, string? details = null)
        {
            ShowDialogInternal(DialogMessageKind.Warning, title, message, details);
        }

        public void ShowError(string title, string message, string? details = null)
        {
            ShowDialogInternal(DialogMessageKind.Error, title, message, details);
        }

        public bool ShowConfirmation(string title, string message, string? details = null)
        {
            return ShowDialogInternal(DialogMessageKind.Confirmation, title, message, details);
        }

        private static bool ShowDialogInternal(
            DialogMessageKind kind,
            string title,
            string message,
            string? details)
        {
            MessageDialogWindow dialog = new MessageDialogWindow(kind, title, message, details);
            Window? activeWindow = Application.Current?.Windows
                .OfType<Window>()
                .FirstOrDefault(window => window.IsActive)
                ?? Application.Current?.MainWindow;

            if (activeWindow != null && activeWindow != dialog && activeWindow.IsLoaded)
            {
                dialog.Owner = activeWindow;
            }

            bool? result = dialog.ShowDialog();
            return result == true;
        }
    }
}
