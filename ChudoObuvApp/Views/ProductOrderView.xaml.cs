using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChudoObuvApp.Views
{
    public partial class ProductOrderView : UserControl
    {
        public ProductOrderView()
        {
            InitializeComponent();
        }

        private void QuantityTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !AreAllDigits(e.Text);
        }

        private void QuantityTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)))
            {
                e.CancelCommand();
                return;
            }

            string? pastedText = e.DataObject.GetData(typeof(string)) as string;
            if (string.IsNullOrEmpty(pastedText) || !AreAllDigits(pastedText))
            {
                e.CancelCommand();
            }
        }

        private static bool AreAllDigits(string text)
        {
            foreach (char symbol in text)
            {
                if (!char.IsDigit(symbol))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
