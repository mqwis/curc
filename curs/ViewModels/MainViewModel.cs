using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace curs;

/// <summary>
/// хранит данные главного окна
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private string projectName = "Новый проект";
    private string selectedElementName = "Имя и фамилия";
    private string elementWidth = "45";
    private string elementHeight = "8";
    private string elementX = "8";
    private string elementY = "12";

    public string ProjectName
    {
        get => projectName;
        set => SetProperty(ref projectName, value);
    }

    public string SelectedElementName
    {
        get => selectedElementName;
        set => SetProperty(ref selectedElementName, value);
    }

    public string ElementWidth
    {
        get => elementWidth;
        set => SetProperty(ref elementWidth, value);
    }

    public string ElementHeight
    {
        get => elementHeight;
        set => SetProperty(ref elementHeight, value);
    }

    public string ElementX
    {
        get => elementX;
        set => SetProperty(ref elementX, value);
    }

    public string ElementY
    {
        get => elementY;
        set => SetProperty(ref elementY, value);
    }

    public string CardSize => "Визитка 90 × 50 мм";
}
