using System.Windows;
using TimeSafe.Core;

namespace TimeSafe.App;

public sealed record DiskItem(ExternalDrive Drive)
{
    public string Display => $"{Drive.RootPath.TrimEnd('\\')}  {Drive.Label}  —  {Drive.FreeBytes / 1_000_000_000} Go libres sur {Drive.TotalBytes / 1_000_000_000} Go";
}

public partial class DiskPickerWindow : Window
{
    public ExternalDrive? Selected { get; private set; }

    public DiskPickerWindow(IReadOnlyList<ExternalDrive> drives)
    {
        InitializeComponent();
        Info.Text = drives.Count == 0
            ? "Aucun disque externe n'est détecté. Branchez votre disque de sauvegarde, attendez quelques secondes, puis réessayez."
            : "Choisissez le disque sur lequel TimeSafe doit ranger vos sauvegardes. Aucun fichier de ce disque ne sera supprimé ni formaté par TimeSafe.";
        List.ItemsSource = drives.Select(d => new DiskItem(d)).ToList();
        Ok.IsEnabled = drives.Count > 0;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItem is DiskItem it) { Selected = it.Drive; DialogResult = true; }
        else MessageBox.Show("Cliquez d'abord sur un disque dans la liste.", "TimeSafe");
    }
}
