namespace TimeSafe.Core;

public interface IProcessRunner
{
    /// <summary>Lance un programme et attend sa fin. Retourne le code de sortie.</summary>
    int Run(string exePath, string arguments);
}

public sealed record EngineOutcome(BackupResult Result, int? ExitCode, string Message);

public interface IBackupEngine
{
    bool IsInstalled { get; }
    EngineOutcome StartBackup();
}

/// <summary>
/// Pilote Veeam Agent for Microsoft Windows via Veeam.EndPoint.Manager.exe /backup.
/// Codes de sortie (doc Veeam archivée v2.2) : 0 = créée, -1 = échec, 5 = déjà en cours.
/// Aucun formatage, aucune suppression : seule commande utilisée = /backup.
/// </summary>
public sealed class VeeamEngine : IBackupEngine
{
    private readonly string _programFiles;
    private readonly Func<string, bool> _fileExists;
    private readonly IProcessRunner _runner;

    public VeeamEngine(string programFilesDir, Func<string, bool> fileExists, IProcessRunner runner)
    { _programFiles = programFilesDir; _fileExists = fileExists; _runner = runner; }

    public string ManagerPath => Path.Combine(_programFiles, "Veeam", "Endpoint Backup", "Veeam.EndPoint.Manager.exe");
    public bool IsInstalled => _fileExists(ManagerPath);

    public EngineOutcome StartBackup()
    {
        if (!IsInstalled)
            return new(BackupResult.MoteurIntrouvable, null, "Le programme de sauvegarde (Veeam) n'est pas installé.");
        int code;
        try { code = _runner.Run(ManagerPath, "/backup"); }
        catch (Exception ex) { return new(BackupResult.Echec, null, "Impossible de lancer la sauvegarde : " + ex.Message); }
        return code switch
        {
            0 => new(BackupResult.Reussie, 0, "Le programme de sauvegarde a terminé sans erreur."),
            5 => new(BackupResult.DejaEnCours, 5, "Une sauvegarde est déjà en cours."),
            _ => new(BackupResult.Echec, code, $"La sauvegarde a échoué (code {code}).")
        };
    }
}
