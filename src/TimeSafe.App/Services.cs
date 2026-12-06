using System.Diagnostics;
using TimeSafe.Core;

namespace TimeSafe.App;

public sealed class ProcessRunner : IProcessRunner
{
    public int Run(string exePath, string arguments)
    {
        var psi = new ProcessStartInfo(exePath, arguments) { UseShellExecute = false, CreateNoWindow = true };
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Démarrage impossible.");
        p.WaitForExit();
        return p.ExitCode;
    }
}

public static class Services
{
    public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "TimeSafe");
    public static readonly JsonStore<AppConfig> Config = new(Path.Combine(DataDir, "config.json"));
    public static readonly HistoryStore History = new(Path.Combine(DataDir, "history.json"));
    public static readonly string SystemDriveRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";

    public static VeeamEngine Engine { get; } =
        new(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), File.Exists, new ProcessRunner());

    public static BackupCoordinator CreateCoordinator() =>
        new(Engine, History, () => DateTime.Now, DetectDrives, SystemDriveRoot);

    /// <summary>
    /// Tous les disques prêts, fixes ou amovibles, sauf celui de Windows (un disque dur externe USB est vu comme "Fixed").
    /// Lecture seule. Écrit un journal detection.log pour diagnostiquer.
    /// </summary>
    public static IReadOnlyList<ExternalDrive> DetectDrives()
    {
        var result = new List<ExternalDrive>();
        var log = new List<string>();
        try
        {
            foreach (var di in DriveInfo.GetDrives())
            {
                var line = $"{di.Name} type={di.DriveType}";
                try
                {
                    if (!di.IsReady) { log.Add(line + " non pret"); continue; }
                    line += $" fs={di.DriveFormat} libre={di.AvailableFreeSpace} total={di.TotalSize}";
                    bool isSystem = string.Equals(di.Name.TrimEnd('\\'), SystemDriveRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                    if ((di.DriveType == DriveType.Fixed || di.DriveType == DriveType.Removable) && !isSystem)
                    {
                        var name = string.IsNullOrWhiteSpace(di.VolumeLabel) ? "Disque" : di.VolumeLabel;
                        result.Add(new ExternalDrive(di.Name, $"{name} ({di.DriveFormat})", di.AvailableFreeSpace, di.TotalSize));
                        line += " => propose";
                    }
                    else line += " => ignore";
                }
                catch (Exception ex) { line += " erreur: " + ex.Message; }
                log.Add(line);
            }
        }
        catch (Exception ex) { log.Add("erreur globale: " + ex.Message); }
        try { Directory.CreateDirectory(DataDir); File.WriteAllLines(Path.Combine(DataDir, "detection.log"), log); } catch { }
        return result;
    }

    /// <summary>Crée/remplace la tâche mensuelle via schtasks.exe (pas de PowerShell).</summary>
    public static bool EnableMonthly(string exePath, int day, int hour)
    {
        Directory.CreateDirectory(DataDir);
        var xmlPath = Path.Combine(DataDir, "tache.xml");
        File.WriteAllText(xmlPath, TaskXml.Monthly(exePath, day, hour), System.Text.Encoding.Unicode);
        return new ProcessRunner().Run(Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
            $"/Create /TN {TaskXml.TaskName} /XML \"{xmlPath}\" /F") == 0;
    }

    public static bool DisableMonthly() =>
        new ProcessRunner().Run(Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
            $"/Delete /TN {TaskXml.TaskName} /F") == 0;
}
