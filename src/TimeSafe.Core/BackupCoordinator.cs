namespace TimeSafe.Core;

public sealed class BackupCoordinator
{
    private readonly IBackupEngine _engine;
    private readonly HistoryStore _history;
    private readonly Func<DateTime> _clock;
    private readonly Func<IReadOnlyList<ExternalDrive>> _detect;
    private readonly string _systemDriveRoot;

    public BackupCoordinator(IBackupEngine engine, HistoryStore history, Func<DateTime> clock,
        Func<IReadOnlyList<ExternalDrive>> detect, string systemDriveRoot)
    { _engine = engine; _history = history; _clock = clock; _detect = detect; _systemDriveRoot = systemDriveRoot; }

    public BackupRecord RunNow(AppConfig cfg)
    {
        var start = _clock();
        var (ok, reason) = SafetyGuard.ValidateTarget(cfg.TargetRoot, _systemDriveRoot, _detect());
        BackupRecord rec;
        if (!ok) rec = new(start, BackupResult.Refusee, null, reason);
        else
        {
            var o = _engine.StartBackup();
            rec = new(start, o.Result, o.ExitCode, o.Message);
        }
        if (rec.Result != BackupResult.DejaEnCours) _history.Add(rec);
        return rec;
    }
}
