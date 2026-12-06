using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using TimeSafe.Core;

namespace TimeSafe.App;

public partial class MainWindow : Window
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(10) };
    private bool _running;

    public MainWindow()
    {
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 20);
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();
        Loaded += async (_, _) => await RefreshAsync();
    }

    private static string Fmt(DateTime d) => d.ToString("dddd d MMMM yyyy 'à' HH:mm", Fr);

    private async Task RefreshAsync()
    {
        try
        {
            var cfg = Services.Config.Load();
            var hist = Services.History.All();
            var drives = await Task.Run(Services.DetectDrives);
            bool configured = !string.IsNullOrEmpty(cfg.TargetRoot);
            var target = configured
                ? drives.FirstOrDefault(d => string.Equals(d.RootPath.TrimEnd('\\'), cfg.TargetRoot!.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                : null;
            var st = ProtectionEvaluator.Evaluate(DateTime.Now, hist, Services.Engine.IsInstalled,
                configured, target is not null, _running, cfg.RestoreEverTested);

            StatusTitle.Text = st.Titre;
            StatusDetail.Text = st.Detail;
            (StatusDot.Background, StatusIcon.Text) = st.Level switch
            {
                ProtectionLevel.Protege => (Brush("#1E9E5A"), "✓"),
                ProtectionLevel.ARenouveler => (Brush("#E8A317"), "!"),
                ProtectionLevel.EnCours => (Brush("#1F6FEB"), "…"),
                _ => (Brush("#D64545"), "✕"),
            };

            var last = hist.Where(r => r.Result == BackupResult.Reussie).OrderBy(r => r.StartedAtLocal).LastOrDefault();
            LastBackupText.Text = last is null ? "Aucune" : Fmt(last.StartedAtLocal);
            NextBackupText.Text = cfg.MonthlyEnabled ? Fmt(Schedule.NextMonthly(DateTime.Now, cfg.DayOfMonth, cfg.HourOfDay)) : "Non programmée";
            FreeSpaceText.Text = target is null ? "Disque non branché" : $"{target.FreeBytes / 1_000_000_000} Go libres sur {target.TotalBytes / 1_000_000_000} Go";
            AutoText.Text = cfg.MonthlyEnabled ? "Sauvegarde automatique activée : le 1er de chaque mois à midi." : "Sauvegarde automatique désactivée.";
            BtnAuto.Content = cfg.MonthlyEnabled ? "Arrêter la sauvegarde automatique" : "Activer la sauvegarde automatique chaque mois";
            BtnBackup.IsEnabled = !_running;
        }
        catch (Exception ex) { StatusDetail.Text = "Erreur d'affichage : " + ex.Message; }
    }

    private static SolidColorBrush Brush(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

    private async void BtnBackup_Click(object sender, RoutedEventArgs e)
    {
        var cfg = Services.Config.Load();
        if (string.IsNullOrEmpty(cfg.TargetRoot)) { await ChooseDiskAsync(); cfg = Services.Config.Load(); if (string.IsNullOrEmpty(cfg.TargetRoot)) return; }
        if (!Services.Engine.IsInstalled)
        {
            MessageBox.Show("Le programme de sauvegarde (Veeam Agent, gratuit) n'est pas encore installé. Consultez le guide d'installation fourni avec TimeSafe.", "TimeSafe");
            return;
        }
        var ok = MessageBox.Show(
            "Lancer une sauvegarde complète maintenant ?\n\nCela peut durer longtemps. N'éteignez pas l'ordinateur et ne débranchez pas le disque.\nAucun fichier de votre ordinateur ne sera supprimé ni modifié.",
            "TimeSafe", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (ok != MessageBoxResult.Yes) return;

        _running = true; await RefreshAsync();
        BackupRecord rec;
        try { rec = await Task.Run(() => Services.CreateCoordinator().RunNow(cfg)); }
        finally { _running = false; }
        await RefreshAsync();
        MessageBox.Show(rec.Message, "TimeSafe", MessageBoxButton.OK,
            rec.Result == BackupResult.Reussie ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void BtnHistory_Click(object sender, RoutedEventArgs e)
    {
        var hist = Services.History.All().OrderByDescending(r => r.StartedAtLocal).ToList();
        var lines = hist.Count == 0
            ? new List<string> { "Aucune sauvegarde pour l'instant." }
            : hist.Select(r => $"{Fmt(r.StartedAtLocal)} — {(r.Result == BackupResult.Reussie ? "Réussie" : "Non réussie")} — {r.Message}").ToList();
        new TextWindow("Remonter dans le temps",
            "Voici la liste des sauvegardes tentées par TimeSafe. Pour retrouver un ancien fichier, ouvrez le programme Veeam Agent (menu Démarrer) et choisissez « Restaurer des fichiers ». TimeSafe ne modifie jamais vos fichiers.",
            lines) { Owner = this }.ShowDialog();
    }

    private void BtnRestore_Click(object sender, RoutedEventArgs e)
    {
        new TextWindow("Restaurer mon ordinateur",
            "Pour votre sécurité, la restauration complète ne se fait jamais depuis Windows : elle remplace tout le contenu du disque. Elle se fait depuis la clé USB de secours.",
            new[]
            {
                "1. Branchez la clé USB de secours et le disque de sauvegarde.",
                "2. Redémarrez l'ordinateur en choisissant de démarrer sur la clé USB.",
                "3. Suivez les instructions à l'écran du programme de secours.",
                "TimeSafe ne lance aucune restauration et n'efface rien tout seul.",
                "À noter : la création de la clé de secours et la restauration n'ont pas encore été vérifiées dans cette version.",
            }) { Owner = this }.ShowDialog();
    }

    private async void BtnDisk_Click(object sender, RoutedEventArgs e) => await ChooseDiskAsync();

    private async Task ChooseDiskAsync()
    {
        var drives = await Task.Run(Services.DetectDrives);
        var dlg = new DiskPickerWindow(drives) { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Selected is { } d)
        {
            var (ok, reason) = SafetyGuard.ValidateTarget(d.RootPath, Services.SystemDriveRoot, drives);
            if (!ok) { MessageBox.Show(reason, "TimeSafe"); return; }
            var cfg = Services.Config.Load();
            cfg.TargetRoot = d.RootPath; cfg.TargetLabel = d.Label;
            Services.Config.Save(cfg);
            await RefreshAsync();
        }
    }

    private async void BtnAuto_Click(object sender, RoutedEventArgs e)
    {
        var cfg = Services.Config.Load();
        if (cfg.MonthlyEnabled)
        {
            if (Services.DisableMonthly()) { cfg.MonthlyEnabled = false; Services.Config.Save(cfg); }
            else MessageBox.Show("Impossible d'arrêter la sauvegarde automatique.", "TimeSafe");
        }
        else
        {
            var ok = MessageBox.Show("Activer une sauvegarde automatique le 1er de chaque mois à midi ?\n(Si l'ordinateur est éteint, elle aura lieu au prochain démarrage.)", "TimeSafe", MessageBoxButton.YesNo);
            if (ok != MessageBoxResult.Yes) return;
            var exe = Environment.ProcessPath ?? "";
            if (Services.EnableMonthly(exe, cfg.DayOfMonth, cfg.HourOfDay)) { cfg.MonthlyEnabled = true; Services.Config.Save(cfg); }
            else MessageBox.Show("Impossible d'activer la sauvegarde automatique.", "TimeSafe");
        }
        await RefreshAsync();
    }
}
