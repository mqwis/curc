using System.Windows;

namespace curs.Services;

/// <summary>
/// режим просмотра холста
/// </summary>
public sealed class ViewEditorState : IEditorState
{
    // в режиме просмотра элемент не редактируется
    public void SelectElement(UIElement element)
    {
        // элемент остается выбранным только в режиме редактирования
    }
}
