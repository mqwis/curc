using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using curs.Data.Models;
using curs.Services;
using curs.Views.Dialogs;

namespace curs;

/// <summary>
/// главное окно редактора визиток
/// </summary>
public partial class MainWindow : Window
{
    private readonly CardEditorFacade editor = new();
    private IEditorCommand? lastCommand;
    private IEditorCommand? redoCommand;
    private UIElement? selectedElement;
    private Point dragOffset;
    private bool updatingProperties;
    private double zoom = 1;
    private IEditorState editorState;

    // открывает главное окно и viewmodel
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
        editorState = new ViewEditorState();
        Loaded += MainWindowLoaded;

        // простое перетаскивание элементов по холсту
        CardCanvas.MouseMove += CardCanvasMouseMove;
        CardCanvas.MouseLeftButtonUp += CardCanvasMouseUp;

        foreach (UIElement element in CardCanvas.Children)
        {
            string name = element is TextBlock text ? text.Text : "Фигура";
            element.PreviewMouseLeftButtonDown += ElementMouseDown;
            AddElementToLayers(element, name);
        }
    }

    // увеличивает масштаб холста
    private void ZoomInClick(object sender, RoutedEventArgs e)
    {
        zoom = Math.Min(zoom + 0.1, 2);
        UpdateZoom();
    }

    // уменьшает масштаб холста
    private void ZoomOutClick(object sender, RoutedEventArgs e)
    {
        zoom = Math.Max(zoom - 0.1, 0.5);
        UpdateZoom();
    }

    // обновляет масштаб холста и подпись
    private void UpdateZoom()
    {
        CardCanvasScale.ScaleX = zoom;
        CardCanvasScale.ScaleY = zoom;
        ZoomTextBlock.Text = ((int)(zoom * 100)).ToString() + "%";
    }

    // показывает или скрывает заголовки
    private void ShowHeadersCheckBoxChanged(object sender, RoutedEventArgs e)
    {
        if (ShowHeadersCheckBox.IsChecked == true)
        {
            HeaderProjectLabel.Visibility = Visibility.Visible;
            EditorTitleLabel.Visibility = Visibility.Visible;
        }
        else
        {
            HeaderProjectLabel.Visibility = Visibility.Collapsed;
            EditorTitleLabel.Visibility = Visibility.Collapsed;
        }
    }

    // сбрасывает название выбранного элемента
    private void ResetElementNameClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            var command = new ResetNameCommand(viewModel);
            command.Execute();
            lastCommand = command;
            redoCommand = null;
        }
    }

    // создает новую пустую визитку
    private void NewCardClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.ProjectName = "Новая визитка";
            viewModel.SelectedElementName = "Имя и фамилия";
            editorState = new ViewEditorState();
        }
    }

    // сохраняет визитку в postgres
    private async void SaveCardClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (DataContext is not MainViewModel viewModel)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(viewModel.ProjectName))
            {
                MessageBox.Show("Введите название визитки.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var card = new BusinessCard
            {
                Name = viewModel.ProjectName,
                WidthMm = 90,
                HeightMm = 50,
                BackgroundColor = "#FFFFFF"
            };

            await editor.SaveAsync(card);
            MessageBox.Show("Визитка сохранена", "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception)
        {
            MessageBox.Show("Не удалось сохранить визитку. Проверьте подключение к PostgreSQL.", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // открывает визитку по номеру
    private async void OpenCardClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var answer = Microsoft.VisualBasic.Interaction.InputBox("Введите номер визитки", "Открыть визитку", "1");

            if (!int.TryParse(answer, out int cardId))
            {
                return;
            }

            var card = await editor.LoadAsync(cardId);

            if (card == null)
            {
                MessageBox.Show("Визитка не найдена", "Открытие", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DataContext is MainViewModel viewModel)
            {
                viewModel.ProjectName = card.Name;
            }

            MessageBox.Show("Визитка загружена", "Открытие", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception)
        {
            MessageBox.Show("Не удалось открыть визитку. Проверьте номер и подключение к PostgreSQL.", "Ошибка открытия", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // экспортирует холст в png
    // печатает холст визитки
    private void PrintCardClick(object sender, RoutedEventArgs e)
    {
        var dialog = new PrintDialog();

        if (dialog.ShowDialog() == true)
        {
            dialog.PrintVisual(CardCanvas, "Визитка");
        }
    }

    // выбирает встроенный шаблон
    private void TemplateClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border template)
        {
            return;
        }

        if (template.Tag is Template savedTemplate)
        {
            try
            {
                ApplyTemplate(savedTemplate);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Не удалось применить шаблон: {exception.Message}",
                    "Ошибка шаблона",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            return;
        }

        if (template.Tag is not string templateName)
        {
            return;
        }

        CardCanvas.Children.Clear();
        LayersListBox.Items.Clear();
        selectedElement = null;

        Brush background = Brushes.White;
        Brush accent = (Brush)new BrushConverter().ConvertFromString("#176B58")!;
        Brush textColor = Brushes.Black;
        double stripeLeft = 0;

        if (templateName == "Контраст")
        {
            background = (Brush)new BrushConverter().ConvertFromString("#263B4A")!;
            accent = Brushes.White;
            textColor = Brushes.White;
            stripeLeft = 26;
        }
        else if (templateName == "Теплый акцент")
        {
            background = (Brush)new BrushConverter().ConvertFromString("#F2EDE3")!;
            accent = (Brush)new BrushConverter().ConvertFromString("#B65D3A")!;
            stripeLeft = 0;
        }
        else if (templateName == "Геометрия")
        {
            background = (Brush)new BrushConverter().ConvertFromString("#F1E7D2")!;
            accent = (Brush)new BrushConverter().ConvertFromString("#D26A45")!;
            stripeLeft = 20;
        }
        else if (templateName == "Светлый акцент")
        {
            background = (Brush)new BrushConverter().ConvertFromString("#E9F0F4")!;
            accent = (Brush)new BrushConverter().ConvertFromString("#29485B")!;
            stripeLeft = 510;
        }

        CardCanvas.Background = background;

        var stripe = new Rectangle
        {
            Width = templateName == "Светлый акцент" ? 30 : 12,
            Height = 300,
            Fill = accent
        };
        Canvas.SetLeft(stripe, stripeLeft);
        Canvas.SetTop(stripe, 0);
        AddTemplateElement(stripe, "Цветовая полоса");

        var name = new TextBlock
        {
            Text = "АННА СУМЦОВА",
            FontSize = 26,
            FontWeight = FontWeights.SemiBold,
            Foreground = textColor
        };
        Canvas.SetLeft(name, templateName == "Светлый акцент" ? 70 : 46);
        Canvas.SetTop(name, 80);
        AddTemplateElement(name, "Имя и фамилия");

        var position = new TextBlock
        {
            Text = "Графический дизайнер",
            FontSize = 15,
            Foreground = accent
        };
        Canvas.SetLeft(position, templateName == "Светлый акцент" ? 70 : 46);
        Canvas.SetTop(position, 125);
        AddTemplateElement(position, "Должность");

        var contacts = new TextBlock
        {
            Text = "+7 900 000-00-00  |  anna@example.ru",
            FontSize = 12,
            Foreground = textColor
        };
        Canvas.SetLeft(contacts, templateName == "Светлый акцент" ? 70 : 46);
        Canvas.SetTop(contacts, 205);
        AddTemplateElement(contacts, "Контакты");

        if (templateName == "Геометрия")
        {
            var shape = new Rectangle
            {
                Width = 50,
                Height = 50,
                Fill = accent
            };
            Canvas.SetLeft(shape, 470);
            Canvas.SetTop(shape, 20);
            AddTemplateElement(shape, "Декоративная фигура");
        }

        LayersListBox.SelectedIndex = 1;
    }

    // добавляет готовый элемент шаблона без изменения свойств
    private void AddTemplateElement(UIElement element, string name)
    {
        CardCanvas.Children.Add(element);
        element.PreviewMouseLeftButtonDown += ElementMouseDown;

        var item = new ListBoxItem
        {
            Content = name,
            Tag = element
        };

        LayersListBox.Items.Add(item);
    }

    // добавляет элемент в список слоёв
    private void AddElementToLayers(UIElement element, string name)
    {
        var item = new ListBoxItem
        {
            Content = name,
            Tag = element
        };

        LayersListBox.Items.Add(item);
    }

    // добавляет текстовый элемент
    private void AddTextClick(object sender, RoutedEventArgs e)
    {
        var text = new TextBlock
        {
            Text = "Новый текст",
            FontSize = 18,
            Foreground = Brushes.Black
        };

        Canvas.SetLeft(text, 50);
        Canvas.SetTop(text, 100);
        AddElement(text, "Текстовый элемент");
    }

    // добавляет прямоугольную фигуру
    private void AddShapeClick(object sender, RoutedEventArgs e)
    {
        var shape = new Rectangle
        {
            Width = 120,
            Height = 60,
            Fill = Brushes.LightBlue,
            Stroke = Brushes.DarkBlue,
            StrokeThickness = 1
        };

        Canvas.SetLeft(shape, 60);
        Canvas.SetTop(shape, 110);
        AddElement(shape, "Фигура");
    }

    // добавляет выбранное изображение
    private void AddImageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Изображения|*.png;*.jpg;*.jpeg"
        };

        if (dialog.ShowDialog() == true)
        {
            if (!System.IO.File.Exists(dialog.FileName))
            {
                MessageBox.Show("Файл изображения не найден.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string extension = System.IO.Path.GetExtension(dialog.FileName).ToLower();
            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg")
            {
                MessageBox.Show("Выберите файл PNG или JPG.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Image image;

            try
            {
                image = new Image
                {
                    Width = 100,
                    Height = 100,
                    Source = new BitmapImage(new Uri(dialog.FileName))
                };
            }
            catch
            {
                MessageBox.Show("Не удалось открыть выбранное изображение.", "Изображение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Canvas.SetLeft(image, 70);
            Canvas.SetTop(image, 100);
            AddElement(image, "Изображение");
        }
    }

    // добавляет элемент и строку списка слоёв
    private void AddElement(UIElement element, string name)
    {
        CardCanvas.Children.Add(element);
        element.PreviewMouseLeftButtonDown += ElementMouseDown;

        var item = new ListBoxItem
        {
            Content = name,
            Tag = element
        };

        LayersListBox.Items.Add(item);
        LayersListBox.SelectedItem = item;
        editorState = new EditEditorState(this);
        editorState.SelectElement(element);
    }

    // выбирает элемент при щелчке на холсте
    private void ElementMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is UIElement element)
        {
            var name = element is TextBlock text ? text.Text : "Элемент";
            editorState = new EditEditorState(this);
            editorState.SelectElement(element);

            Point position = e.GetPosition(CardCanvas);
            dragOffset = new Point(
                position.X - Canvas.GetLeft(element),
                position.Y - Canvas.GetTop(element));

            element.CaptureMouse();
        }
    }

    // перемещает выбранный элемент по холсту
    private void CardCanvasMouseMove(object sender, MouseEventArgs e)
    {
        if (selectedElement == null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        Point position = e.GetPosition(CardCanvas);
        double x = position.X - dragOffset.X;
        double y = position.Y - dragOffset.Y;

        x = Math.Max(0, Math.Min(x, CardCanvas.Width - selectedElement.RenderSize.Width));
        y = Math.Max(0, Math.Min(y, CardCanvas.Height - selectedElement.RenderSize.Height));

        Canvas.SetLeft(selectedElement, x);
        Canvas.SetTop(selectedElement, y);

        ElementXTextBox.Text = x.ToString();
        ElementYTextBox.Text = y.ToString();
    }

    // завершает перетаскивание элемента
    private void CardCanvasMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (selectedElement != null)
        {
            selectedElement.ReleaseMouseCapture();
        }
    }

    // выбирает элемент и заполняет поля свойств
    // выбирает элемент в режиме редактирования
    public void SelectElement(UIElement element, string name)
    {
        selectedElement = element;
        updatingProperties = true;

        if (DataContext is MainViewModel viewModel)
        {
            viewModel.SelectedElementName = name;
        }

        ElementXTextBox.Text = Canvas.GetLeft(element).ToString("0.##");
        ElementYTextBox.Text = Canvas.GetTop(element).ToString("0.##");

        if (element is TextBlock selectedText)
        {
            FontSizeTextBox.Text = selectedText.FontSize.ToString("0.##");
            TextColorTextBox.Text = selectedText.Foreground is SolidColorBrush brush
                ? brush.Color.ToString()
                : "#202923";
            BoldCheckBox.IsChecked = selectedText.FontWeight == FontWeights.Bold;
            ItalicCheckBox.IsChecked = selectedText.FontStyle == FontStyles.Italic;

            FontFamilyComboBox.Text = selectedText.FontFamily.Source;
        }

        if (element is FrameworkElement frameworkElement)
        {
            double width = frameworkElement.Width;
            double height = frameworkElement.Height;

            if (double.IsNaN(width) || double.IsInfinity(width))
            {
                frameworkElement.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                width = frameworkElement.DesiredSize.Width;
            }

            if (double.IsNaN(height) || double.IsInfinity(height))
            {
                frameworkElement.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                height = frameworkElement.DesiredSize.Height;
            }

            ElementWidthTextBox.Text = Math.Max(1, width).ToString("0.##");
            ElementHeightTextBox.Text = Math.Max(1, height).ToString("0.##");
        }

        foreach (ListBoxItem item in LayersListBox.Items)
        {
            item.IsSelected = item.Tag == element;
        }

        updatingProperties = false;
    }

    // выбирает элемент по списку слоёв
    private void LayerSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LayersListBox.SelectedItem is ListBoxItem item && item.Tag is UIElement element)
        {
            SelectElement(element, item.Content?.ToString() ?? "Элемент");
        }
    }

    // меняет шрифт выбранного текста
    private void FontFamilyComboBoxChanged(object sender, SelectionChangedEventArgs e)
    {
        if (selectedElement is TextBlock text &&
            FontFamilyComboBox.SelectedItem is ComboBoxItem item &&
            item.Content is string fontName)
        {
            text.FontFamily = new FontFamily(fontName);
        }
    }

    // меняет размер текста выбранного элемента
    private void FontSizeTextBoxChanged(object sender, TextChangedEventArgs e)
    {
        if (selectedElement is TextBlock text &&
            double.TryParse(FontSizeTextBox.Text, out double size) &&
            size >= 6 && size <= 72)
        {
            text.FontSize = size;
        }
    }

    // меняет цвет текста выбранного элемента
    private void TextColorTextBoxChanged(object sender, TextChangedEventArgs e)
    {
        if (selectedElement is not TextBlock text)
        {
            return;
        }

        try
        {
            var color = (Color)ColorConverter.ConvertFromString(TextColorTextBox.Text);
            text.Foreground = new SolidColorBrush(color);
            TextColorPreview.Background = new SolidColorBrush(color);
        }
        catch
        {
            // неверный цвет пока не применяется
        }
    }

    // меняет полужирное начертание и курсив
    private void TextStyleCheckBoxChanged(object sender, RoutedEventArgs e)
    {
        if (selectedElement is not TextBlock text)
        {
            return;
        }

        text.FontWeight = BoldCheckBox.IsChecked == true ? FontWeights.Bold : FontWeights.Normal;
        text.FontStyle = ItalicCheckBox.IsChecked == true ? FontStyles.Italic : FontStyles.Normal;
    }

    // меняет название, координаты и размер элемента
    private void ElementPropertyChanged(object sender, TextChangedEventArgs e)
    {
        if (updatingProperties || selectedElement == null)
        {
            return;
        }

        if (sender == ElementNameTextBox)
        {
            if (selectedElement is TextBlock text)
            {
                text.Text = ElementNameTextBox.Text;
            }

            if (LayersListBox.SelectedItem is ListBoxItem item)
            {
                item.Content = ElementNameTextBox.Text;
            }
        }

        if (sender == ElementXTextBox && double.TryParse(ElementXTextBox.Text, out double x) && x >= 0)
        {
            Canvas.SetLeft(selectedElement, Math.Min(x, CardCanvas.Width - selectedElement.RenderSize.Width));
        }

        if (sender == ElementYTextBox && double.TryParse(ElementYTextBox.Text, out double y) && y >= 0)
        {
            Canvas.SetTop(selectedElement, Math.Min(y, CardCanvas.Height - selectedElement.RenderSize.Height));
        }

        if (sender == ElementWidthTextBox && double.TryParse(ElementWidthTextBox.Text, out double width) && width > 0)
        {
            if (selectedElement is FrameworkElement element)
            {
                element.Width = Math.Min(width, CardCanvas.Width);
            }
        }

        if (sender == ElementHeightTextBox && double.TryParse(ElementHeightTextBox.Text, out double height) && height > 0)
        {
            if (selectedElement is FrameworkElement element)
            {
                element.Height = Math.Min(height, CardCanvas.Height);
            }
        }
    }

    // возвращает неверные значения к размеру элемента
    private void ElementPropertyLostFocus(object sender, RoutedEventArgs e)
    {
        if (selectedElement == null)
        {
            return;
        }

        if (sender == ElementXTextBox &&
            (!double.TryParse(ElementXTextBox.Text, out double x) || x < 0 || x > CardCanvas.Width - selectedElement.RenderSize.Width))
        {
            ElementXTextBox.Text = Canvas.GetLeft(selectedElement).ToString("0.##");
        }

        if (sender == ElementYTextBox &&
            (!double.TryParse(ElementYTextBox.Text, out double y) || y < 0 || y > CardCanvas.Height - selectedElement.RenderSize.Height))
        {
            ElementYTextBox.Text = Canvas.GetTop(selectedElement).ToString("0.##");
        }

        if (selectedElement is FrameworkElement element && sender == ElementWidthTextBox &&
            (!double.TryParse(ElementWidthTextBox.Text, out double width) || width <= 0 || width > CardCanvas.Width))
        {
            ElementWidthTextBox.Text = element.ActualWidth.ToString("0.##");
        }

        if (selectedElement is FrameworkElement heightElement && sender == ElementHeightTextBox &&
            (!double.TryParse(ElementHeightTextBox.Text, out double height) || height <= 0 || height > CardCanvas.Height))
        {
            ElementHeightTextBox.Text = heightElement.ActualHeight.ToString("0.##");
        }
    }

    // удаляет выбранный элемент
    private void RemoveElementClick(object sender, RoutedEventArgs e)
    {
        if (selectedElement == null)
        {
            return;
        }

        CardCanvas.Children.Remove(selectedElement);

        if (LayersListBox.SelectedItem is ListBoxItem item)
        {
            LayersListBox.Items.Remove(item);
        }

        selectedElement = null;
    }

    // переносит элемент выше
    private void LayerUpClick(object sender, RoutedEventArgs e)
    {
        if (selectedElement == null)
        {
            return;
        }

        int index = CardCanvas.Children.IndexOf(selectedElement);

        if (index >= 0 && index < CardCanvas.Children.Count - 1)
        {
            CardCanvas.Children.RemoveAt(index);
            CardCanvas.Children.Insert(index + 1, selectedElement);
            UpdateLayerOrder();
        }
    }

    // переносит элемент ниже
    private void LayerDownClick(object sender, RoutedEventArgs e)
    {
        if (selectedElement == null)
        {
            return;
        }

        int index = CardCanvas.Children.IndexOf(selectedElement);

        if (index > 0)
        {
            CardCanvas.Children.RemoveAt(index);
            CardCanvas.Children.Insert(index - 1, selectedElement);
            UpdateLayerOrder();
        }
    }

    // обновляет порядок элементов в списке слоёв
    private void UpdateLayerOrder()
    {
        var selectedItem = LayersListBox.SelectedItem;
        LayersListBox.Items.Clear();

        foreach (UIElement element in CardCanvas.Children)
        {
            string name = element is TextBlock text ? text.Text : "Элемент";
            var item = new ListBoxItem
            {
                Content = name,
                Tag = element
            };
            LayersListBox.Items.Add(item);

            if (element == selectedElement)
            {
                LayersListBox.SelectedItem = item;
            }
        }

        if (selectedItem == null && selectedElement != null)
        {
            foreach (ListBoxItem item in LayersListBox.Items)
            {
                if (item.Tag == selectedElement)
                {
                    LayersListBox.SelectedItem = item;
                    break;
                }
            }
        }
    }

    // открывает окно сохранения шаблона
    private void SaveTemplateClick(object sender, RoutedEventArgs e)
    {
        var window = new SaveTemplateWindow
        {
            Owner = this
        };

        if (window.ShowDialog() == true)
        {
            _ = SaveTemplateAsync(window.TemplateName);
        }
    }

    private async void MainWindowLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadSavedTemplatesAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не удалось загрузить сохраненные шаблоны из PostgreSQL: {exception.Message}",
                "Ошибка загрузки",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // сохраняет пользовательский шаблон в базе
    private async Task SaveTemplateAsync(string templateName)
    {
        try
        {
            var template = new Template
            {
                Name = templateName,
                IsBuiltIn = false,
                WidthMm = 90,
                HeightMm = 50,
                BackgroundColor = GetBrushColor(CardCanvas.Background) ?? "#FFFFFF"
            };

            for (int index = 0; index < CardCanvas.Children.Count; index++)
            {
                template.Elements.Add(CreateTemplateElement(CardCanvas.Children[index], index));
            }

            await editor.SaveTemplateAsync(template);

            await LoadSavedTemplatesAsync();
            MessageBox.Show("Шаблон сохранен", "Шаблоны", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не удалось сохранить шаблон: {exception.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private CardElement CreateTemplateElement(UIElement element, int zOrder)
    {
        if (element is not FrameworkElement frameworkElement)
        {
            throw new InvalidOperationException("На холсте обнаружен неподдерживаемый элемент.");
        }

        frameworkElement.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = double.IsNaN(frameworkElement.Width)
            ? frameworkElement.DesiredSize.Width
            : frameworkElement.Width;
        double height = double.IsNaN(frameworkElement.Height)
            ? frameworkElement.DesiredSize.Height
            : frameworkElement.Height;

        string name = LayersListBox.Items
            .OfType<ListBoxItem>()
            .FirstOrDefault(item => item.Tag == element)
            ?.Content?.ToString() ?? "Элемент";

        var savedElement = new CardElement
        {
            ElementType = element switch
            {
                TextBlock => CardElementType.Text,
                Image => CardElementType.Image,
                Rectangle => CardElementType.RectangleShape,
                Ellipse => CardElementType.EllipseShape,
                Polygon => CardElementType.PolygonShape,
                Shape => CardElementType.Shape,
                _ => throw new InvalidOperationException($"Тип элемента «{name}» не поддерживается.")
            },
            Name = name.Length <= 150 ? name : name[..150],
            PositionX = double.IsNaN(Canvas.GetLeft(element)) ? 0 : Canvas.GetLeft(element),
            PositionY = double.IsNaN(Canvas.GetTop(element)) ? 0 : Canvas.GetTop(element),
            Width = Math.Max(1, width),
            Height = Math.Max(1, height),
            Opacity = element.Opacity,
            ZOrder = zOrder
        };

        if (element is TextBlock text)
        {
            savedElement.TextProperties = new TextProperties
            {
                Content = text.Text,
                FontFamily = text.FontFamily.Source,
                FontSize = text.FontSize,
                IsBold = text.FontWeight == FontWeights.Bold || text.FontWeight == FontWeights.SemiBold,
                IsItalic = text.FontStyle == FontStyles.Italic,
                IsUnderline = text.TextDecorations?.Any(
                    decoration => decoration.Location == TextDecorationLocation.Underline) == true,
                Foreground = GetBrushColor(text.Foreground) ?? "#000000",
                TextAlignment = text.TextAlignment.ToString()
            };
        }
        else if (element is Image image)
        {
            if (image.Source is not BitmapImage bitmapImage ||
                bitmapImage.UriSource == null ||
                !bitmapImage.UriSource.IsFile)
            {
                throw new InvalidOperationException("Не удалось определить путь к изображению.");
            }

            savedElement.ImageProperties = new ImageProperties
            {
                ImagePath = bitmapImage.UriSource.LocalPath,
                Stretch = image.Stretch.ToString()
            };
        }
        else if (element is Shape shape)
        {
            savedElement.FillColor = GetBrushColor(shape.Fill);
            savedElement.StrokeColor = GetBrushColor(shape.Stroke);
            savedElement.StrokeThickness = shape.StrokeThickness;
        }

        return savedElement;
    }

    private static string? GetBrushColor(Brush? brush)
    {
        if (brush == null)
        {
            return null;
        }

        if (brush is not SolidColorBrush solidColorBrush)
        {
            throw new InvalidOperationException("Поддерживаются только сплошные цвета.");
        }

        return solidColorBrush.Color.ToString();
    }

    // экспортирует холст в png
    private void ExportCardClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Изображение PNG|*.png",
            FileName = "Визитка.png"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                editor.ExportPng(CardPreview, dialog.FileName);
                MessageBox.Show("Визитка экспортирована", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // повторяет отмененную команду
    private void RedoClick(object sender, RoutedEventArgs e)
    {
        if (redoCommand != null)
        {
            redoCommand.Execute();
            lastCommand = redoCommand;
            redoCommand = null;
        }
    }

    // показывает сведения о курсовом проекте
    private void AboutClick(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Разработка приложения для создания визиток\nВыполнила: Сумцова Е.А.",
            "О программе",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    // загружает шаблон из базы
    private async void LoadTemplateClick(object sender, RoutedEventArgs e)
    {
        try
        {
            int templateCount = await LoadSavedTemplatesAsync();

            if (templateCount == 0)
            {
                MessageBox.Show("Сохраненные шаблоны не найдены.", "Шаблоны", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBox.Show("Сохраненные шаблоны добавлены в панель слева.", "Шаблоны", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception)
        {
            MessageBox.Show("Не удалось загрузить шаблоны. Проверьте подключение к PostgreSQL.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task<int> LoadSavedTemplatesAsync()
    {
        var templates = await editor.GetTemplatesAsync();
        DisplaySavedTemplates(templates);
        return templates.Count;
    }

    private void DisplaySavedTemplates(IReadOnlyCollection<Template> templates)
    {
        SavedTemplatesPanel.Children.Clear();

        foreach (Template template in templates)
        {
            var preview = new Border
            {
                Height = 62,
                Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString(template.BackgroundColor)!),
                BorderBrush = (Brush)new BrushConverter().ConvertFromString("#DDE2DC")!,
                BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = template.Name,
                    Foreground = Brushes.Black,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            };

            var templateCard = new Border
            {
                Tag = template,
                BorderBrush = (Brush)new BrushConverter().ConvertFromString("#DDE2DC")!,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                Child = new StackPanel
                {
                    Children =
                    {
                        preview,
                        new TextBlock
                        {
                            Text = template.Name,
                            Foreground = (Brush)FindResource("InkBrush"),
                            Margin = new Thickness(0, 7, 0, 0),
                            TextTrimming = TextTrimming.CharacterEllipsis
                        }
                    }
                }
            };

            templateCard.MouseLeftButtonDown += TemplateClick;
            SavedTemplatesPanel.Children.Add(templateCard);
        }
    }

    // применяет загруженный шаблон
    private void ApplyTemplate(Template template)
    {
        var savedElements = template.Elements
            .OrderBy(element => element.ZOrder)
            .Select(element => (Element: CreateTemplateVisual(element), element.Name))
            .ToList();

        CardCanvas.Children.Clear();
        LayersListBox.Items.Clear();
        selectedElement = null;
        CardCanvas.Background = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString(template.BackgroundColor)!);

        if (savedElements.Count > 0)
        {
            foreach (var savedElement in savedElements)
            {
                AddTemplateElement(savedElement.Element, savedElement.Name);
            }

            return;
        }

        var title = new TextBlock
        {
            Text = template.Name,
            FontSize = 24,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.Black
        };

        Canvas.SetLeft(title, 46);
        Canvas.SetTop(title, 80);
        AddTemplateElement(title, "Название шаблона");

        var name = new TextBlock
        {
            Text = "АННА СУМЦОВА",
            FontSize = 26,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.Black
        };

        Canvas.SetLeft(name, 46);
        Canvas.SetTop(name, 120);
        AddTemplateElement(name, "Имя и фамилия");
    }

    private static UIElement CreateTemplateVisual(CardElement element)
    {
        FrameworkElement visual = element.ElementType switch
        {
            CardElementType.Text => CreateTextVisual(element),
            CardElementType.Image => CreateImageVisual(element),
            CardElementType.RectangleShape => CreateShapeVisual(element, new Rectangle()),
            CardElementType.EllipseShape => CreateShapeVisual(element, new Ellipse()),
            CardElementType.PolygonShape => CreateShapeVisual(element, new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, 0),
                    new Point(36, 0),
                    new Point(0, 36)
                }
            }),
            CardElementType.Shape => CreateShapeVisual(element, new Rectangle()),
            _ => throw new InvalidOperationException($"Неизвестный тип элемента: {element.ElementType}.")
        };

        visual.Width = element.Width;
        visual.Height = element.Height;
        visual.Opacity = element.Opacity;
        Canvas.SetLeft(visual, element.PositionX);
        Canvas.SetTop(visual, element.PositionY);
        return visual;
    }

    private static TextBlock CreateTextVisual(CardElement element)
    {
        var properties = element.TextProperties
            ?? throw new InvalidOperationException($"Для элемента «{element.Name}» не найдены свойства текста.");

        var text = new TextBlock
        {
            Text = properties.Content,
            FontFamily = new FontFamily(properties.FontFamily),
            FontSize = properties.FontSize,
            FontWeight = properties.IsBold ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = properties.IsItalic ? FontStyles.Italic : FontStyles.Normal,
            Foreground = CreateBrush(properties.Foreground, Brushes.Black),
            TextAlignment = Enum.Parse<System.Windows.TextAlignment>(properties.TextAlignment, true)
        };

        if (properties.IsUnderline)
        {
            text.TextDecorations = TextDecorations.Underline;
        }

        return text;
    }

    private static Image CreateImageVisual(CardElement element)
    {
        var properties = element.ImageProperties
            ?? throw new InvalidOperationException($"Для элемента «{element.Name}» не найдены свойства изображения.");

        if (!System.IO.File.Exists(properties.ImagePath))
        {
            throw new System.IO.FileNotFoundException(
                $"Файл изображения для элемента «{element.Name}» не найден.",
                properties.ImagePath);
        }

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(properties.ImagePath, UriKind.Absolute);
        bitmap.EndInit();

        return new Image
        {
            Source = bitmap,
            Stretch = Enum.Parse<Stretch>(properties.Stretch, true)
        };
    }

    private static Shape CreateShapeVisual(CardElement element, Shape shape)
    {
        shape.Fill = CreateBrush(element.FillColor, Brushes.Transparent);
        shape.Stroke = CreateBrush(element.StrokeColor, Brushes.Transparent);
        shape.StrokeThickness = element.StrokeThickness;
        return shape;
    }

    private static Brush CreateBrush(string? color, Brush fallback)
    {
        return string.IsNullOrWhiteSpace(color)
            ? fallback
            : (Brush)new BrushConverter().ConvertFromString(color)!;
    }

    // отменяет последнюю команду
    private void UndoClick(object sender, RoutedEventArgs e)
    {
        if (lastCommand != null)
        {
            lastCommand.Undo();
            redoCommand = lastCommand;
            lastCommand = null;
        }
    }
}