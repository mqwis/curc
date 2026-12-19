using curs;
using curs.Data.Models;
using curs.Services;

namespace curs.Tests;

public class ResetNameCommandTest
{
    // проверяет сброс и отмену названия элемента
    [Fact]
    public void ExecuteAndUndoChangeElementName()
    {
        var viewModel = new MainViewModel
        {
            SelectedElementName = "Должность"
        };

        var command = new ResetNameCommand(viewModel);

        command.Execute();
        Assert.Equal("Имя и фамилия", viewModel.SelectedElementName);

        command.Undo();
        Assert.Equal("Должность", viewModel.SelectedElementName);
    }
}

public class MainViewModelTest
{
    // проверяет изменение данных модели
    [Fact]
    public void ViewModelStoresEditorValues()
    {
        var viewModel = new MainViewModel
        {
            ProjectName = "Карточка",
            ElementWidth = "100",
            ElementHeight = "50",
            ElementX = "10",
            ElementY = "20"
        };

        Assert.Equal("Карточка", viewModel.ProjectName);
        Assert.Equal("100", viewModel.ElementWidth);
        Assert.Equal("50", viewModel.ElementHeight);
        Assert.Equal("10", viewModel.ElementX);
        Assert.Equal("20", viewModel.ElementY);
    }
}

public class BusinessCardModelTest
{
    // проверяет значения визитки по умолчанию
    [Fact]
    public void NewCardUsesDefaultValues()
    {
        var card = new BusinessCard();

        Assert.Equal(string.Empty, card.Name);
        Assert.Equal("#FFFFFF", card.BackgroundColor);
        Assert.Empty(card.Elements);
    }
}

public class CardElementModelTest
{
    // проверяет значения элемента по умолчанию
    [Fact]
    public void NewElementUsesDefaultOpacity()
    {
        var element = new CardElement();

        Assert.Equal(1, element.Opacity);
        Assert.False(element.IsLocked);
    }
}

public class RelayCommandTest
{
    // проверяет выполнение команды
    [Fact]
    public void ExecuteRunsAction()
    {
        bool executed = false;
        var command = new RelayCommand(() => executed = true);

        Assert.True(command.CanExecute(null));
        command.Execute(null);

        Assert.True(executed);
    }
}