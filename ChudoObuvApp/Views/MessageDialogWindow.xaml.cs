using System.Windows;
using System.Windows.Media;
using ChudoObuvApp.Services;

namespace ChudoObuvApp.Views
{
    public partial class MessageDialogWindow : Window
    {
        public MessageDialogWindow(
            DialogMessageKind kind,
            string title,
            string message,
            string? details)
        {
            InitializeComponent();
            ConfigureAppearance(kind, title, message, details);
        }

        private void ConfigureAppearance(
            DialogMessageKind kind,
            string title,
            string message,
            string? details)
        {
            HeaderTitleText.Text = title;
            MessageBodyText.Text = message;

            if (!string.IsNullOrWhiteSpace(details))
            {
                DetailsBodyText.Text = details;
                DetailsPanel.Visibility = Visibility.Visible;
            }

            switch (kind)
            {
                case DialogMessageKind.Error:
                    Title = $"Чудо Обувь – Ошибка: {title}";
                    IconSymbolText.Text = "!";
                    IconBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D9534F"));
                    ConfirmButton.Content = "Понятно";
                    break;

                case DialogMessageKind.Warning:
                    Title = $"Чудо Обувь – Предупреждение: {title}";
                    IconSymbolText.Text = "!";
                    IconBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E09F3E"));
                    ConfirmButton.Content = "Понятно";
                    break;

                case DialogMessageKind.Confirmation:
                    Title = $"Чудо Обувь – Подтверждение: {title}";
                    IconSymbolText.Text = "?";
                    IconBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#70B2AF"));
                    ConfirmButton.Content = "Да";
                    CancelButton.Content = "Нет";
                    CancelButton.Visibility = Visibility.Visible;
                    break;

                default:
                    Title = $"Чудо Обувь – Информация: {title}";
                    IconSymbolText.Text = "i";
                    IconBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#70B2AF"));
                    ConfirmButton.Content = "ОК";
                    break;
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
