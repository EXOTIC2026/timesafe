using System.Windows;

namespace TimeSafe.App;

public partial class TextWindow : Window
{
    public TextWindow(string title, string intro, IEnumerable<string> lines)
    {
        InitializeComponent();
        Title = title;
        Intro.Text = intro;
        Lines.ItemsSource = lines.ToList();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
