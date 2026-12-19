using System.Windows;

namespace curs.Services;

/// <summary>
/// режим редактирования элемента
/// </summary>
public sealed class EditEditorState : IEditorState
{
    private readonly MainWindow window;

    public EditEditorState(MainWindow window)
    {
        this.window = window;
    }

    // переводит окно в режим редактирования элемента
    public void SelectElement(UIElement element)
    {
        var name = element is System.Windows.Controls.TextBlock text
            ? text.Text
            : "Элемент";

        window.SelectElement(element, name);
    }
}
