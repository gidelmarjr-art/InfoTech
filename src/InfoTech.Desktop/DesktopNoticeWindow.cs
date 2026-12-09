using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace InfoTech;

/// <summary>Mensagem temporária para ações de plataforma ainda indisponíveis.</summary>
internal sealed class DesktopNoticeWindow : Window
{
    public DesktopNoticeWindow(string title, string message)
    {
        Title = title + " — InfoTech";
        Width = 500;
        Height = 240;
        MinWidth = 390;
        MinHeight = 190;
        Background = new SolidColorBrush(Color.Parse("#202020"));
        var panel = new StackPanel { Spacing = 16, Margin = new Thickness(26) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 24, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(new TextBlock { Text = message, Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap });
        var close = new Button { Content = "Fechar", Padding = new Thickness(16, 8), HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, _) => Close();
        panel.Children.Add(close);
        Content = panel;
    }
}
