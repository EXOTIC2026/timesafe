namespace TimeSafe.Core;

public enum BackupResult { Reussie, Echec, DejaEnCours, MoteurIntrouvable, Refusee }

public sealed record BackupRecord(DateTime StartedAtLocal, BackupResult Result, int? EngineExitCode, string Message);

public sealed record ExternalDrive(string RootPath, string Label, long FreeBytes, long TotalBytes);

public sealed class AppConfig
{
    public string? TargetRoot { get; set; }
    public string? TargetLabel { get; set; }
    public bool MonthlyEnabled { get; set; }
    public int DayOfMonth { get; set; } = 1;
    public int HourOfDay { get; set; } = 12;
    /// <summary>Vrai seulement si l'utilisateur confirme avoir testé une restauration réelle.</summary>
    public bool RestoreEverTested { get; set; }
}
