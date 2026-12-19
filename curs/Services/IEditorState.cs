using System.Windows;

namespace curs.Services;

/// <summary>
/// описывает режим работы редактора
/// </summary>
public interface IEditorState
{
    // выбирает элемент для редактирования
    void SelectElement(UIElement element);
}
