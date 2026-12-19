using System.Windows;

namespace curs.Views.Dialogs;

/// <summary>
/// открывает окно сохранения шаблона
/// </summary>
public partial class SaveTemplateWindow : Window
{
    // открывает окно шаблона
    public SaveTemplateWindow()
    {
        InitializeComponent();
    }

    // закрывает окно шаблона
    private void CloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    // возвращает название шаблона
    public string TemplateName => TemplateNameTextBox.Text;

    // подтверждает сохранение шаблона
    private void SaveTemplateClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TemplateNameTextBox.Text))
        {
            MessageBox.Show("Введите название шаблона", "Шаблон", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }
}