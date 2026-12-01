namespace ChudoObuvApp.Services
{
    public enum DialogMessageKind
    {
        Information,
        Warning,
        Error,
        Confirmation
    }

    public interface IDialogService
    {
        void ShowInfo(string title, string message, string? details = null);

        void ShowWarning(string title, string message, string? details = null);

        void ShowError(string title, string message, string? details = null);

        bool ShowConfirmation(string title, string message, string? details = null);
    }
}
