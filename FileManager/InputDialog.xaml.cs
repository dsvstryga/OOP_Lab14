using System.Windows;
using System.Windows.Input;

namespace FileManager
{
    public partial class InputDialog : Window
    {
        public string? Result { get; private set; }

        public InputDialog(string title, string label, string defaultValue = "")
        {
            InitializeComponent();
            Title = title;
            TxtLabel.Text = label;
            TxtInput.Text = defaultValue;
            TxtInput.SelectAll();
            Loaded += (_, _) => TxtInput.Focus();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            Result = TxtInput.Text;
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void TxtInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) BtnOk_Click(sender, e);
            if (e.Key == Key.Escape) BtnCancel_Click(sender, e);
        }
    }
}
