namespace TimeSafe.Core;

public enum ProtectionLevel { Protege, ARenouveler, PasProtege, EnCours }

public sealed record ProtectionState(ProtectionLevel Level, string Titre, string Detail);

public static class ProtectionEvaluator
{
    public const int JoursProtege = 35;
    public const int JoursARenouveler = 60;

    public static ProtectionState Evaluate(
        DateTime nowLocal, IReadOnlyList<BackupRecord> history,
        bool engineInstalled, bool targetConfigured, bool targetConnected,
        bool backupRunning, bool restoreEverTested)
    {
        if (backupRunning)
            return new(ProtectionLevel.EnCours, "Sauvegarde en cours", "N'éteignez pas l'ordinateur et ne débranchez pas le disque.");
        if (!engineInstalled)
            return new(ProtectionLevel.PasProtege, "Vous n'êtes pas protégé", "Le programme de sauvegarde n'est pas encore installé sur cet ordinateur.");
        if (!targetConfigured)
            return new(ProtectionLevel.PasProtege, "Vous n'êtes pas protégé", "Aucun disque de sauvegarde n'a été choisi.");

        var successes = history.Where(r => r.Result == BackupResult.Reussie).ToList();
        if (successes.Count == 0)
            return new(ProtectionLevel.PasProtege, "Vous n'êtes pas protégé", "Aucune sauvegarde n'a encore réussi.");

        var last = successes.Max(r => r.StartedAtLocal);
        var days = (nowLocal - last).TotalDays;
        var latest = history.OrderBy(r => r.StartedAtLocal).Last();
        var latestFailed = latest.StartedAtLocal > last && latest.Result != BackupResult.Reussie;

        var notes = new List<string>();
        if (!targetConnected) notes.Add("Votre disque de sauvegarde n'est pas branché.");
        if (!restoreEverTested) notes.Add("La restauration n'a pas encore été essayée sur cet ordinateur.");
        string suffix = notes.Count == 0 ? "" : " " + string.Join(" ", notes);

        if (days > JoursARenouveler)
            return new(ProtectionLevel.PasProtege, "Vous n'êtes plus bien protégé", "Votre dernière sauvegarde est trop ancienne." + suffix);
        if (days > JoursProtege || latestFailed)
        {
            var why = latestFailed ? "La dernière tentative de sauvegarde a échoué." : "Il est temps de refaire une sauvegarde.";
            return new(ProtectionLevel.ARenouveler, "Sauvegarde à renouveler", why + suffix);
        }
        return new(ProtectionLevel.Protege, "Vous êtes protégé", "Une sauvegarde récente existe." + suffix);
    }
}
